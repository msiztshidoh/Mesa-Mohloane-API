using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Models;
using _2230673Mesa_Mohloane_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Authorize]  // All methods require authentication
    [Route("api/[controller]")]
    [ApiController]
    public class InvoicesController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database
        private readonly Mesa_MohloaneDbContext _context;
        // Email service For Sending Email Notifications
        private readonly IEmailService _emailService;

        // Constructor for Dependency Injection receiving required services database context and email service
        public InvoicesController(Mesa_MohloaneDbContext context, IEmailService emailService)
        {
            _context = context; // Assigning The Injected DataBase Context
            _emailService = emailService; // Assigning The Injected Email Service
        }

        // POST: api/invoices - Contractor submits final invoice
        // Access: Contractor only
        [HttpPost]
        [Authorize(Roles = "Contractor")]
        public async Task<ActionResult<Invoice>> SubmitInvoice([FromBody] Invoice invoice)
        {
            if (invoice == null)
                return BadRequest(new { error = "Invoice data is required" });

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // ===== REFERENCE CHECK: Invoice must link to an approved tender =====
            var tender = await _context.Tenders
                .Include(t => t.Contractor)
                .Include(t => t.Incident)
                .FirstOrDefaultAsync(t => t.Id == invoice.TenderId);

            if (tender == null)
                return BadRequest(new { error = "Invalid TenderId - no such tender exists" });

            // Verify the contractor owns this tender
            if (tender.ContractorId != userId)
                return Unauthorized(new { error = "You can only submit invoices for your own tenders" });

            if (tender.Status != "Approved")
                return BadRequest(new { error = "Invoice must link to an approved tender" });

            // ===== INTEGRITY CHECK: Verify tender line items sum equals tender total =====
            decimal tenderLineItemsTotal = tender.MaterialsCost + tender.LaborCost + tender.TransportCost;

            if (tender.TotalCost != tenderLineItemsTotal)
            {
                return BadRequest(new
                {
                    error = "Tender data integrity check failed",
                    message = $"Tender total (${tender.TotalCost}) does not equal sum of line items (${tenderLineItemsTotal})"
                });
            }

            // Store original quote from tender for deviation comparison
            invoice.OriginalQuoteAmount = tender.TotalCost;
            invoice.SubmittedAt = DateTime.Now;
            invoice.Status = "Pending";
            invoice.CitizenAcknowledged = false;

            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();

            // ===== THE FINAL GATE: Check for deviation > 10% =====
            bool isDeviated = invoice.IsDeviated;
            string deviationMessage = "";

            if (isDeviated)
            {
                deviationMessage = $" WARNING: Invoice deviates by {Math.Abs(invoice.DeviationPercentage):F2}% from original quote.";

                // Creating A new AuditLog Record For The Flagged Invoice 
                var auditLog = new AuditLog
                {
                    Action = "Deviation Flagged",
                    PerformedBy = "System",
                    IncidentId = tender.IncidentId,
                    Details = $"INVOICE FLAGGED: Invoice #{invoice.Id} deviates by {Math.Abs(invoice.DeviationPercentage):F2}% from original quote (${invoice.OriginalQuoteAmount} → ${invoice.TotalAmount}). Requires Auditor review.",
                    Timestamp = DateTime.Now
                };
                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();
            }

            var submitLog = new AuditLog
            {
                Action = "Invoice Submitted",
                PerformedBy = $"Contractor: {tender.Contractor?.FullName}",
                IncidentId = tender.IncidentId,
                Details = $"Final invoice submitted: ${invoice.TotalAmount}\n" +
                          $"Original Quote Breakdown (from Tender #{tender.Id}):\n" +
                          $"  - Materials: ${tender.MaterialsCost}\n" +
                          $"  - Labor: ${tender.LaborCost}\n" +
                          $"  - Transport: ${tender.TransportCost}\n" +
                          $"  - Original Total: ${tender.TotalCost}\n" +
                          $"Deviation: {Math.Abs(invoice.DeviationPercentage):F2}%",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(submitLog);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Invoice submitted successfully{deviationMessage}",
                invoiceId = invoice.Id,
                originalQuoteAmount = invoice.OriginalQuoteAmount,
                finalAmount = invoice.TotalAmount,
                deviationAmount = invoice.TotalAmount - invoice.OriginalQuoteAmount,
                deviationPercentage = Math.Abs(invoice.DeviationPercentage),
                isDeviated = isDeviated,
                requiresAuditorReview = isDeviated,
                originalQuoteBreakdown = new
                {
                    materials = tender.MaterialsCost,
                    labor = tender.LaborCost,
                    transport = tender.TransportCost,
                    total = tender.TotalCost
                }
            });
        }

        // PUT: api/invoices/5/admin-approve - Admin approves invoice
        // Access: Admin only
        [HttpPut("{id}/admin-approve")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminApproveInvoice(int id)
        {
            // Retrieving Invoice Data
            var invoice = await _context.Invoices
                .Include(i => i.Tender)
                .ThenInclude(t => t.Contractor)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
                return NotFound(new { message = "Invoice not found" });

            if (invoice.Status == "Disbursed")
                return BadRequest(new { error = "Invoice already disbursed" });

            // Approval Processing 
            invoice.AdminApproved = true;
            invoice.ApprovedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            // Creating A new AuditLog Record For The Approved Invoice
            var auditLog = new AuditLog
            {
                Action = "Invoice Admin Approved",
                PerformedBy = "Admin",
                Details = $"Invoice #{id} approved by admin",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Invoice approved successfully. Ready for payment disbursement." });
        }

        // PUT: api/invoices/5/admin-reject - Admin rejects invoice
        // Access: Admin only
        [HttpPut("{id}/admin-reject")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminRejectInvoice(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice == null)
                return NotFound(new { message = "Invoice not found" });

            invoice.Status = "Rejected";
            await _context.SaveChangesAsync();

            // Creating AuditLog Record For The Rejected Invoice
            var auditLog = new AuditLog
            {
                Action = "Invoice Rejected",
                PerformedBy = "Admin",
                Details = $"Invoice #{id} was rejected",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Invoice rejected" });
        }



        // PUT: api/invoices/5/disburse - Process payment
        [HttpPut("{id}/disburse")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DisbursePayment(int id)
        {
            try
            {
                //  Loading Invoice with its Related Data 
                var invoice = await _context.Invoices
                    .Include(i => i.Tender)
                    .ThenInclude(t => t.Contractor)
                    .Include(i => i.Tender)
                    .ThenInclude(t => t.Incident)
                    .FirstOrDefaultAsync(i => i.Id == id);

                // Validation Checks
                if (invoice == null)
                    return NotFound(new { message = "Invoice not found" });

                if (invoice.Status == "Disbursed")
                    return BadRequest(new { error = "Payment already disbursed for this invoice" });

                if (!invoice.AdminApproved)
                    return BadRequest(new { error = "Invoice has not been approved by admin yet" });

                invoice.Status = "Disbursed";
                invoice.DisbursedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Creating a new Payment object
                var payment = new Payment
                {
                    InvoiceId = invoice.Id,
                    Amount = invoice.TotalAmount,
                    Status = "Completed",
                    PaymentDate = DateTime.Now,
                    TransactionReference = $"PAY-{invoice.Id}-{DateTime.Now.Ticks}",
                    PaymentMethod = "Bank Transfer"
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                // Send email to contractor
                var contractor = invoice.Tender?.Contractor;
                if (contractor != null)
                {
                    await _emailService.SendEmailAsync(
                        contractor.Email,
                        contractor.FullName,
                        "Payment Processed - Mesa-Mohloane",
                        $"Dear {contractor.FullName},\n\nPayment of ${invoice.TotalAmount:F2} has been disbursed for your work on '{invoice.Tender?.Incident?.Title}'.\n\nTransaction Reference: {payment.TransactionReference}\n\nThank you for your service,\nMesa-Mohloane Team",
                        "Payment",
                        invoice.Tender?.IncidentId ?? 0,
                        contractor.Id
                    );
                }

                // Creating Audit Log Entry
                var auditLog = new AuditLog
                {
                    Action = "Payment Disbursed",
                    PerformedBy = "Admin",
                    Details = $"Payment of ${invoice.TotalAmount:F2} disbursed for invoice #{id}. Transaction: {payment.TransactionReference}",
                    Timestamp = DateTime.Now
                };
                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Payment disbursed successfully",
                    transactionReference = payment.TransactionReference,
                    amount = invoice.TotalAmount,
                    paymentId = payment.Id
                });
            }
            catch (Exception ex)
            {
                // Log the error
                Console.WriteLine($"Error in DisbursePayment: {ex.Message}");
                Console.WriteLine($"Inner Exception: {ex.InnerException?.Message}");

                return StatusCode(500, new
                {
                    error = "Payment processing failed",
                    details = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }


        // GET: api/invoices - Get all invoices
        // Access: Admin, Auditor, Contractor (own only)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Invoice>>> GetAllInvoices()
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            IQueryable<Invoice> query = _context.Invoices
                .Include(i => i.Tender)
                .ThenInclude(t => t.Contractor)
                .Include(i => i.Tender)
                .ThenInclude(t => t.Incident);

            // Contractors can only see their own invoices
            if (userRole == "Contractor")
            {
                query = query.Where(i => i.Tender != null && i.Tender.ContractorId == userId);
            }

            var invoices = await query.ToListAsync();
            return Ok(invoices);
        }

        // GET: api/invoices/5 - Get single invoice
        // Access: Admin, Auditor, or the contractor who owns it
        [HttpGet("{id}")]
        public async Task<ActionResult<Invoice>> GetInvoice(int id)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var invoice = await _context.Invoices
                .Include(i => i.Tender)
                .ThenInclude(t => t.Contractor)
                .Include(i => i.Tender)
                .ThenInclude(t => t.Incident)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
                return NotFound(new { message = "Invoice not found" });

            // Check permissions
            if (userRole == "Contractor" && invoice.Tender?.ContractorId != userId)
                return Forbid();

            return Ok(invoice);
        }

        // GET: api/invoices/flagged - Get flagged invoices (for Auditor)
        // Access: Auditor only
        [HttpGet("flagged")]
        [Authorize(Roles = "Auditor")]
        public async Task<ActionResult> GetFlaggedInvoices()
        {
            var flagged = await _context.Invoices
                .Where(i => i.IsDeviated && i.Status != "Disbursed")
                .Include(i => i.Tender)
                .ThenInclude(t => t.Incident)
                .Include(i => i.Tender)
                .ThenInclude(t => t.Contractor)
                .Select(i => new
                {
                    i.Id,
                    IncidentTitle = i.Tender != null && i.Tender.Incident != null ? i.Tender.Incident.Title : "",
                    ContractorName = i.Tender != null && i.Tender.Contractor != null ? i.Tender.Contractor.FullName : "",
                    OriginalQuote = i.OriginalQuoteAmount,
                    FinalAmount = i.TotalAmount,
                    DeviationAmount = i.TotalAmount - i.OriginalQuoteAmount,
                    DeviationPercentage = i.DeviationPercentage,
                    i.Status
                })
                .ToListAsync();

            return Ok(flagged);
        }
    }
}