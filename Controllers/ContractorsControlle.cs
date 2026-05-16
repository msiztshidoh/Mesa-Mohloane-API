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
    public class ContractorsController : ControllerBase
    {
        // Database context used to access and interact with the Mesa-Mohloane's Database
        private readonly Mesa_MohloaneDbContext _context;
        // UserManager for role checking
        private readonly UserManager<ApplicationUser> _userManager;

        // Constructor for Dependency Injection receiving required services database context
        public ContractorsController(Mesa_MohloaneDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context; // Assigning The Injected DataBase Context
            _userManager = userManager; // Assigning The Injected UserManager
        }

        // Helper method to check if a user is in a specific role
        private async Task<bool> IsUserInRole(ApplicationUser user, string role)
        {
            return await _userManager.IsInRoleAsync(user, role);
        }

        // GET: api/contractors - Get all contractors
        // Access: Admin, Auditor
        [HttpGet]
        [Authorize(Roles = "Admin,Auditor")]
        public async Task<ActionResult> GetAllContractors()
        {
            // Get all users, then filter by role using UserManager
            var allUsers = await _context.Users.ToListAsync();
            var contractors = new List<ApplicationUser>();

            foreach (var user in allUsers)
            {
                if (await _userManager.IsInRoleAsync(user, "Contractor"))
                {
                    contractors.Add(user);
                }
            }

            var result = contractors.Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.AverageRating,
                u.OnTimePercentage
            }).ToList();

            return Ok(result);
        }

        // GET: api/contractors/{id} - Get single contractor
        // Access: Admin, Auditor, or the Contractor themselves
        [HttpGet("{id}")]
        public async Task<ActionResult> GetContractor(string id)
        {
            // Get current user ID from claims
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

            // Find the user
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            // Check if user is a contractor using UserManager
            bool isContractor = await _userManager.IsInRoleAsync(user, "Contractor");

            if (!isContractor)
                return NotFound(new { message = "Contractor not found" });

            // Allow if: Admin, Auditor, or the contractor themselves
            if (currentUserRole != "Admin" && currentUserRole != "Auditor" && currentUserId != id)
            {
                return Forbid();
            }

            var contractor = new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.AverageRating,
                user.OnTimePercentage,
                user.CreatedAt
            };

            return Ok(contractor);
        }

        // GET: api/contractors/open-incidents - Get incidents open for bidding
        // Access: Contractors only (they need to see available jobs)
        [HttpGet("open-incidents")]
        [Authorize(Roles = "Contractor")]
        public async Task<ActionResult> GetOpenIncidents()
        {
            var incidents = await _context.Incidents
                .Where(i => i.Status == "Published")
                .Select(i => new
                {
                    i.Id,
                    i.Title,
                    i.Description,
                    i.Location,
                    i.ReportedAt,
                    i.Status
                })
                .ToListAsync();

            return Ok(incidents);
        }

        // GET: api/contractors/{id}/completed-incidents - Get contractor's completed incidents
        // Access: Admin, Auditor, or the Contractor themselves
        [HttpGet("{id}/completed-incidents")]
        public async Task<ActionResult> GetCompletedIncidents(string id)
        {
            // Get current user ID from claims
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

            // Find the user
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            // Check if user is a contractor using UserManager
            bool isContractor = await _userManager.IsInRoleAsync(user, "Contractor");

            if (!isContractor)
                return NotFound(new { message = "Contractor not found" });

            // Allow if: Admin, Auditor, or the contractor themselves
            if (currentUserRole != "Admin" && currentUserRole != "Auditor" && currentUserId != id)
            {
                return Forbid();
            }

            var incidents = await _context.Incidents
                .Where(i => i.AssignedContractorId == id && i.Status == "Completed")
                .Select(i => new
                {
                    i.Id,
                    i.Title,
                    i.Location,
                    i.CompletedAt
                })
                .ToListAsync();

            return Ok(incidents);
        }
    }
}