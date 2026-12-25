using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheApp.Database;
using TheApp.Database.Models;
using TheApp.Services;
using TheApp.ViewModels;

namespace TheApp.Controllers;

public class AuthController(
    TheAppContext context,
    IPasswordHasher passwordHasher,
    IJwtService jwtService,
    IEmailSender emailSender) : Controller
{

    public IActionResult SignIn()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Users");
        return View();
    }
    public IActionResult SignUp()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Users");
        return View();
    } 
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> SignIn(SignInViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();

        var user = await context.Users
            .Include(u => u.Status)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        if (user is null || !passwordHasher.VerifyPassword(model.Password, user.PasswordHash))
        {
            TempData["StatusMessage"] = "Invalid e-mail or password.";
            TempData["StatusType"] = "danger";
            return RedirectToAction(nameof(SignIn));
        }

        if (string.Equals(user.Status.Name, "blocked", StringComparison.OrdinalIgnoreCase))
        {
            TempData["StatusMessage"] = "Your account is blocked.";
            TempData["StatusType"] = "warning";
            return RedirectToAction(nameof(SignIn));
        }

        user.LastLogin = DateTime.UtcNow;
        await context.SaveChangesAsync();

        var (token, expiresAtUtc) = jwtService.GenerateToken(user);

        Response.Cookies.Append("AccessToken", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = expiresAtUtc
        });

        return RedirectToAction("Index", "Users");
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> SignUp(SignUpViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();

        var unverifiedStatus = await context.Statuses
            .FirstOrDefaultAsync(s => s.Name == "Unverified");

        if (unverifiedStatus is null)
        {
            ModelState.AddModelError(string.Empty, "System error: 'Unverified' status is not configured.");
            return View(model);
        }

        var user = new User
        {
            Name = model.Name.Trim(),
            Email = normalizedEmail,
            PasswordHash = passwordHasher.HashPassword(model.Password),
            StatusId = unverifiedStatus.Id
        };

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

        var confirmationToken = new EmailConfirmationToken
        {
            User = user,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };

        context.Users.Add(user);
        context.EmailConfirmationTokens.Add(confirmationToken);

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.Email), "A user with this e-mail already exists.");
            return View(model);
        }

        var confirmUrl = Url.Action(
            nameof(ConfirmEmail),
            "Auth",
            new { token = rawToken },
            Request.Scheme)!;

        _ = Task.Run(() => emailSender.SendConfirmationEmailAsync(user.Email, user.Name, confirmUrl));

        TempData["StatusMessage"] = "Registration successful. Confirmation email has been sent.";
        return RedirectToAction(nameof(SignIn));
    }
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string token, CancellationToken ct = default)
    {
        var isAuthenticated = User.Identity?.IsAuthenticated == true;

        IActionResult RedirectWithMessage(string message, string type = "info")
        {
            TempData["StatusMessage"] = message;
            TempData["StatusType"] = type;

            return isAuthenticated
                ? RedirectToAction("Index", "Users")
                : RedirectToAction(nameof(SignIn));
        }

        if (string.IsNullOrWhiteSpace(token))
            return RedirectWithMessage("Invalid or missing confirmation token.", "danger");

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));

        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var confirmationToken = await context.EmailConfirmationTokens
            .Include(t => t.User)
            .ThenInclude(u => u.Status)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        if (confirmationToken is null || confirmationToken.UsedAt is not null)
            return RedirectWithMessage("Confirmation link is invalid or has already been used.", "warning");

        if (confirmationToken.ExpiresAt <= DateTime.UtcNow)
            return RedirectWithMessage("Confirmation link has expired.", "warning");

        var user = confirmationToken.User;
        var isBlocked = string.Equals(user.Status.Name, "Blocked", StringComparison.OrdinalIgnoreCase);

        if (!isBlocked)
        {
            var activeStatus = await context.Statuses
                .FirstOrDefaultAsync(s => s.Name == "Active", ct);

            if (activeStatus is null)
                return RedirectWithMessage("System error: 'Active' status is not configured.", "danger");

            user.StatusId = activeStatus.Id;
        }

        confirmationToken.UsedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var message = isBlocked
            ? $"E-mail {user.Email} confirmed, but this account remains blocked."
            : $"E-mail {user.Email} confirmed. Account is now Active.";

        return RedirectWithMessage(message, isBlocked ? "warning" : "success");
    }
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Users");

        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);

        if (user is not null)
        {
            var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

            var resetToken = new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };

            context.PasswordResetTokens.Add(resetToken);
            await context.SaveChangesAsync(ct);

            var resetUrl = Url.Action(
                nameof(ResetPassword),
                "Auth",
                new { email = user.Email, token = rawToken },
                Request.Scheme)!;

            _ = Task.Run(() => emailSender.SendPasswordResetEmailAsync(user.Email, user.Name, resetUrl));
        }

        TempData["StatusMessage"] = $"If an account exists for {model.Email.Trim()}, a reset link has been sent.";
        TempData["StatusType"] = "info";
        return RedirectToAction(nameof(SignIn));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(string? email, string? token, CancellationToken ct = default)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Users");

        if (string.IsNullOrWhiteSpace(token))
        {
            TempData["StatusMessage"] = "Invalid or missing password reset token.";
            TempData["StatusType"] = "danger";
            return RedirectToAction(nameof(SignIn));
        }

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));
        var resetToken = await context.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        if (resetToken is null || resetToken.UsedAt is not null || resetToken.ExpiresAt <= DateTime.UtcNow)
        {
            TempData["StatusMessage"] = "Reset link is invalid, expired, or has already been used.";
            TempData["StatusType"] = "warning";
            return RedirectToAction(nameof(SignIn));
        }

        return View(new ResetPasswordViewModel
        {
            Email = email ?? resetToken.User.Email,
            Token = token
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(model.Token.Trim())));

        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var resetToken = await context.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        if (resetToken is null ||
            resetToken.UsedAt is not null ||
            resetToken.ExpiresAt <= DateTime.UtcNow ||
            !string.Equals(resetToken.User.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            TempData["StatusMessage"] = "Reset link is invalid, expired, or has already been used.";
            TempData["StatusType"] = "warning";
            return RedirectToAction(nameof(SignIn));
        }

        resetToken.User.PasswordHash = passwordHasher.HashPassword(model.NewPassword);
        resetToken.UsedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        TempData["StatusMessage"] = "Password has been reset. You can now sign in.";
        TempData["StatusType"] = "success";
        return RedirectToAction(nameof(SignIn));
    }
    [HttpPost]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("AccessToken", new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        return RedirectToAction(nameof(SignIn));
    }
}