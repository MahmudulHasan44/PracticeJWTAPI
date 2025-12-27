using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using PracticeJWTAPI.Data;
using PracticeJWTAPI.Model;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PracticeJWTAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;
        private readonly string? jwtkey;
        private readonly string? jwtIssuer;
        private readonly string? jwtAudience;
        private readonly int jwtExpiry;

        public UserController(UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
            jwtkey = configuration["Jwt:Key"];
            jwtIssuer = configuration["Jwt:Issuer"];
            jwtAudience = configuration["Jwt:Audience"];
            jwtExpiry = int.Parse(configuration["Jwt:ExpiryInMinutes"]);


        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel registerModel)
        {
            if (registerModel == null || string.IsNullOrEmpty(registerModel.Name)
                || string.IsNullOrEmpty(registerModel.Email)
                || string.IsNullOrEmpty(registerModel.Password))
            {
                return BadRequest("Invalid Register");
            }
            var existingUser = await userManager.FindByEmailAsync(registerModel.Email);
            if (existingUser != null)
            {
                return BadRequest("User already exists");
            }

            var newUser = new ApplicationUser
            {
                UserName = registerModel.Email,
                Email = registerModel.Email,
                Name = registerModel.Name
                
            };

            var result = await userManager.CreateAsync(newUser, registerModel.Password);
            if (!result.Succeeded)
            {
                return BadRequest("User registration failed");
            }

            var roleResult = await userManager.AddToRoleAsync(newUser, "User");
            if (!roleResult.Succeeded) return BadRequest(roleResult.Errors);
            return Ok("User registered successfully");
        }

        //[HttpPost("Login")]
        //public async Task<IActionResult> Login([FromBody] LoginModel loginModel)
        //{
        //    var useremail = await userManager.FindByEmailAsync(loginModel.Email);
        //    if (useremail == null)
        //    {
        //        return Unauthorized("Invalid Email or Password");
        //    }
        //    var userpassword = await signInManager.CheckPasswordSignInAsync(useremail, loginModel.Password, false);
        //    if (!userpassword.Succeeded)
        //    {
        //        return Unauthorized("Invalid Email or Password");
        //    }

        //    var token = GenerateJwtToken(useremail);
        //    return Ok(new { success = true, Token = token });
        //}


        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginModel loginModel)
        {
            var user = await userManager.FindByEmailAsync(loginModel.Email);
            if (user == null)
                return Unauthorized("Invalid Email or Password");

            var passwordCheck = await signInManager
                .CheckPasswordSignInAsync(user, loginModel.Password, false);

            if (!passwordCheck.Succeeded)
                return Unauthorized("Invalid Email or Password");

            // 🔐 Access Token
            var accessToken = await GenerateJwtToken(user);

            // 🔁 Refresh Token
            var refreshToken = Guid.NewGuid().ToString();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);

            await userManager.UpdateAsync(user);

            return Ok(new
            {
                success = true,
                token = accessToken,
                refreshToken = refreshToken
            });
        }


        private async Task<string> GenerateJwtToken(ApplicationUser useremail)
        {
            var roles = await userManager.GetRolesAsync(useremail);

            var Claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, useremail.Id),
                new Claim(JwtRegisteredClaimNames.Email, useremail.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("Name", useremail.Name),
                new Claim(ClaimTypes.NameIdentifier, useremail.Id)



            };

            foreach (var role in roles)
            {
                Claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtkey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                claims: Claims,
                expires: DateTime.Now.AddMinutes(jwtExpiry),
                signingCredentials: creds
                );
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        //[HttpPost("Logout")]
        //public async Task<IActionResult> Logout()
        //{
        //    await signInManager.SignOutAsync();
        //    return Ok("User logged out successfully");
        //}

        [Authorize]
        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await userManager.FindByIdAsync(userId);

            user.RefreshToken = null;
            user.RefreshTokenExpiry = DateTime.MinValue;

            await userManager.UpdateAsync(user);

            return Ok("Logged out successfully");
        }


        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await userManager.FindByIdAsync(userId);

            if (user == null)
                return Unauthorized("User not found");

            var result = await userManager.ChangePasswordAsync(
                user, model.OldPassword, model.NewPassword);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok("Password changed successfully");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("admin/reset-password")]
        public async Task<IActionResult> AdminResetPassword([FromBody] ResetPasswordModel model)
        {
            var user = await userManager.FindByEmailAsync(model.Email);
            if (user == null) return NotFound("User not found");

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var result = await userManager.ResetPasswordAsync(user, token, model.NewPassword);

            if (!result.Succeeded) return BadRequest(result.Errors);

            return Ok("Admin reset password successful");
        }

        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenModel model)
        {
            var principal = GetPrincipalFromExpiredToken(model.Token);
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            var user = await userManager.FindByIdAsync(userId);

            if (user == null ||
                user.RefreshToken != model.RefreshToken ||
                user.RefreshTokenExpiry < DateTime.UtcNow)
            {
                return Unauthorized("Invalid refresh token");
            }

            var newAccessToken = await GenerateJwtToken(user);
            var newRefreshToken = Guid.NewGuid().ToString();

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
            await userManager.UpdateAsync(user);

            return Ok(new
            {
                token = newAccessToken,
                refreshToken = newRefreshToken
            });
        }

        private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
        {
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtkey)),
                ValidateLifetime = false
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(
                token, tokenValidationParameters, out SecurityToken securityToken);

            return principal;
        }


    }
}
