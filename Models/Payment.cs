using System.ComponentModel.DataAnnotations.Schema;

namespace _2230673Mesa_Mohloane_API.Models
{
    public class Payment //Payment Class
    {
        //Foreign Keys
        public int Id { get; set; }

        [Column("InvoiceId")]  // Telling EF to use "InvoiceId" column
        public int InvoiceId { get; set; }

        //Payment Specific Fields Amount,PaymentDate,TransactionReference
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Completed, Failed

        public DateTime PaymentDate { get; set; }
        public string TransactionReference { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = "Bank Transfer"; //Bank Transfer

        public Invoice? Invoice { get; set; }

        // NOT MAPPED
        [NotMapped]
        public string? IncidentTitle { get; set; }

        [NotMapped]
        public string? ContractorName { get; set; }
    }
}