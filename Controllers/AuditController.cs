using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Authorize(Roles = "Admin,Auditor")]  // Only Admin and Auditor can access audit
    [Route("api/[controller]")]
    [ApiController]
    public class AuditController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database 
        private readonly Mesa_MohloaneDbContext _context;
        // Email service For Sending Email Notifications
        private readonly IEmailService _emailService;

        // Constructor for Dependency Injection receiving required services database context and email service
        public AuditController(Mesa_MohloaneDbContext context, IEmailService emailService)
        {
            _context = context; // Assigning The Injected DataBase Context
            _emailService = emailService; // Assigning The Injected Email Service
        }

        // GET: api/audit/logs - View all audit logs
        [HttpGet("logs")]
        public async Task<ActionResult> GetAuditLogs()
        {
            var logs = await _context.AuditLogs
                .OrderByDescending(l => l.Timestamp)
                .Include(l => l.Incident)
                .ToListAsync();

            return Ok(logs);
        }

        // GET: api/audit/logs/incident/5 - Get logs for specific incident
        [HttpGet("logs/incident/{incidentId}")]
        public async Task<ActionResult> GetAuditLogsByIncident(int incidentId)
        {
            var logs = await _context.AuditLogs
                .Where(l => l.IncidentId == incidentId)
                .OrderByDescending(l => l.Timestamp)
                .ToListAsync();

            return Ok(logs);
        }

        // GET: api/audit/emails - View all email notifications (Auditor only)
        [HttpGet("emails")]
        [Authorize(Roles = "Auditor")]  // Only Auditor can view emails (extra security)
        public async Task<ActionResult> GetEmailNotifications()
        {
            var emails = await _emailService.GetAllEmailsAsync();
            return Ok(emails);
        }


        // GET: api/audit/flagged-invoices - View flagged invoices (>10% deviation)
        [HttpGet("flagged-invoices")]
        public async Task<ActionResult> GetFlaggedInvoices()
        {
            // Get all non-disbursed invoices
            var allInvoices = await _context.Invoices
                .Where(i => i.Status != "Disbursed")
                .Include(i => i.Tender)
                    .ThenInclude(t => t.Incident)
                .Include(i => i.Tender)
                    .ThenInclude(t => t.Contractor)
                .ToListAsync();

            // Calculate deviation and filter where > 10%
            var flaggedInvoices = new List<object>();

            foreach (var invoice in allInvoices)
            {
                // Calculate deviation percentage
                if (invoice.OriginalQuoteAmount > 0)
                {
                    var deviationPercent = Math.Abs((invoice.TotalAmount - invoice.OriginalQuoteAmount) / invoice.OriginalQuoteAmount * 100);

                    if (deviationPercent > 10)
                    {
                        flaggedInvoices.Add(new
                        {
                            invoice.Id,
                            IncidentTitle = invoice.Tender?.Incident?.Title ?? "Unknown",
                            ContractorName = invoice.Tender?.Contractor?.FullName ?? "Unknown",
                            OriginalQuote = invoice.OriginalQuoteAmount,
                            FinalAmount = invoice.TotalAmount,
                            DeviationAmount = invoice.TotalAmount - invoice.OriginalQuoteAmount,
                            DeviationPercentage = deviationPercent,
                            invoice.Status,
                            invoice.SubmittedAt
                        });
                    }
                }
            }

            return Ok(flaggedInvoices);
        }



        // GET: api/audit/payments - View all payments with contractor and incident details
        [HttpGet("payments")]
        public async Task<ActionResult> GetAllPayments()
        {
            var payments = await _context.Payments
                .Include(p => p.Invoice)
                    .ThenInclude(i => i.Tender)
                        .ThenInclude(t => t.Incident)
                .Include(p => p.Invoice)
                    .ThenInclude(i => i.Tender)
                        .ThenInclude(t => t.Contractor)
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new
                {
                    p.Id,
                    p.PaymentDate,
                    p.TransactionReference,
                    p.Amount,
                    p.Status,
                    p.PaymentMethod,
                    p.InvoiceId,
                    IncidentTitle = p.Invoice != null && p.Invoice.Tender != null && p.Invoice.Tender.Incident != null
                        ? p.Invoice.Tender.Incident.Title : "N/A",
                    ContractorName = p.Invoice != null && p.Invoice.Tender != null && p.Invoice.Tender.Contractor != null
                        ? p.Invoice.Tender.Contractor.FullName : "N/A"
                })
                .ToListAsync();

            return Ok(payments);
        }

        // GET: api/audit/ratings - View all ratings
        [HttpGet("ratings")]
        public async Task<ActionResult> GetAllRatings()
        {
            var ratings = await _context.Ratings
                .Include(r => r.Contractor)
                .Include(r => r.Citizen)
                .Include(r => r.Incident)
                .OrderByDescending(r => r.RatedAt)
                .ToListAsync();

            return Ok(ratings);
        }
    }
}