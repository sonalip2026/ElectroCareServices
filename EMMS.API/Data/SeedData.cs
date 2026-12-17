using System;
using EMMS.API.Models;
using EMMS.API.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Data;

public class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<EmmsDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = ["Admin", "Electrician", "Customer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 1. Seed Admin user
        var adminEmail = "admin@electrocare.local";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "ElectroCare Admin",
                Address = "Kothrud, Pune",
                CreatedAt = DateTime.UtcNow
            };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // 2. Seed at least 3 electricians (each with an Electrician user account)
        var electricianSeeds = new[]
        {
            (Email: "ramesh.elec@electrocare.local", Name: "Ramesh Kulkarni", Phone: "9822011101", Area: "Kothrud", Spec: ComplaintCategory.WiringInverter, Exp: 6, Available: true),
            (Email: "suresh.elec@electrocare.local", Name: "Suresh Patil", Phone: "9822011102", Area: "Baner", Spec: ComplaintCategory.AirConditioner, Exp: 4, Available: true),
            (Email: "mahesh.elec@electrocare.local", Name: "Mahesh Jadhav", Phone: "9822011103", Area: "Hadapsar", Spec: ComplaintCategory.Meter, Exp: 8, Available: false)
        };

        foreach (var e in electricianSeeds)
        {
            var elecUser = await userManager.FindByEmailAsync(e.Email);
            if (elecUser is null)
            {
                elecUser = new ApplicationUser
                {
                    UserName = e.Email,
                    Email = e.Email,
                    EmailConfirmed = true,
                    FullName = e.Name,
                    Address = e.Area,
                    CreatedAt = DateTime.UtcNow
                };
                await userManager.CreateAsync(elecUser, "Electrician@123");
                await userManager.AddToRoleAsync(elecUser, "Electrician");
            }

            if (!await context.Electricians.AnyAsync(x => x.UserId == elecUser.Id))
            {
                context.Electricians.Add(new Electrician
                {
                    UserId = elecUser.Id,
                    PhoneNumber = e.Phone,
                    ServiceArea = e.Area,
                    Specialization = e.Spec,
                    ExperienceYears = e.Exp,
                    IsAvailable = e.Available,
                    IsActive = true
                });
            }
        }
        await context.SaveChangesAsync();

        // 3. Seed 5 sample customers with complaints
        var customerSeeds = new[]
        {
            (Email: "cust1@electrocare.local", Name: "Ananya Deshmukh", Area: "Kothrud, Pune", Title: "Inverter backup switching off", Desc: "Home inverter trips immediately on power cut.", Cat: ComplaintCategory.WiringInverter, Prio: ComplaintPriority.High),
            (Email: "cust2@electrocare.local", Name: "Vikram Gokhale", Area: "Baner, Pune", Title: "Split AC not cooling", Desc: "Indoor unit runs but no cold air after 20 minutes.", Cat: ComplaintCategory.AirConditioner, Prio: ComplaintPriority.Medium),
            (Email: "cust3@electrocare.local", Name: "Pooja Joshi", Area: "Hadapsar, Pune", Title: "Meter display blinking", Desc: "Digital meter display flickers with high load.", Cat: ComplaintCategory.Meter, Prio: ComplaintPriority.Emergency),
            (Email: "cust4@electrocare.local", Name: "Nikhil Pawar", Area: "Viman Nagar, Pune", Title: "Hall ceiling fan humming", Desc: "Fan makes a low buzz and spins slowly.", Cat: ComplaintCategory.Fan, Prio: ComplaintPriority.Low),
            (Email: "cust5@electrocare.local", Name: "Snehal More", Area: "Wakad, Pune", Title: "Courtyard lighting circuit dead", Desc: "Outdoor LED lights stopped working after rain.", Cat: ComplaintCategory.Lighting, Prio: ComplaintPriority.Medium)
        };

        foreach (var c in customerSeeds)
        {
            var custUser = await userManager.FindByEmailAsync(c.Email);
            if (custUser is null)
            {
                custUser = new ApplicationUser
                {
                    UserName = c.Email,
                    Email = c.Email,
                    EmailConfirmed = true,
                    FullName = c.Name,
                    Address = c.Area,
                    CreatedAt = DateTime.UtcNow
                };
                await userManager.CreateAsync(custUser, "Customer@123");
                await userManager.AddToRoleAsync(custUser, "Customer");
            }

            if (!await context.Complaints.AnyAsync(x => x.CustomerId == custUser.Id))
            {
                context.Complaints.Add(new Complaint
                {
                    CustomerId = custUser.Id,
                    Title = c.Title,
                    Description = c.Desc,
                    ServiceAddress = c.Area,
                    Category = c.Cat,
                    Priority = c.Prio,
                    Status = ComplaintStatus.Open,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }
        await context.SaveChangesAsync();
    }
}
