using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Authorize]  // All methods require authentication
    [Route("api/[controller]")]
    [ApiController]
    public class RatingsController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database
        private readonly Mesa_MohloaneDbContext _context;

        // Constructor for Dependency Injection receiving required services database context 
        public RatingsController(Mesa_MohloaneDbContext context)
        {
            _context = context; // Assigning The Injected DataBase Context
        }

        // POST: api/ratings - Citizen rates contractor
        // Access: Citizen only
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<Rating>> SubmitRating([FromBody] Rating rating)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (rating == null)
                return BadRequest(new { error = "Rating data is required" });

            // Verify citizen is rating for themselves
            if (rating.CitizenId != userId)
                return Unauthorized(new { error = "You can only submit ratings for yourself" });

            // Check if incident exists and is completed
            var incident = await _context.Incidents
                .Include(i => i.AssignedContractor)
                .FirstOrDefaultAsync(i => i.Id == rating.IncidentId);

            if (incident == null)
                return BadRequest(new { error = "Incident not found" });

            // Verify the incident belongs to this citizen
            if (incident.CitizenId != userId)
                return Unauthorized(new { error = "You can only rate incidents you reported" });

            if (incident.Status != "Completed")
                return BadRequest(new { error = "Can only rate after work is completed" });

            // Check if rating already exists
            var existingRating = await _context.Ratings
                .FirstOrDefaultAsync(r => r.IncidentId == rating.IncidentId);

            if (existingRating != null)
                return BadRequest(new { error = "Rating already submitted for this incident" });

            // Validate star rating (1-5)
            if (rating.Stars < 1 || rating.Stars > 5)
                return BadRequest(new { error = "Rating must be between 1 and 5 stars" });

            rating.RatedAt = DateTime.Now;
            _context.Ratings.Add(rating);
            await _context.SaveChangesAsync();

            // Update contractor's average rating
            if (!string.IsNullOrEmpty(incident.AssignedContractorId))
            {
                var contractor = await _context.Users.FindAsync(incident.AssignedContractorId);
                if (contractor != null)
                {
                    var allRatings = await _context.Ratings
                        .Where(r => r.ContractorId == contractor.Id)
                        .ToListAsync();

                    if (allRatings.Any())
                    {
                        contractor.AverageRating = allRatings.Average(r => r.Stars);
                        await _context.SaveChangesAsync();
                    }
                }
            }

            // Audit log for Ratings 
            var auditLog = new AuditLog
            {
                Action = "Rating Submitted",
                PerformedBy = $"Citizen ID: {rating.CitizenId}",
                IncidentId = rating.IncidentId,
                Details = $"Contractor rated {rating.Stars} stars",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            // Update incident status to Closed
            incident.Status = "Closed";
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Thank you! You rated {rating.Stars} stars", ratingId = rating.Id });
        }

        // GET: api/ratings/contractor/{contractorId} - Get all ratings for a contractor
        // Access: Admin, Auditor, or the Contractor themselves
        [HttpGet("contractor/{contractorId}")]
        public async Task<ActionResult> GetContractorRatings(string contractorId)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // Allow if: Admin, Auditor, or the contractor themselves
            if (userRole != "Admin" && userRole != "Auditor" && userId != contractorId)
                return Forbid();

            var ratings = await _context.Ratings
                .Where(r => r.ContractorId == contractorId)
                .Include(r => r.Citizen)
                .Include(r => r.Incident)
                .OrderByDescending(r => r.RatedAt)
                .ToListAsync();

            var average = ratings.Any() ? ratings.Average(r => r.Stars) : 0;

            return Ok(new
            {
                contractorId = contractorId,
                averageRating = Math.Round(average, 1),
                totalRatings = ratings.Count,
                ratings = ratings.Select(r => new
                {
                    r.Stars,
                    r.Comment,
                    r.RatedAt,
                    citizenName = r.Citizen?.FullName,
                    incidentTitle = r.Incident?.Title
                })
            });
        }
    }
}