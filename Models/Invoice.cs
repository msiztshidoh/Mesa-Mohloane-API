using _2230673Mesa_Mohloane_API.Models;

public class Invoice   //Invoice Class
{
    //Invoice Specific Fields OriginalAmount,TotalAmiunt, Status
    public int Id { get; set; }
    public int TenderId { get; set; }
    public Tender? Tender { get; set; }

    // Total (must equal MaterialsCost + LaborCost + TransportCost)
    public decimal TotalAmount { get; set; }

    public decimal OriginalQuoteAmount { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DisbursedAt { get; set; }
    public bool AdminApproved { get; set; }

    public bool CitizenAcknowledged { get; set; } = false;  // Default to false
    public string Status { get; set; } = "Pending";

    // Calculated property for deviation
    public decimal DeviationPercentage => OriginalQuoteAmount > 0
        ? ((TotalAmount - OriginalQuoteAmount) / OriginalQuoteAmount) * 100
        : 0;

    public bool IsDeviated => Math.Abs(DeviationPercentage) > 10;

    // Navigation
    public Payment? Payment { get; set; }
}