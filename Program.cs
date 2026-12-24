using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TheApp.Database;
using dotenv.net;
using TheApp.Services;

var builder = WebApplication.CreateBuilder(args);
DotEnv.Load();
var env = DotEnv.Read();
builder.Services.AddDbContext<TheAppContext>(options => options.UseNpgsql(env["CONNSTRING"]));
builder.Services.AddScoped<IEmailSender, MailRuEmailSender>();
builder.Services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddControllersWithViews();
builder.Services.AddAuthorization();
builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters()
        {
            ValidateIssuer = true,
            ValidIssuer = env["ISSUER"],
            ValidateAudience = true,
            ValidAudience = env["AUDIENCE"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(env["KEY"]!)
            ),
            NameClaimType = ClaimTypes.Name,
            ClockSkew = TimeSpan.Zero
        };
    });

var app = builder.Build();

await DbInitializer.Init(app.Services);


app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();