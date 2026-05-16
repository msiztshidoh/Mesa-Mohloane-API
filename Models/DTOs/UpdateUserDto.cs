using System.ComponentModel.DataAnnotations;

namespace _2230673Mesa_Mohloane_API.Models.DTOs
{
    public class UpdateUserDto
    {
        [EmailAddress]
        public string? Email { get; set; }

        [MinLength(6)]
        public string? Password { get; set; }

        public string? FullName { get; set; }

        public string? Role { get; set; }
    }
}