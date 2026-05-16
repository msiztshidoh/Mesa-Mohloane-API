using _2230673Mesa_Mohloane_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace _2230673Mesa_Mohloane_API.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class RegisterCitizenController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public RegisterCitizenController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // POST: api/RegisterCitizen
        [HttpPost]
        [AllowAnonymous] // Explicitly allowing anonymous access
        public async Task<ActionResult> RegisterCitizen([FromBody] CitizenRegisterRequest request)
        {
            // Validation
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                return BadRequest(new { error = "Email and password are required" });

            if (string.IsNullOrEmpty(request.FullName))
                return BadRequest(new { error = "Full name is required" });

            // Check if email already exists
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
                return BadRequest(new { error = "Email already registered" });

            // Create new ApplicationUser Object 
            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FullName = request.FullName,
                CreatedAt = DateTime.Now
            };

            // Create user with password
            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return BadRequest(new { error = errors });
            }

            // Ensure Citizen role exists
            if (!await _roleManager.RoleExistsAsync("Citizen"))
            {
                await _roleManager.CreateAsync(new IdentityRole("Citizen"));
            }

            // Add user to Citizen role
            await _userManager.AddToRoleAsync(user, "Citizen");

            return Ok(new
            {
                userId = user.Id,
                email = user.Email,
                fullName = user.FullName,
                role = "Citizen",
                message = "Registration successful! You can now login."
            });
        }
    }

    // Request DTO
    public class CitizenRegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }
}