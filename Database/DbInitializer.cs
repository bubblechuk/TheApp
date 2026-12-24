using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TheApp.Database.Models;
namespace TheApp.Database;

public static class DbInitializer
{
    public static async Task Init(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TheAppContext>();

        var roles = new[]
        {
            new Status { Name = "Active" },
            new Status { Name = "Unverified" },
            new Status { Name = "Blocked" },
        };

        foreach (var status in roles)
        {
            if (!await context.Statuses.AnyAsync(s => s.Name == status.Name))
            {
                context.Statuses.Add(status);
            }
        }

        await context.SaveChangesAsync();
    }
}