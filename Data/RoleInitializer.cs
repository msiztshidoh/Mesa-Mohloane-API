using Microsoft.AspNetCore.Identity;
using _2230673Mesa_Mohloane_API.Models;
using System.Security.Claims;

namespace _2230673Mesa_Mohloane_API.Data
{
    public static class RoleInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // ========== CREATING ROLES ==========
            string[] roleNames = { "Citizen", "Contractor", "Admin", "Auditor" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                    Console.WriteLine($"✅ Role '{roleName}' created");
                }
            }

            // ========== SEED CITIZENS ==========
            // Citizen 1
            string citizenEmail = "citizen@mesa-mohloane.com";
            string citizenPassword = "Citizen@4321";
            if (await userManager.FindByEmailAsync(citizenEmail) == null)
            {
                var citizen = new ApplicationUser
                {
                    UserName = citizenEmail,
                    Email = citizenEmail,
                    FullName = "Citizen User",
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(citizen, citizenPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(citizen, "Citizen");
                    Console.WriteLine($"✅ Citizen '{citizenEmail}' created");
                }
            }

            // Citizen 2
            string florenceEmail = "florence.citizen@mesa-mohloane.com";
            string florencePassword = "Florence@4321";
            if (await userManager.FindByEmailAsync(florenceEmail) == null)
            {
                var florence = new ApplicationUser
                {
                    UserName = florenceEmail,
                    Email = florenceEmail,
                    FullName = "Florence Citizen",
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(florence, florencePassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(florence, "Citizen");
                    Console.WriteLine($"✅ Citizen '{florenceEmail}' created");
                }
            }

            // ========== SEED CONTRACTORS ==========
            // Contractor 1 - MDM Construction
            string mdmEmail = "mdmcontractor@mesa-mohloane.com";
            string mdmPassword = "MdmContractor@4321";
            if (await userManager.FindByEmailAsync(mdmEmail) == null)
            {
                var mdm = new ApplicationUser
                {
                    UserName = mdmEmail,
                    Email = mdmEmail,
                    FullName = "MDM Construction",
                    AverageRating = 4.5,
                    OnTimePercentage = 0.85,
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(mdm, mdmPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(mdm, "Contractor");
                    Console.WriteLine($"✅ Contractor '{mdmEmail}' created");
                }
            }

            // Contractor 2 - XYZ Builders
            string xyzEmail = "xyzbuilders@mesa-mohloane.com";
            string xyzPassword = "XyzBuilders@4321";
            if (await userManager.FindByEmailAsync(xyzEmail) == null)
            {
                var xyz = new ApplicationUser
                {
                    UserName = xyzEmail,
                    Email = xyzEmail,
                    FullName = "XYZ Builders",
                    AverageRating = 3.8,
                    OnTimePercentage = 0.70,
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(xyz, xyzPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(xyz, "Contractor");
                    Console.WriteLine($"✅ Contractor '{xyzEmail}' created");
                }
            }

            // Contractor 3 - Hope Company Ltd
            string hopeEmail = "hopecompany@mesa-mohloane.com";
            string hopePassword = "HopeCompany@4321";
            if (await userManager.FindByEmailAsync(hopeEmail) == null)
            {
                var hope = new ApplicationUser
                {
                    UserName = hopeEmail,
                    Email = hopeEmail,
                    FullName = "Hope Company Ltd",
                    AverageRating = 4.9,
                    OnTimePercentage = 0.95,
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(hope, hopePassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(hope, "Contractor");
                    Console.WriteLine($"✅ Contractor '{hopeEmail}' created");
                }
            }

            // Contractor 4 - Hummer IT
            string hummerEmail = "hummerit@mesa-mohloane.com";
            string hummerPassword = "HummerIt@4321";
            if (await userManager.FindByEmailAsync(hummerEmail) == null)
            {
                var hummer = new ApplicationUser
                {
                    UserName = hummerEmail,
                    Email = hummerEmail,
                    FullName = "Hummer IT",
                    AverageRating = 4.2,
                    OnTimePercentage = 0.88,
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(hummer, hummerPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(hummer, "Contractor");
                    Console.WriteLine($"✅ Contractor '{hummerEmail}' created");
                }
            }

            // ========== SEED ADMIN ==========
            string adminEmail = "admin@mesa-mohloane.com";
            string adminPassword = "Admin@4321";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                    Console.WriteLine($"✅ Admin '{adminEmail}' created");
                }
            }

            // ========== SEED AUDITOR ==========
            string auditorEmail = "auditor@mesa-mohloane.com";
            string auditorPassword = "Auditor@4321";
            if (await userManager.FindByEmailAsync(auditorEmail) == null)
            {
                var auditor = new ApplicationUser
                {
                    UserName = auditorEmail,
                    Email = auditorEmail,
                    FullName = "Auditor User",
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(auditor, auditorPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(auditor, "Auditor");
                    Console.WriteLine($"✅ Auditor '{auditorEmail}' created");
                }
            }

            Console.WriteLine("✅ Database seeding completed!");
            Console.WriteLine("   Users can login with their email and password.");
        }
    }
}