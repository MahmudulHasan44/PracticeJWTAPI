using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PracticeJWTAPI.Data;
using PracticeJWTAPI.Middleware;
using PracticeJWTAPI.Seeders;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

//builder.Services.AddSwaggerGen(c =>
//{
//    c.SwaggerDoc("v1", new() { Title = "PracticeJWTAPI", Version = "v1" });

//    // JWT Bearer token support
//    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
//    {
//        Name = "Authorization",
//        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
//        Scheme = "Bearer",
//        BearerFormat = "JWT",
//        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
//        Description = "Enter 'Bearer' [space] and then your valid token."
//    });

//    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
//    {
//        {
//            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
//            {
//                Reference = new Microsoft.OpenApi.Models.OpenApiReference
//                {
//                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
//                    Id = "Bearer"
//                }
//            },
//            new string[] {}
//        }
//    });
//});

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("dbcs")));

//Configure Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole> (options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 5;
}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();

// Configure JWT Authentication

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.UseSwagger();
    app.MapOpenApi();
    app.UseSwaggerUI(options => {
        options.SwaggerEndpoint("/openapi/v1.json", "PracticeAPI");
    });
}



// ?? ??? ????? ???????????? ???? ????? ??? ???? ???? **service scope** ???? ??? ??,
// ???? ASP.NET Core Identity–?? `UserManager`, `RoleManager` ??? `DbContext`–?? ??? ??????????? **scoped lifetime** ??????? ???
// ??? ????? ?????? application-level container ???? ?????????? ??????? ??? ??? ???
// `app.Services.CreateScope()` ???? ??????? scope ???? ??? ??? `using` ???? ??????? ??? ?? ??? ??? ??? ?? scoped service ???????? dispose ??? ?????
// ???? `scope.ServiceProvider` ???? ???? scoped `IServiceProvider` ????? ??, ???? Dependency Injection container ?????? ??? ???
// ??? ???? ????? `UserManager` ? `RoleManager` resolve ??? ??? ?? `services` ????????? `RoleSeeder.SeedRolesAsync` ????? ?????? ???
// ???? database–? “Admin” ? “User” role ??? ???? ?? ??? ??? ??? ?? ????? ???? ???, ?? `AdminSeeder.SeedAdminAsync` ??????? admin user ??? ???? ????? ???,
// ?? ????? ???? admin user ???? ??? ??? ???? “Admin” role assign ???? ??? ???????????? ??????? ????? ????????? ????????? role ? admin user ??????????? database–? ???? ??? ???,
// ???? API call ?? user action ??????

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    await RoleSeeder.SeedRolesAsync(services);
    await AdminSeeder.SeedAdminAsync(services);
}

// amra je exception middleware ta baniechi seta ke ekhane use korbo jate kore globally exception handle kora jai
app.UseMiddleware<ExceptionMiddleware>();


app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();



