using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Authorize]  // All methods require authentication
    [Route("api/notifications")]  // lowercase to match MVC call
    //[Route("api/[controller]")]
    [ApiController]
    public class NotificationsController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database
        private readonly Mesa_MohloaneDbContext _context;

        // Constructor for Dependency Injection receiving required services database context
        public NotificationsController(Mesa_MohloaneDbContext context)
        {
            _context = context; // Assigning The Injected DataBase Context
        }

        // Get notifications for Citizen - Only Completion emails
        // Access: Citizen only
        [HttpGet("citizen")]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> GetCitizenNotifications([FromQuery] string email)
        {
            var currentUserEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            // Log to console for debugging
            Console.WriteLine("=== CITIZEN NOTIFICATIONS DEBUG ===");
            Console.WriteLine($"Email from query: '{email}'");
            Console.WriteLine($"Email from token: '{currentUserEmail}'");

            if (string.IsNullOrEmpty(email))
            {
                return BadRequest(new { error = "Email parameter is required" });
            }

            // Comparing case-insensitive to avoid case issues
            if (!string.Equals(email, currentUserEmail, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("ACCESS DENIED - emails don't match");
                return Forbid();
            }

            var notifications = await _context.EmailNotifications
                .Where(e => e.RecipientEmail == email && e.Type == "Completion")
                .OrderByDescending(e => e.SentAt)
                .Select(e => new NotificationDto
                {
                    Id = e.Id,
                    SentAt = e.SentAt,
                    Type = e.Type,
                    Subject = e.Subject,
                    Body = e.Body,
                    IsRead = e.IsRead,
                    RelatedIncidentId = e.RelatedIncidentId
                })
                .ToListAsync();

            Console.WriteLine($"Found {notifications.Count} notifications for citizen {email}");

            return Ok(notifications);
        }

        // Get notifications for Contractor - Assignment and Payment emails
        // Access: Contractor only

        [HttpGet("contractor")]
        [Authorize(Roles = "Contractor")]
        public async Task<IActionResult> GetContractorNotifications([FromQuery] string email)
        {
            var currentUserEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            // Log to console
            Console.WriteLine("=== FIX DEBUG ===");
            Console.WriteLine($"Email from query: '{email}'");
            Console.WriteLine($"Email from token: '{currentUserEmail}'");
            Console.WriteLine($"Are they equal? {email == currentUserEmail}");
            Console.WriteLine($"Email from query length: {email?.Length}");
            Console.WriteLine($"Email from token length: {currentUserEmail?.Length}");

            if (string.IsNullOrEmpty(email))
            {
                return BadRequest(new { error = "Email parameter is required" });
            }

            // Comparing case-insensitive to avoid case issues
            if (!string.Equals(email, currentUserEmail, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("ACCESS DENIED - emails don't match");
                return Forbid();
            }

            var notifications = await _context.EmailNotifications
                .Where(e => e.RecipientEmail == email && (e.Type == "Assignment" || e.Type == "Payment"))
                .OrderByDescending(e => e.SentAt)
                .Select(e => new NotificationDto
                {
                    Id = e.Id,
                    SentAt = e.SentAt,
                    Type = e.Type,
                    Subject = e.Subject,
                    Body = e.Body,
                    IsRead = e.IsRead,
                    RelatedIncidentId = e.RelatedIncidentId
                })
                .ToListAsync();

            Console.WriteLine($"Found {notifications.Count} notifications");

            return Ok(notifications);
        }


        // Get all notifications for Admin - Complete system overview
        // Access: Admin only
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAdminNotifications()
        {
            var notifications = await _context.EmailNotifications
                .OrderByDescending(e => e.SentAt)
                .Select(e => new NotificationDto
                {
                    Id = e.Id,
                    SentAt = e.SentAt,
                    Type = e.Type,
                    Subject = e.Subject,
                    Body = e.Body,
                    RecipientEmail = e.RecipientEmail,
                    RecipientName = e.RecipientName,
                    IsRead = e.IsRead,
                    RelatedIncidentId = e.RelatedIncidentId,
                    RelatedUserId = e.RelatedUserId
                })
                .ToListAsync();

            return Ok(notifications);
        }

        // Get notification by ID (for viewing full details)
        // Access: All authenticated users (with Permissions check)
        [HttpGet("{id}")]
        public async Task<IActionResult> GetNotificationById(int id)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            var notification = await _context.EmailNotifications
                .Where(e => e.Id == id)
                .Select(e => new NotificationDto
                {
                    Id = e.Id,
                    SentAt = e.SentAt,
                    Type = e.Type,
                    Subject = e.Subject,
                    Body = e.Body,
                    RecipientEmail = e.RecipientEmail,
                    RecipientName = e.RecipientName,
                    IsRead = e.IsRead,
                    RelatedIncidentId = e.RelatedIncidentId,
                    RelatedUserId = e.RelatedUserId
                })
                .FirstOrDefaultAsync();

            if (notification == null)
                return NotFound(new { error = "Notification not found" });

            // Check permissions
            if (userRole != "Admin" && notification.RecipientEmail != userEmail)
                return Forbid();

            return Ok(notification);
        }

        // Mark notification as read
        // Access: The notification owner
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            var notification = await _context.EmailNotifications.FindAsync(id);
            if (notification == null)
                return NotFound(new { error = "Notification not found" });

            // Only Admin or the notification recipient can mark as read
            if (userRole != "Admin" && notification.RecipientEmail != userEmail)
                return Forbid();

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Notification marked as read" });
        }

        // Mark multiple notifications as read
        // Access: Admin only (since it affects multiple users)
        [HttpPut("mark-read")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MarkMultipleAsRead([FromBody] List<int> ids)
        {
            if (ids == null || !ids.Any())
                return BadRequest(new { error = "No notification IDs provided" });

            var notifications = await _context.EmailNotifications
                .Where(e => ids.Contains(e.Id))
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = $"{notifications.Count} notifications marked as read" });
        }

        // Get notification counts for dashboard badges
        // Access: Based on role
        [HttpGet("counts")]
        public async Task<IActionResult> GetNotificationCounts([FromQuery] string email, [FromQuery] string role)
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            var counts = new NotificationCountsDto();

            if (role == "Citizen" && !string.IsNullOrEmpty(email))
            {
                // Verify user can only see their own counts
                if (email != userEmail)
                    return Forbid();

                counts.Total = await _context.EmailNotifications
                    .CountAsync(e => e.RecipientEmail == email && e.Type == "Completion");
                counts.Unread = await _context.EmailNotifications
                    .CountAsync(e => e.RecipientEmail == email && e.Type == "Completion" && !e.IsRead);
            }
            else if (role == "Contractor" && !string.IsNullOrEmpty(email))
            {
                // Verify user can only see their own counts
                if (email != userEmail)
                    return Forbid();

                counts.Total = await _context.EmailNotifications
                    .CountAsync(e => e.RecipientEmail == email && (e.Type == "Assignment" || e.Type == "Payment"));
                counts.Unread = await _context.EmailNotifications
                    .CountAsync(e => e.RecipientEmail == email && (e.Type == "Assignment" || e.Type == "Payment") && !e.IsRead);
            }
            else if (role == "Admin")
            {
                // Only Admin can see global counts
                if (userRole != "Admin")
                    return Forbid();

                counts.Total = await _context.EmailNotifications.CountAsync();
                counts.Unread = await _context.EmailNotifications.CountAsync(e => !e.IsRead);
            }
            else
            {
                return BadRequest(new { error = "Invalid role" });
            }

            return Ok(counts);
        }
    }

    // DTOs (Data Transfer Objects)
    public class NotificationDto
    {
        public int Id { get; set; }
        public DateTime SentAt { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string RecipientEmail { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public bool IsRead { get; set; } = false;
        public int? RelatedIncidentId { get; set; }
        public string? RelatedUserId { get; set; }
    }

    public class NotificationCountsDto
    {
        public int Total { get; set; }
        public int Unread { get; set; }
    }
}