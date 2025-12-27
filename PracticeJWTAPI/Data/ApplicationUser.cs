using Microsoft.AspNetCore.Identity;

namespace PracticeJWTAPI.Data
{
    public class ApplicationUser : IdentityUser
    {
        public string Name { get; set; }
        //public int Phone_Number { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime RefreshTokenExpiry { get; set; }

    }
}
