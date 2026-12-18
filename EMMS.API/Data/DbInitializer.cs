using EMMS.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EmmsDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        await context.Database.MigrateAsync();

        string[] roles = ["Admin", "Electrician", "Customer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        const string adminEmail = "admin@emms.local";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "System Administrator",
                Address = "EMMS Central Operations",
                CreatedAt = DateTime.UtcNow
            };

            var createAdmin = await userManager.CreateAsync(adminUser, "Admin@12345");
            if (createAdmin.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
            else
            {
                logger.LogWarning("Failed to seed default admin user: {Errors}",
                    string.Join(", ", createAdmin.Errors.Select(e => e.Description)));
            }
        }

        const string customerEmail = "customer@emms.local";
        var customerUser = await userManager.FindByEmailAsync(customerEmail);
        if (customerUser is null)
        {
            customerUser = new ApplicationUser
            {
                UserName = customerEmail,
                Email = customerEmail,
                EmailConfirmed = true,
                FullName = "Sample Customer",
                Address = "Plot 12, Koregaon Park, Pune",
                CreatedAt = DateTime.UtcNow
            };

            var createCustomer = await userManager.CreateAsync(customerUser, "Customer@12345");
            if (createCustomer.Succeeded)
            {
                await userManager.AddToRoleAsync(customerUser, "Customer");
            }
        }

        const string electricianEmail = "electrician@emms.local";
        var electricianUser = await userManager.FindByEmailAsync(electricianEmail);
        if (electricianUser is null)
        {
            electricianUser = new ApplicationUser
            {
                UserName = electricianEmail,
                Email = electricianEmail,
                EmailConfirmed = true,
                FullName = "Ramesh Kulkarni",
                Address = "FC Road, Shivajinagar, Pune",
                CreatedAt = DateTime.UtcNow
            };

            var createElectrician = await userManager.CreateAsync(electricianUser, "Electrician@12345");
            if (createElectrician.Succeeded)
            {
                await userManager.AddToRoleAsync(electricianUser, "Electrician");
            }
        }

        if (electricianUser is not null && !await context.Electricians.AnyAsync(e => e.UserId == electricianUser.Id))
        {
                        context.Electricians.Add(new Electrician
            {
                UserId = electricianUser.Id,
                PhoneNumber = "9876543210",
                Specialization = ComplaintCategory.WiringInverter,
                ExperienceYears = 6,
                ServiceArea = "Pune Central",
                IsAvailable = true,
                IsActive = true
            });

            await context.SaveChangesAsync();
        }

        if (customerUser is not null && !await context.Complaints.AnyAsync())
        {
            var complaint = new Complaint
            {
                CustomerId = customerUser.Id,
                Title = "Main DB Breaker Tripping",
                Description = "Distribution board MCB trips under evening load.",
                Category = ComplaintCategory.WiringInverter,
                Priority = ComplaintPriority.High,
                ServiceAddress = "Plot 12, Koregaon Park, Pune",
                Status = ComplaintStatus.Approved,
                AdminRemarks = "Approved for dispatch",
                CreatedAt = DateTime.UtcNow
            };

            context.Complaints.Add(complaint);
            await context.SaveChangesAsync();

            var electricianProfile = await context.Electricians.FirstOrDefaultAsync(e => e.UserId == electricianUser!.Id);
            context.ServiceRequests.Add(new ServiceRequest
            {
                ComplaintId = complaint.Id,
                ElectricianId = electricianProfile?.Id,
                ScheduledDate = DateTime.UtcNow.Date.AddDays(1),
                Status = electricianProfile is not null ? ServiceRequestStatus.Assigned : ServiceRequestStatus.Pending,
                EstimatedCost = 1500.00m,
                CreatedAt = DateTime.UtcNow
            });

            context.MaintenanceSchedules.Add(new MaintenanceSchedule
            {
                CustomerId = customerUser.Id,
                Title = "Quarterly Panel Inspection",
                Category = ComplaintCategory.Meter,
                Frequency = MaintenanceFrequency.Quarterly,
                NextDueDate = DateTime.UtcNow.AddDays(20),
                PreferredElectricianId = electricianProfile?.Id,
                IsActive = true
            });

            await context.SaveChangesAsync();
        }
    }
}
