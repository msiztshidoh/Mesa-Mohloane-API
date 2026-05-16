using Microsoft.AspNetCore.Identity;

namespace _2230673Mesa_Mohloane_API.Models
{
    // User Class that extends ASP.NET Core IdentityUser
    public class ApplicationUser : IdentityUser
    {
        //User Specific Fields FullName, Email
        public string FullName { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public double OnTimePercentage { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}