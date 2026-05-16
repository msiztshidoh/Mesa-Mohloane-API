namespace _2230673Mesa_Mohloane_API.Models
{
    public class AuditLog //AuditLog Class
    {
        //AuditLog Specific Fields ID, Action,Details
        public int Id { get; set; }
        public string Action { get; set; } = string.Empty;
        public string PerformedBy { get; set; } = string.Empty;

        // Foreign Keys
        public int? IncidentId { get; set; }
        public string? UserId { get; set; }

        public string Details { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public Incident? Incident { get; set; }
        public ApplicationUser? User { get; set; }
    }
}