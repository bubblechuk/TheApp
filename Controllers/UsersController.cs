using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheApp.Database;
using TheApp.ViewModels;


namespace TheApp.Controllers;
[Authorize]
public class UsersController(TheAppContext context) : Controller
{
    public IActionResult Index(string? search,
        string sortBy = "Name",
        bool? sortOrder = false)
    {
        ViewBag.Columns = new SortColumn[]
        {
            new() { Label = "Name", Key = "Name" },
            new() { Label = "E-mail", Key = "Email" },
            new() { Label = "Status", Key = "Status" },
            new() { Label = "Last Login", Key = "LastLogin" },
        };

        var users = context.Users.Include(u => u.Status);
        var query = context.Users
            .AsNoTracking()
            .Include(u => u.Status)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.Name.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                u.Status.Name.ToLower().Contains(term));
        }

        var descending = sortOrder ?? false;

        query = (sortBy, descending) switch
        {
            ("Email", false) => query.OrderBy(u => u.Email),
            ("Email", true) => query.OrderByDescending(u => u.Email),
            ("Status", false) => query.OrderBy(u => u.Status.Name),
            ("Status", true) => query.OrderByDescending(u => u.Status.Name),
            ("LastLogin", false) => query.OrderBy(u => u.LastLogin),
            ("LastLogin", true) => query.OrderByDescending(u => u.LastLogin),
            ("Name", true) => query.OrderByDescending(u => u.Name),
            _ => query.OrderBy(u => u.Name)
        };

        var vm = query
            .Select(u => new UserViewModel
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Status = u.Status.Name,
                LastLogin = u.LastLogin,
                IsSelected = false
            })
            .ToList();
        ViewBag.SearchQuery = search;
        ViewBag.SortBy = sortBy;
        ViewBag.SortOrder = sortOrder;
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
            if (user.StatusId != blockedStatus.Id)
            {
                user.StatusBeforeBlockId = user.StatusId;
                user.StatusId = blockedStatus.Id;
            }
        }

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [ValidateAntiForgeryToken]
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

        var statuses = await context.Statuses
            .ToDictionaryAsync(s => s.Name, s => s.Id);

        if (!statuses.TryGetValue("Blocked", out var blockedStatusId))
            return Problem("Status 'Blocked' not found.");

        if (!statuses.TryGetValue("Active", out var activeStatusId))
            return Problem("Status 'Active' not found.");

        var unverifiedStatusId = statuses.GetValueOrDefault("Unverified");

        var selectedUsers = await context.Users
            .Where(u => selectedIds.Contains(u.Id) && u.StatusId == blockedStatusId)
            .ToListAsync();

        foreach (var user in selectedUsers)
        {
            if (user.StatusBeforeBlockId.HasValue && user.StatusBeforeBlockId.Value != blockedStatusId)
            {
                user.StatusId = user.StatusBeforeBlockId.Value;
            }
            else
            {
                user.StatusId = unverifiedStatusId != 0 ? unverifiedStatusId : activeStatusId;
            }

            user.StatusBeforeBlockId = null;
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