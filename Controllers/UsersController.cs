using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheApp.Database;
using TheApp.Database.Models;
using TheApp.ViewModels;
//[Authorize]
public class UsersController(TheAppContext context) : Controller
{
    public IActionResult Index()
    {
        ViewBag.Columns = new SortColumn[]
        {
            new() { Label = "Name", Key = "Name" },
            new() { Label = "E-mail", Key = "Email" },
            new() { Label = "Status", Key = "Status" },
            new() { Label = "Last Login", Key = "LastLogin" },
        };

        var users = context.Users.Include(u => u.Status);
        var vm = new List<UserViewModel>();
        foreach (var user in users)
        {
            vm.Add(new UserViewModel()
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Status = user.Status.Name,
                LastLogin = user.LastLogin,
                IsSelected = false
            });
        }



        return View(vm);
    }
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Block(List<UserViewModel> vm)
    {
        var selectedIds = vm
            .Where(u => u.IsSelected)
            .Select(u => u.Id)
            .Distinct()
            .ToList();

        if (selectedIds.Count == 0)
            return BadRequest("No users selected.");

        var blockedStatus = await context.Statuses
            .FirstOrDefaultAsync(s => s.Name == "Blocked");

        if (blockedStatus is null)
            return Problem("Status 'Blocked' not found.");

        var selectedUsers = await context.Users
            .Where(u => selectedIds.Contains(u.Id))
            .ToListAsync();

        foreach (var user in selectedUsers)
        {
            user.StatusId = blockedStatus.Id;
        }

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    public async Task<IActionResult> Unblock(List<UserViewModel> vm)
    {
        var selectedIds = vm
            .Where(u => u.IsSelected)
            .Select(u => u.Id)
            .Distinct()
            .ToList();

        if (selectedIds.Count == 0)
            return BadRequest("No users selected.");

        var unblockedStatus = await context.Statuses
            .FirstOrDefaultAsync(s => s.Name == "Active");

        if (unblockedStatus is null)
            return Problem("Status 'Unblocked' not found.");

        var selectedUsers = await context.Users
            .Where(u => selectedIds.Contains(u.Id))
            .ToListAsync();

        foreach (var user in selectedUsers)
        {
            user.StatusId = unblockedStatus.Id;
        }

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Delete(List<UserViewModel> vm)
    {
        var selectedIds = vm
            .Where(u => u.IsSelected)
            .Select(u => u.Id)
            .Distinct()
            .ToList();

        if (selectedIds.Count == 0)
            return BadRequest("No users selected.");

        var selectedUsers = await context.Users
            .Where(u => selectedIds.Contains(u.Id))
            .ToListAsync();
        
            context.Users.RemoveRange(selectedUsers);

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Clean(List<UserViewModel> vm)
    {
        var selectedIds = vm
            .Where(u => u.IsSelected)
            .Select(u => u.Id)
            .Distinct()
            .ToList();

        if (selectedIds.Count == 0)
            return BadRequest("No users selected.");
        var cleanedStatus = await context.Statuses
            .FirstOrDefaultAsync(s => s.Name == "Unverified");

        if (cleanedStatus is null)
            return Problem("Status 'Unverified' not found.");
        var selectedUsers = await context.Users
            .Where(u => selectedIds.Contains(u.Id) && u.StatusId == cleanedStatus.Id)
            .ToListAsync();
        
        context.Users.RemoveRange(selectedUsers);

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}