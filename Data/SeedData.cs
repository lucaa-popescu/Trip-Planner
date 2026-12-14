using Microsoft.AspNetCore.Identity;
using TripPlanner.Models;

namespace TripPlanner.Data
{
    public class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<Utilizator>>();

            string[] roluri = { "Membru", "Administrator" };

            foreach (var rol in roluri)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            const string adminEmail = "admin@example.com";
            const string adminPassword = "parolaParola123_";

            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new Utilizator
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Nume = "Admin sistem",
                    ContActiv = true,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Administrator");
                }
            }
        }
    }
}
