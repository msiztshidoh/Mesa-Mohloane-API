using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Authorize]  // All methods require authentication
    [Route("api/[controller]")]
    [ApiController]
    public class TendersController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database
        private readonly Mesa_MohloaneDbContext _context;
        // UserManager for role checking
        private readonly UserManager<ApplicationUser> _userManager;

        // Constructor for Dependency Injection receiving required services database context
        public TendersController(Mesa_MohloaneDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context; // Assigning The Injected DataBase Context
            _userManager = userManager; // Assigning The Injected UserManager
        }

        // POST: api/tenders - Contractor submits bid
        // Access: Contractor only
        [HttpPost]
        [Authorize(Roles = "Contractor")]
        public async Task<ActionResult<Tender>> SubmitTender([FromBody] Tender tender)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (tender == null)
                return BadRequest(new { error = "Tender data is required" });

            // Verify contractor is submitting for themselves
            if (tender.ContractorId != userId)
                return Unauthorized(new { error = "You can only submit tenders for yourself" });

            // Check if incident exists and is open for bidding
            var incident = await _context.Incidents.FindAsync(tender.IncidentId);
            if (incident == null)
                return BadRequest(new { error = "Incident not found" });

            if (incident.Status != "Published")
                return BadRequest(new { error = "Incident is not open for bidding" });

            // Check if contractor exists and is in Contractor role using UserManager
            var contractor = await _context.Users.FindAsync(tender.ContractorId);
            if (contractor == null)
                return BadRequest(new { error = "Invalid contractor" });

            // Use UserManager to check if user is in Contractor role
            var isContractor = await _userManager.IsInRoleAsync(contractor, "Contractor");
            if (!isContractor)
                return BadRequest(new { error = "User is not a contractor" });

            // Validate line items sum equals total cost
            decimal calculatedTotal = tender.MaterialsCost + tender.LaborCost + tender.TransportCost;
            if (tender.TotalCost != calculatedTotal)
                return BadRequest(new { error = "Total cost must equal sum of materials, labor, and transport costs" });

            tender.Status = "Pending";
            tender.SubmittedAt = DateTime.Now;

            _context.Tenders.Add(tender);
            await _context.SaveChangesAsync();

            // Audit log For Tender Submission 
            var auditLog = new AuditLog
            {
                Action = "Tender Submitted",
                PerformedBy = $"Contractor: {contractor.FullName}",
                IncidentId = tender.IncidentId,
                Details = $"Bid submitted: ${tender.TotalCost}",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Tender submitted successfully",
                tenderId = tender.Id,
                totalAmount = tender.TotalCost
            });
        }

        // GET: api/tenders/incident/5 - Get all bids for an incident with SMART RANKING
        // Access: Admin and Auditor only (they need to evaluate bids)
        [HttpGet("incident/{incidentId}")]
        [Authorize(Roles = "Admin,Auditor")]
        public async Task<ActionResult> GetRankedTenders(int incidentId)
        {
            var incident = await _context.Incidents.FindAsync(incidentId);
            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            var tenders = await _context.Tenders
                .Where(t => t.IncidentId == incidentId)
                .Include(t => t.Contractor)
                .ToListAsync();

            if (!tenders.Any())
                return Ok(new { message = "No bids submitted yet", rankedTenders = new List<object>() });

            decimal minBid = tenders.Min(t => t.TotalCost);

            var results = new List<object>();
            foreach (var tender in tenders)
            {
                var contractor = tender.Contractor;

                double R = contractor?.AverageRating ?? 0;
                double C_score = (double)(minBid / tender.TotalCost);
                double P = contractor?.OnTimePercentage ?? 0;
                double S = (R * 0.4) + (C_score * 0.4) + (P * 0.2);

                results.Add(new
                {
                    tenderId = tender.Id,
                    contractorId = tender.ContractorId,
                    contractorName = contractor?.FullName ?? "Unknown",
                    contractorEmail = contractor?.Email ?? "",
                    contractorRating = R,
                    onTimePercentage = P,
                    bidAmount = tender.TotalCost,
                    materialsCost = tender.MaterialsCost,
                    laborCost = tender.LaborCost,
                    transportCost = tender.TransportCost,
                    estimatedDays = tender.EstimatedDays,
                    proposal = tender.Proposal,
                    costScore = Math.Round(C_score, 2),
                    finalScore = Math.Round(S, 2),
                    status = tender.Status
                });
            }

            var ranked = results.OrderByDescending(r => (double)r.GetType().GetProperty("finalScore")?.GetValue(r)).ToList();

            return Ok(new
            {
                incidentId = incidentId,
                incidentTitle = incident.Title,
                totalBids = tenders.Count,
                minBidAmount = minBid,
                rankedTenders = ranked
            });
        }

        // GET: api/tenders/contractor/{contractorId} - Get contractor's bids
        // Access: Admin, Auditor, or the Contractor themselves
        [HttpGet("contractor/{contractorId}")]
        public async Task<ActionResult<IEnumerable<Tender>>> GetContractorTenders(string contractorId)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // Allow if: Admin, Auditor, or the contractor themselves
            if (userRole != "Admin" && userRole != "Auditor" && userId != contractorId)
                return Forbid();

            var tenders = await _context.Tenders
                .Where(t => t.ContractorId == contractorId)
                .Include(t => t.Incident)
                .ToListAsync();

            return Ok(tenders);
        }

        // GET: api/tenders/5 - Get single tender
        // Access: Admin, Auditor, or the contractor who submitted it
        [HttpGet("{id}")]
        public async Task<ActionResult<Tender>> GetTender(int id)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var tender = await _context.Tenders
                .Include(t => t.Contractor)
                .Include(t => t.Incident)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (tender == null)
                return NotFound(new { message = "Tender not found" });

            // Allow if: Admin, Auditor, or the contractor who submitted it
            if (userRole != "Admin" && userRole != "Auditor" && tender.ContractorId != userId)
                return Forbid();

            return Ok(tender);
        }

        // PUT: api/tenders/5/approve - Admin approves a tender
        // Access: Admin only
        [HttpPut("{id}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApproveTender(int id)
        {
            var tender = await _context.Tenders
                .Include(t => t.Incident)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (tender == null)
                return NotFound(new { message = "Tender not found" });

            if (tender.Status != "Pending")
                return BadRequest(new { error = "Only pending tenders can be approved" });

            tender.Status = "Approved";
            tender.ApprovedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            //Audit Log For Tender Approval
            var auditLog = new AuditLog
            {
                Action = "Tender Approved",
                PerformedBy = "Admin",
                IncidentId = tender.IncidentId,
                Details = $"Tender ${tender.TotalCost} approved",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Tender approved successfully" });
        }
    }
}