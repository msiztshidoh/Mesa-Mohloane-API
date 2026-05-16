namespace _2230673Mesa_Mohloane_API.Models
{
    public class Incident //Incident Class
    {
        //Incident Specific Fields Title, Description, Location, Status
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Location { get; set; } = "";
        public string PhotoUrl { get; set; } = "";
        public string Status { get; set; } = "Reported"; // Reported,Verified, Assigned, InProgress, Completed

        public DateTime ReportedAt { get; set; } = DateTime.Now;
        public DateTime? VerifiedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        // Foreign keys
        public string CitizenId { get; set; } = string.Empty;
        public string? AssignedContractorId { get; set; }

        // Navigation properties
        public ApplicationUser? Citizen { get; set; }
        public ApplicationUser? AssignedContractor { get; set; }
    }
}