namespace _2230673Mesa_Mohloane_API.Models
{
    public class Tender //Tender Class
    {
        //Tender Specific Fields EstimatedDays, Proposal, LineItems
        public int Id { get; set; }

        //Foreign Keys
        public int IncidentId { get; set; }
        public string ContractorId { get; set; } = string.Empty;

        public string Proposal { get; set; } = "";
        public int EstimatedDays { get; set; }

        // Line items
        public decimal MaterialsCost { get; set; }
        public decimal LaborCost { get; set; }
        public decimal TransportCost { get; set; }

        public decimal TotalCost => MaterialsCost + LaborCost + TransportCost;

        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
        public DateTime? ApprovedAt { get; set; }

        // Navigation Properties
        public Incident? Incident { get; set; }
        public ApplicationUser? Contractor { get; set; }
    }
}