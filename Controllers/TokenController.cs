using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using _2230673Mesa_Mohloane_API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace _2230673Mesa_Mohloane_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TokenController : ControllerBase
    {
        // Provides access to ASP.NET Core Identity user management functionality
        private readonly UserManager<ApplicationUser> _userManager;
        // Provides access to application configuration settings such as appsettings.json, environment variables
        private readonly IConfiguration _configuration;

        // Constructor for TokenController using Dependency Injection
        //It Injects required services like UserManager for user operations and IConfiguration for app settings
        public TokenController(UserManager<ApplicationUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager; // Assigning the injected UserManager instance for Identity operations
            _configuration = configuration; // Assigning configuration settings for JWT
        }

        //Login Method
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Find user by email
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return Unauthorized(new { error = "Invalid email or password" });

            // Check password
            if (!await _userManager.CheckPasswordAsync(user, request.Password))
                return Unauthorized(new { error = "Invalid email or password" });

            // Get user roles from Identity (AspNetUserRoles table)
            var roles = await _userManager.GetRolesAsync(user);

            // Create claims
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName)
            };

            // Add role claims
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // Generate JWT token
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            // Get the first role or default to empty string
            var primaryRole = roles.FirstOrDefault() ?? "";

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                userId = user.Id,
                name = user.FullName,
                email = user.Email,
                role = primaryRole  // Using roles from Identity
            });
        }
    }

    // LoginRequest class 
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}