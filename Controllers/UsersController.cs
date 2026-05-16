using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using _2230673Mesa_Mohloane_API.Data;
using _2230673Mesa_Mohloane_API.Models;
using _2230673Mesa_Mohloane_API.Models.DTOs;
using System.Security.Claims;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly Mesa_MohloaneDbContext _context;

        public UsersController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            Mesa_MohloaneDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: api/users - Get all users
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetAllUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            var result = new List<UserResponseDto>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "No Role";

                result.Add(new UserResponseDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName,
                    UserName = user.UserName ?? string.Empty,
                    Role = role,
                    AverageRating = user.AverageRating,
                    OnTimePercentage = user.OnTimePercentage,
                    CreatedAt = user.CreatedAt,
                    HasRelatedRecords = await HasRelatedRecords(user.Id, role)
                });
            }

            return Ok(result);
        }

        // GET: api/users/{id} - Get single user by ID
        [HttpGet("{id}")]
        public async Task<ActionResult<UserResponseDto>> GetUserById(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound(new { error = "User not found" });

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "No Role";

            return Ok(new UserResponseDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                UserName = user.UserName ?? string.Empty,
                Role = role,
                AverageRating = user.AverageRating,
                OnTimePercentage = user.OnTimePercentage,
                CreatedAt = user.CreatedAt,
                HasRelatedRecords = await HasRelatedRecords(user.Id, role)
            });
        }

        // POST: api/users - Create new user
        [HttpPost]
        public async Task<ActionResult<UserResponseDto>> CreateUser([FromBody] CreateUserDto createDto)
        {
            // Validate role exists
            if (!await _roleManager.RoleExistsAsync(createDto.Role))
                return BadRequest(new { error = $"Role '{createDto.Role}' does not exist" });

            // Check if email already exists
            var existingUser = await _userManager.FindByEmailAsync(createDto.Email);
            if (existingUser != null)
                return BadRequest(new { error = "Email already exists" });

            // Create new user
            var user = new ApplicationUser
            {
                UserName = createDto.Email,
                Email = createDto.Email,
                FullName = createDto.FullName,
                CreatedAt = DateTime.Now,
                AverageRating = 0,  // Default for contractors
                OnTimePercentage = 0 // Default for contractors
            };

            var result = await _userManager.CreateAsync(user, createDto.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return BadRequest(new { error = errors });
            }

            // Assign role
            await _userManager.AddToRoleAsync(user, createDto.Role);

            // Audit log
            var auditLog = new AuditLog
            {
                Action = "User Created",
                PerformedBy = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin",
                Details = $"User '{user.FullName}' created with role '{createDto.Role}'",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new UserResponseDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                UserName = user.UserName ?? string.Empty,
                Role = createDto.Role,
                AverageRating = user.AverageRating,
                OnTimePercentage = user.OnTimePercentage,
                CreatedAt = user.CreatedAt,
                HasRelatedRecords = false
            });
        }

        // PUT: api/users/{id} - Update user (only fields provided)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserDto updateDto)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound(new { error = "User not found" });

            // Update email if provided
            if (!string.IsNullOrEmpty(updateDto.Email) && updateDto.Email != user.Email)
            {
                // Check if new email already exists
                var existingUser = await _userManager.FindByEmailAsync(updateDto.Email);
                if (existingUser != null && existingUser.Id != id)
                    return BadRequest(new { error = "Email already exists" });

                user.Email = updateDto.Email;
                user.UserName = updateDto.Email;
            }

            // Update FullName if provided
            if (!string.IsNullOrEmpty(updateDto.FullName))
                user.FullName = updateDto.FullName;

            // Update password if provided
            if (!string.IsNullOrEmpty(updateDto.Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                await _userManager.ResetPasswordAsync(user, token, updateDto.Password);
            }

            // Update role if provided
            if (!string.IsNullOrEmpty(updateDto.Role))
            {
                // Validate role exists
                if (!await _roleManager.RoleExistsAsync(updateDto.Role))
                    return BadRequest(new { error = $"Role '{updateDto.Role}' does not exist" });

                // Get current roles and remove them
                var currentRoles = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, currentRoles);

                // Add new role
                await _userManager.AddToRoleAsync(user, updateDto.Role);
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                var errors = string.Join(", ", updateResult.Errors.Select(e => e.Description));
                return BadRequest(new { error = errors });
            }

            // Audit log
            var auditLog = new AuditLog
            {
                Action = "User Updated",
                PerformedBy = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin",
                Details = $"User '{user.FullName}' was updated",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User updated successfully" });
        }

        // DELETE: api/users/{id} - Delete user (only if no related records)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound(new { error = "User not found" });

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "No Role";

            // Check for related records before deletion
            var hasRelatedRecords = await HasRelatedRecords(id, role);
            if (hasRelatedRecords)
            {
                return BadRequest(new
                {
                    error = "Cannot delete user because they have associated records in the system",
                    message = $"User '{user.FullName}' has existing incidents, tenders, ratings, or audit logs"
                });
            }

            // Delete the user
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return BadRequest(new { error = errors });
            }

            // Audit log
            var auditLog = new AuditLog
            {
                Action = "User Deleted",
                PerformedBy = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin",
                Details = $"User '{user.FullName}' (Role: {role}) was deleted",
                Timestamp = DateTime.Now
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User deleted successfully" });
        }

        // Helper method to check if user has related records
        private async Task<bool> HasRelatedRecords(string userId, string role)
        {
            switch (role)
            {
                case "Citizen":
                    // Check if citizen has reported any incidents
                    return await _context.Incidents.AnyAsync(i => i.CitizenId == userId);

                case "Contractor":
                    // Check if contractor has assignments, tenders, or ratings
                    return await _context.Incidents.AnyAsync(i => i.AssignedContractorId == userId) ||
                           await _context.Tenders.AnyAsync(t => t.ContractorId == userId) ||
                           await _context.Ratings.AnyAsync(r => r.ContractorId == userId);

                case "Admin":
                case "Auditor":
                    // Check if admin/auditor has audit logs
                    return await _context.AuditLogs.AnyAsync(a => a.PerformedBy == userId);

                default:
                    return false;
            }
        }
    }
}