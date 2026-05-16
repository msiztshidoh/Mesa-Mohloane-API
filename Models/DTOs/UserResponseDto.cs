namespace _2230673Mesa_Mohloane_API.Models.DTOs
{
    public class UserResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public double OnTimePercentage { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool HasRelatedRecords { get; set; } // For deletion check
    }
}