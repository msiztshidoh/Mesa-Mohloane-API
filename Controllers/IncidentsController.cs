using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Models;
using _2230673Mesa_Mohloane_API.Services;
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
    public class IncidentsController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database
        private readonly Mesa_MohloaneDbContext _context;
        // Email service For Sending Email Notifications
        private readonly IEmailService _emailService;
        // Provides access to the web hosting environment like wwwroot path,
        private readonly IWebHostEnvironment _webHostEnvironment;
        // UserManager for role checking
        private readonly UserManager<ApplicationUser> _userManager;

        public IncidentsController(
            Mesa_MohloaneDbContext context,
            IEmailService emailService,
            IWebHostEnvironment webHostEnvironment,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _emailService = emailService;
            _webHostEnvironment = webHostEnvironment;
            _userManager = userManager;
        }

        // GET: api/incidents - Get all incidents
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<Incident>>> GetIncidents([FromQuery] string? citizenId = null)
        {
            Console.WriteLine($"========== GET INCIDENTS DEBUG ==========");

            // Get user info from token
            var isAuthenticated = User.Identity?.IsAuthenticated;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            Console.WriteLine($"IsAuthenticated: {isAuthenticated}");
            Console.WriteLine($"UserId from token: {userId}");
            Console.WriteLine($"UserRole from token: {userRole}");
            Console.WriteLine($"citizenId param: {citizenId ?? "null"}");

            IQueryable<Incident> query = _context.Incidents
                .Include(i => i.Citizen)
                .Include(i => i.AssignedContractor);

            // Filter by citizenId if provided (for citizens)
            if (!string.IsNullOrEmpty(citizenId))
            {
                Console.WriteLine($"Filtering by citizenId: {citizenId}");
                query = query.Where(i => i.CitizenId == citizenId);
            }
            // If no citizenId, apply role-based filtering
            else if (userRole == "Contractor")
            {
                Console.WriteLine($"Filtering for Contractor role");
                query = query.Where(i => i.Status == "Published" || i.AssignedContractorId == userId);
            }
            else
            {
                Console.WriteLine($"No filter applied - User is {userRole}");
            }

            var incidents = await query.ToListAsync();
            Console.WriteLine($"Total incidents returned: {incidents.Count}");
            Console.WriteLine($"=========================================");

            return Ok(incidents);
        }

        // GET: api/incidents/5 - Get single incident
        // Access: All authenticated users with permission checks
        [HttpGet("{id}")]
        public async Task<ActionResult<Incident>> GetIncident(int id)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var incident = await _context.Incidents
                .Include(i => i.Citizen)
                .Include(i => i.AssignedContractor)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            // Check permissions
            if (userRole == "Citizen" && incident.CitizenId != userId)
                return Forbid();

            if (userRole == "Contractor" && incident.Status != "Published" && incident.AssignedContractorId != userId)
                return Forbid();

            return Ok(incident);
        }

        // POST: api/incidents - Citizen reports new incident (with file upload)
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<Incident>> CreateIncident([FromForm] CreateIncidentDto incidentDto)
        {
            // Get userId from JWT token
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // DEBUG: Write to console
            System.Diagnostics.Debug.WriteLine($"=== DEBUG: userId from token = '{userId}' ===");
            System.Diagnostics.Debug.WriteLine($"=== DEBUG: userId length = {userId?.Length ?? 0} ===");

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { error = "User not authenticated" });
            }

            // Verify the user actually exists in database
            var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
            System.Diagnostics.Debug.WriteLine($"=== DEBUG: User exists in DB? {userExists} ===");

            if (!userExists)
            {
                return BadRequest(new { error = $"User with ID '{userId}' does not exist in database" });
            }

            if (incidentDto == null)
                return BadRequest(new { error = "Incident data is required" });

            // Validate required fields
            if (string.IsNullOrWhiteSpace(incidentDto.Title))
                return BadRequest(new { error = "Title is required" });

            if (string.IsNullOrWhiteSpace(incidentDto.Description))
                return BadRequest(new { error = "Description is required" });

            if (string.IsNullOrWhiteSpace(incidentDto.Location))
                return BadRequest(new { error = "Location is required" });

            if (incidentDto.PhotoFile == null || incidentDto.PhotoFile.Length == 0)
                return BadRequest(new { error = "Photo is required" });

            string photoUrl = "";

            try
            {
                if (incidentDto.PhotoFile.Length > 50 * 1024 * 1024)
                    return BadRequest(new { error = "File size exceeds 50MB limit" });

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(incidentDto.PhotoFile.FileName)}";
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath ?? "wwwroot", "uploads", "incidents");

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await incidentDto.PhotoFile.CopyToAsync(stream);
                }

                photoUrl = $"/uploads/incidents/{fileName}";
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"File upload failed: {ex.Message}" });
            }

            // Create incident Object - USE userId FROM TOKEN
            var incident = new Incident
            {
                Title = incidentDto.Title,
                Description = incidentDto.Description,
                Location = incidentDto.Location,
                PhotoUrl = photoUrl,
                CitizenId = userId,  // Use userId from token
                Status = "Reported",
                ReportedAt = DateTime.Now
            };

            System.Diagnostics.Debug.WriteLine($"=== DEBUG: About to save incident with CitizenId = '{incident.CitizenId}' ===");
            System.Diagnostics.Debug.WriteLine($"=== DEBUG: Title = '{incident.Title}' ===");

            _context.Incidents.Add(incident);
            await _context.SaveChangesAsync();

            var auditLog = new AuditLog
            {
                Action = "Incident Reported",
                PerformedBy = $"Citizen ID: {userId}",
                IncidentId = incident.Id,
                Details = $"Incident '{incidentDto.Title}' was reported",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetIncident), new { id = incident.Id }, incident);
        }

        // POST: api/incidents/json - JSON only (backward compatibility)
        [HttpPost("json")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<Incident>> CreateIncidentJson([FromBody] IncidentJsonDto incidentDto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (incidentDto == null)
                return BadRequest(new { error = "Incident data is required" });

            if (incidentDto.CitizenId != userId)
                return Unauthorized(new { error = "You can only report incidents for yourself" });

            var incident = new Incident
            {
                Title = incidentDto.Title,
                Description = incidentDto.Description,
                Location = incidentDto.Location,
                PhotoUrl = incidentDto.PhotoUrl ?? "",
                CitizenId = incidentDto.CitizenId,
                Status = "Reported",
                ReportedAt = DateTime.Now
            };

            _context.Incidents.Add(incident);
            await _context.SaveChangesAsync();

            var auditLog = new AuditLog
            {
                Action = "Incident Reported",
                PerformedBy = $"Citizen ID: {incidentDto.CitizenId}",
                IncidentId = incident.Id,
                Details = $"Incident '{incidentDto.Title}' was reported",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetIncident), new { id = incident.Id }, incident);
        }

        // PUT: api/incidents/5/verify - Admin verifies incident
        // Access: Admin only
        [HttpPut("{id}/verify")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> VerifyIncident(int id)
        {
            var incident = await _context.Incidents.FindAsync(id);
            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            if (incident.Status != "Reported")
                return BadRequest(new { error = "Only reported incidents can be verified" });

            incident.Status = "Verified";
            incident.VerifiedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            var auditLog = new AuditLog
            {
                Action = "Incident Verified",
                PerformedBy = "Admin",
                IncidentId = id,
                Details = $"Incident '{incident.Title}' has been verified",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Incident verified successfully" });
        }

        // PUT: api/incidents/5/publish - Admin publishes for bidding
        // Access: Admin only
        [HttpPut("{id}/publish")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PublishIncident(int id)
        {
            var incident = await _context.Incidents.FindAsync(id);
            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            if (incident.Status != "Verified")
                return BadRequest(new { error = "Only verified incidents can be published" });

            incident.Status = "Published";
            await _context.SaveChangesAsync();

            var auditLog = new AuditLog
            {
                Action = "Incident Published",
                PerformedBy = "Admin",
                IncidentId = id,
                Details = $"Incident '{incident.Title}' is now open for bidding",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Incident published for contractors to bid" });
        }

        // PUT: api/incidents/5/assign/{contractorId} - Admin assigns contractor
        // Access: Admin only
        [HttpPut("{id}/assign/{contractorId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignContractor(int id, string contractorId)
        {
            var incident = await _context.Incidents
                .Include(i => i.Citizen)
                .FirstOrDefaultAsync(i => i.Id == id);

            var contractor = await _context.Users.FindAsync(contractorId);

            // Validation Checks
            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            // Check if contractor exists and is in Contractor role using UserManager
            if (contractor == null)
                return BadRequest(new { error = "Invalid contractor" });

            // Use UserManager to check if user is in Contractor role
            var isContractor = await _userManager.IsInRoleAsync(contractor, "Contractor");
            if (!isContractor)
                return BadRequest(new { error = "User is not a contractor" });

            if (incident.Status != "Published")
                return BadRequest(new { error = "Incident must be published before assigning" });

            incident.AssignedContractorId = contractorId;
            incident.Status = "Assigned";
            await _context.SaveChangesAsync();

            await _emailService.SendEmailAsync(
                contractor.Email,
                contractor.FullName,
                "Job Assignment - Mesa-Mohloane",
                $"Dear {contractor.FullName},\n\nYou have been assigned to: {incident.Title}\nLocation: {incident.Location}\n\nPlease log in to view full details.\n\nThank you,\nMesa-Mohloane Team",
                "Assignment",
                incident.Id,
                contractorId
            );

            var auditLog = new AuditLog
            {
                Action = "Contractor Assigned",
                PerformedBy = "Admin",
                IncidentId = id,
                Details = $"Contractor '{contractor.FullName}' assigned to incident",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Incident assigned to {contractor.FullName}" });
        }

        // PUT: api/incidents/5/start - Contractor starts work
        // Access: Contractor only (must be assigned to this incident)
        [HttpPut("{id}/start")]
        [Authorize(Roles = "Contractor")]
        public async Task<IActionResult> StartWork(int id)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var incident = await _context.Incidents.FindAsync(id);

            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            if (incident.AssignedContractorId != userId)
                return Unauthorized(new { error = "You are not assigned to this incident" });

            if (incident.Status != "Assigned")
                return BadRequest(new { error = "Incident must be assigned before starting work" });

            incident.Status = "InProgress";
            await _context.SaveChangesAsync();

            var auditLog = new AuditLog
            {
                Action = "Work Started",
                PerformedBy = $"Contractor ID: {incident.AssignedContractorId}",
                IncidentId = id,
                Details = "Contractor has started work on the incident",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Work started successfully" });
        }

        // PUT: api/incidents/5/complete - Contractor marks complete
        // Access: Contractor only (must be assigned to this incident)
        [HttpPut("{id}/complete")]
        [Authorize(Roles = "Contractor")]
        public async Task<IActionResult> MarkComplete(int id)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var incident = await _context.Incidents
                .Include(i => i.Citizen)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (incident == null)
                return NotFound(new { message = "Incident not found" });

            if (incident.AssignedContractorId != userId)
                return Unauthorized(new { error = "You are not assigned to this incident" });

            if (incident.Status != "InProgress")
                return BadRequest(new { error = "Only incidents in progress can be marked as complete" });

            incident.Status = "Completed";
            incident.CompletedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            if (incident.Citizen != null)
            {
                await _emailService.SendEmailAsync(
                    incident.Citizen.Email,
                    incident.Citizen.FullName,
                    "Work Completed - Please Acknowledge",
                    $"Dear {incident.Citizen.FullName},\n\nThe work on '{incident.Title}' has been marked as complete.\n\nPlease log in to review and acknowledge the completion.\n\nThank you,\nMesa-Mohloane Team",
                    "Completion",
                    incident.Id,
                    incident.CitizenId
                );
            }

            var auditLog = new AuditLog
            {
                Action = "Work Completed",
                PerformedBy = $"Contractor ID: {incident.AssignedContractorId}",
                IncidentId = id,
                Details = "Work has been marked as complete",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Work marked as complete. Citizen notified." });
        }
    }

    // DTO for file upload
    public class CreateIncidentDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public IFormFile? PhotoFile { get; set; }
        public string CitizenId { get; set; } = string.Empty;
    }

    // DTO for JSON-only requests
    public class IncidentJsonDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public string CitizenId { get; set; } = string.Empty;
    }
}