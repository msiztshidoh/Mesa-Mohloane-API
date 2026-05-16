using Microsoft.EntityFrameworkCore;
using _2230673Mesa_Mohloane_API.Models;
using _2230673Mesa_Mohloane_API.Data;

namespace _2230673Mesa_Mohloane_API.Services
{
    // The below class implements IEmailService 
    public class DatabaseEmailService : IEmailService
    {
        // Database context used to interact with the database
        private readonly Mesa_MohloaneDbContext _context;

        // Constructor - Dependency Injection of DbContext
        public DatabaseEmailService(Mesa_MohloaneDbContext context)
        {
            _context = context; // Assigning Injected context to local variable
        }

        //Method to send Email 
        public async Task SendEmailAsync(string to, string toName, string subject, string body, string type, int? incidentId, string? userId)
        {
            // Save email to database (mock sending)
            // Creating a new EmailNotification object
            var email = new EmailNotification
            {
                RecipientEmail = to, // Storing recipient email
                RecipientName = toName, // Storing recipient name
                Subject = subject,  // Storing email content
                Body = body,   
                Type = type,   
                RelatedIncidentId = incidentId,
                RelatedUserId = userId,
                SentAt = DateTime.Now,
                IsRead = false // Default: email is unread
            };
            // Add email record to database
            _context.EmailNotifications.Add(email);
            // Save changes to database
            await _context.SaveChangesAsync();

            // Printing to console for visibility during the development
            Console.WriteLine($"\n📧 EMAIL SAVED TO DATABASE:");
            Console.WriteLine($"   To: {to} ({toName})");
            Console.WriteLine($"   Subject: {subject}");
            Console.WriteLine($"   Body: {body}");
            Console.WriteLine($"   Type: {type}");
            Console.WriteLine($"   ---\n");
        }

        // Method to retrieve all emails from database
        public async Task<List<EmailNotification>> GetAllEmailsAsync()
        {
            return await _context.EmailNotifications
                .OrderByDescending(e => e.SentAt) // Sort by newest first
                .ToListAsync(); // Converting to list asynchronously
        }
    }
}