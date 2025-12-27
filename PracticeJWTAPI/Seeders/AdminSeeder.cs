using Microsoft.AspNetCore.Identity;
using PracticeJWTAPI.Data;
using System.Data;

namespace PracticeJWTAPI.Seeders
{
    public static class AdminSeeder
    {
        public static async Task SeedAdminAsync(IServiceProvider service)
        {
            // 👉 userManager-এর মধ্যে UserManager<ApplicationUser> class-এর একটি ready object (instance) জমা হয়।
            // userManager object-এর ভেতরে থাকে 👇 User সম্পর্কিত সব method : userManager.FindByEmailAsync(adminEmail); userManager.CreateAsync(adminUser, adminPassword); userManager.AddToRoleAsync(adminUser, "Admin"); ei userManager object-er মাধ্যমে user সম্পর্কিত sob কাজ করা যায়

            var userManager = service.GetRequiredService<UserManager<ApplicationUser>>();

            // 👉 roleManager-এর মধ্যে RoleManager<IdentityRole> class-এর একটি ready object (instance) জমা হয়।
            // roleManager object-এর ভেতরে থাকে 👇 Role সম্পর্কিত সব method : roleManager.RoleExistsAsync("Admin"); roleManager.CreateAsync(new IdentityRole("User")); roleManager.DeleteAsync(role); ei roleManager object-er মাধ্যমে role সম্পর্কিত sob কাজ করা যায়
            var roleManager = service.GetRequiredService<RoleManager<IdentityRole>>();

            // 🔹 Admin credentials (temporary / dev)
            string adminEmail = "admin@system.com";
            string adminPassword = "Admin@123";

            // 1️⃣ Admin role ensure
            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                await roleManager.CreateAsync(new IdentityRole("Admin"));
            }

            // 2️⃣ Admin user check
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Name = "System Admin"
                };

                // 3️⃣ Create admin
                await userManager.CreateAsync(adminUser, adminPassword);

                // 4️⃣ Assign Admin role
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }
    }
}
