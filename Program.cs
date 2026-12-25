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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) &&
                    context.Request.Cookies.TryGetValue("AccessToken", out var token))
                {
                    context.Token = token;
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var userIdClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out var userId))
                {
                    context.Fail("Invalid user claim.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<TheAppContext>();
                var user = await db.Users
                    .AsNoTracking()
                    .Include(u => u.Status)
                    .FirstOrDefaultAsync(u => u.Id == userId, context.HttpContext.RequestAborted);

                if (user is null || string.Equals(user.Status?.Name, "Blocked", StringComparison.OrdinalIgnoreCase))
                {
                    context.Fail("User is blocked or deleted.");
                }
            },
            OnAuthenticationFailed = context =>
            {
                if (context.Request.Cookies.ContainsKey("AccessToken"))
                {
                    context.Response.Cookies.Delete("AccessToken");
                }
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                context.HandleResponse();

                if (context.Response.HasStarted)
                    return Task.CompletedTask;

                context.Response.Cookies.Delete("AccessToken");

                var path = context.Request.Path;
                if (!path.StartsWithSegments("/Auth/SignIn", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Redirect($"/Auth/SignIn");
                }

                return Task.CompletedTask;
            }
        };
    });

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TheAppContext>();
    await db.Database.MigrateAsync();
}
await DbInitializer.Init(app.Services);


app.UseStaticFiles();
app.UseRouting();
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/" && HttpMethods.IsGet(context.Request.Method))
    {
        context.Response.Redirect("/Users", permanent: false);
        return;
    }

    await next();
});
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();