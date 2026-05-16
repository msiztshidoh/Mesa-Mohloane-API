namespace _2230673Mesa_Mohloane_API.Models
{
    public class Rating //Rating Class
    {
        //Rating Specific Fields Stars, Comment, RatedDate
        public int Id { get; set; }

        //Foreign Keys
        public int IncidentId { get; set; }
        public string ContractorId { get; set; } = string.Empty;
        public string CitizenId { get; set; } = string.Empty;   

        public int Stars { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime RatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public Incident? Incident { get; set; }
        public ApplicationUser? Contractor { get; set; }
        public ApplicationUser? Citizen { get; set; }
    }
}