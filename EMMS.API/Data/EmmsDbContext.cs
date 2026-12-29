using System;
using EMMS.API.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Data;

public class EmmsDbContext : IdentityDbContext<ApplicationUser>
{
    public EmmsDbContext(DbContextOptions<EmmsDbContext> options) : base(options)
    {
    }

    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Electrician> Electricians => Set<Electrician>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<MaintenanceSchedule> MaintenanceSchedules => Set<MaintenanceSchedule>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Complaint>(entity =>
        {
            entity.Property(c => c.Title).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(1000).IsRequired();
            entity.Property(c => c.ServiceAddress).IsRequired();
            entity.Property(c => c.Category).HasConversion<string>();
            entity.Property(c => c.Priority).HasConversion<string>();
            entity.Property(c => c.Status).HasConversion<string>();

            entity.HasOne(c => c.Customer)
                .WithMany(u => u.Complaints)
                .HasForeignKey(c => c.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Electrician>(entity =>
        {
            entity.Property(e => e.PhoneNumber).HasMaxLength(32).IsRequired();
            entity.Property(e => e.ServiceArea).HasMaxLength(128).IsRequired();
            entity.Property(e => e.PhoneNumber).IsRequired();
            entity.Property(e => e.ServiceArea).IsRequired();
            entity.Property(e => e.Specialization).HasConversion<string>();
            entity.HasIndex(e => e.UserId).IsUnique();

            entity.HasOne(e => e.User)
                .WithOne(u => u.ElectricianProfile)
                .HasForeignKey<Electrician>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(sr => sr.Status).HasConversion<string>();
            entity.Property(sr => sr.EstimatedCost).HasPrecision(18, 2);

            entity.HasIndex(sr => sr.ComplaintId).IsUnique();

            entity.HasOne(sr => sr.Complaint)
                .WithOne(c => c.ServiceRequest)
                .HasForeignKey<ServiceRequest>(sr => sr.ComplaintId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(sr => sr.Electrician)
                .WithMany(e => e.ServiceRequests)
                .HasForeignKey(sr => sr.ElectricianId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaintenanceSchedule>(entity =>
        {
            entity.Property(ms => ms.Title).HasMaxLength(200).IsRequired();
            entity.Property(ms => ms.Title).IsRequired();
            entity.Property(ms => ms.Category).HasConversion<string>();
            entity.Property(ms => ms.Frequency).HasConversion<string>();

            entity.HasOne(ms => ms.Customer)
                .WithMany(u => u.MaintenanceSchedules)
                .HasForeignKey(ms => ms.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ms => ms.PreferredElectrician)
                .WithMany(e => e.PreferredMaintenanceSchedules)
                .HasForeignKey(ms => ms.PreferredElectricianId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.Property(i => i.InvoiceNumber).HasMaxLength(64).IsRequired();
            entity.Property(i => i.InvoiceNumber).IsRequired();
            entity.Property(i => i.LabourCharge).HasPrecision(18, 2);
            entity.Property(i => i.MaterialTotal).HasPrecision(18, 2);
            entity.Property(i => i.TaxAmount).HasPrecision(18, 2);
            entity.Property(i => i.TotalAmount).HasPrecision(18, 2);

            entity.HasIndex(i => i.InvoiceNumber).IsUnique();
            entity.HasIndex(i => i.ServiceRequestId).IsUnique();

            entity.HasOne(i => i.ServiceRequest)
                .WithOne(sr => sr.Invoice)
                .HasForeignKey<Invoice>(i => i.ServiceRequestId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoiceItem>(entity =>
        {
            entity.Property(ii => ii.ItemName).HasMaxLength(256).IsRequired();
            entity.Property(ii => ii.ItemName).IsRequired();
            entity.Property(ii => ii.UnitPrice).HasPrecision(18, 2);

            entity.HasOne(ii => ii.Invoice)
                .WithMany(i => i.Items)
                .HasForeignKey(ii => ii.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
