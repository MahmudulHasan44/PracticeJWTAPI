
using Microsoft.AspNetCore.Identity;  // এখানে আছে: IdentityRole → Class, RoleManager<T> → Class

namespace PracticeJWTAPI.Seeders
{
    // কেন static? এই class-এর object বানানোর দরকার নেই শুধু একবার call করলেই কাজ হবে Program.cs থেকে সরাসরি call করা যাবে
    public static class RoleSeeder
    {
        // SeedRolesAsync : Method
        // Task : Class(System.Threading.Tasks)
        // IServiceProvider : eti ekti Interface ebong এটা ASP.NET Core DI container সব registered service এখান থেকে resolve করা হয় jemon: এখান থেকে RoleManager, UserManager পাওয়া যায়
        public static async Task SeedRolesAsync(IServiceProvider service)
        {
            // RoleManager<T> : Class
            // IdentityRole : Class
            // Service er maddome Dependency Injection (DI) container থেকে RoleManager নিচ্ছি . RoleManager<IdentityRole> দিয়ে: Role আছে কিনা check korchi othoba er maddhome Role create/ delete/ check kore 
            var roleManager = service.GetRequiredService<RoleManager<IdentityRole>>();

            if (!await roleManager.RoleExistsAsync("Admin"))
                await roleManager.CreateAsync(new IdentityRole("Admin"));

            if (!await roleManager.RoleExistsAsync("User"))
                await roleManager.CreateAsync(new IdentityRole("User"));
        }
    }
}
