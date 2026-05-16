using Microsoft.EntityFrameworkCore;
using _2230673Mesa_Mohloane_API.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace _2230673Mesa_Mohloane_API.Data
{
    public class Mesa_MohloaneDbContext : IdentityDbContext<ApplicationUser>
    {
        public Mesa_MohloaneDbContext(DbContextOptions<Mesa_MohloaneDbContext> options)
           : base(options) { }

        // === DBSETS ===
        public DbSet<Incident> Incidents { get; set; }
        public DbSet<Tender> Tenders { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Rating> Ratings { get; set; }
        public DbSet<EmailNotification> EmailNotifications { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) 
        {
            base.OnModelCreating(modelBuilder); //Calling base method first

            // === INCIDENT CONFIGURATION ===
            modelBuilder.Entity<Incident>(entity =>
            {
                entity.Property(i => i.Status)
                    .HasMaxLength(50);

                // Citizen relationship (using ApplicationUser)
                entity.HasOne(i => i.Citizen)
                    .WithMany()
                    .HasForeignKey(i => i.CitizenId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Assigned Contractor relationship (using ApplicationUser)
                entity.HasOne(i => i.AssignedContractor)
                    .WithMany()
                    .HasForeignKey(i => i.AssignedContractorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // === TENDER CONFIGURATION ===
            modelBuilder.Entity<Tender>(entity =>
            {
                entity.Property(t => t.MaterialsCost)
                    .HasPrecision(18, 2);

                entity.Property(t => t.LaborCost)
                    .HasPrecision(18, 2);

                entity.Property(t => t.TransportCost)
                    .HasPrecision(18, 2);

                // Incident relationship
                entity.HasOne(t => t.Incident)
                    .WithMany()
                    .HasForeignKey(t => t.IncidentId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Contractor relationship (using ApplicationUser)
                entity.HasOne(t => t.Contractor)
                    .WithMany()
                    .HasForeignKey(t => t.ContractorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // === INVOICE CONFIGURATION ===
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.Property(i => i.TotalAmount)
                    .HasPrecision(18, 2);

                entity.Property(i => i.OriginalQuoteAmount)
                    .HasPrecision(18, 2);

                // Tender relationship (One-to-One)
                entity.HasOne(i => i.Tender)
                    .WithOne()
                    .HasForeignKey<Invoice>(i => i.TenderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // === PAYMENT CONFIGURATION ===
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.Property(p => p.Amount)
                    .HasPrecision(18, 2);

                // Explicitly telling EF the column name "InvoiceId"
                entity.Property(p => p.InvoiceId)
                    .HasColumnName("InvoiceId")
                    .IsRequired();

                // One-to-One relationship
                entity.HasOne(p => p.Invoice)
                    .WithOne(i => i.Payment)  
                    .HasForeignKey<Payment>(p => p.InvoiceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // === RATING CONFIGURATION ===
            modelBuilder.Entity<Rating>(entity =>
            {
                entity.Property(r => r.Stars)
                    .HasDefaultValue(5);

                // Incident relationship (One-to-One)
                entity.HasOne(r => r.Incident)
                    .WithOne()
                    .HasForeignKey<Rating>(r => r.IncidentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Contractor relationship (using ApplicationUser)
                entity.HasOne(r => r.Contractor)
                    .WithMany()
                    .HasForeignKey(r => r.ContractorId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Citizen relationship (using ApplicationUser)
                entity.HasOne(r => r.Citizen)
                    .WithMany()
                    .HasForeignKey(r => r.CitizenId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // === EMAIL NOTIFICATION CONFIGURATION ===
            modelBuilder.Entity<EmailNotification>(entity =>
            {
                // Incident relationship
                entity.HasOne(e => e.Incident)
                    .WithMany()
                    .HasForeignKey(e => e.RelatedIncidentId)
                    .OnDelete(DeleteBehavior.SetNull);

                // User relationship (using ApplicationUser)
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.RelatedUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // === AUDIT LOG CONFIGURATION ===
            modelBuilder.Entity<AuditLog>(entity =>
            {
                // Incident relationship
                entity.HasOne(a => a.Incident)
                    .WithMany()
                    .HasForeignKey(a => a.IncidentId)
                    .OnDelete(DeleteBehavior.SetNull);

                // User relationship (using ApplicationUser)
                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}