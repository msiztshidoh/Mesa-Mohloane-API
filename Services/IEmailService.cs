using _2230673Mesa_Mohloane_API.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace _2230673Mesa_Mohloane_API.Services
{
    //Interface defining a contract for email-related operations
    public interface IEmailService
    {
        // Method to send an email
        Task SendEmailAsync(string to, string toName, string subject, string body, string type, int? incidentId, string? userId);
        
        // Method retrieving all email notifications from the system
        // Returning a list of EmailNotification objects
        Task<List<EmailNotification>> GetAllEmailsAsync();
    }
}