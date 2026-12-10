using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VehicleRentalSystem.Models;
using VehicleRentalSystem.Services;

namespace VehicleRentalSystem.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ActivityLogService _activityLog;

    public AccountController(
        SignInManager<IdentityUser> signInManager,
        ActivityLogService activityLog)
    {
        _signInManager = signInManager;
        _activityLog = activityLog;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var email = vm.Email.Trim();

        var result = await _signInManager.PasswordSignInAsync(
            email,
            vm.Password,
            vm.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            await _activityLog.LogAsync(
                category: "Auth",
                action: "LoginSuccess",
                description: $"User '{email}' logged in successfully.",
                userEmail: email,
                entityName: "AspNetUsers",
                entityId: email);

            if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);

            return RedirectToAction("Index", "Bookings");
        }

        await _activityLog.LogAsync(
            category: "Auth",
            action: "LoginFailed",
            description: $"Failed login attempt for '{email}'.",
            userEmail: email,
            entityName: "AspNetUsers",
            entityId: email);

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var currentUser = User.Identity?.Name;
        await _signInManager.SignOutAsync();

        await _activityLog.LogAsync(
            category: "Auth",
            action: "Logout",
            description: $"User '{currentUser ?? "Unknown"}' logged out.",
            userEmail: currentUser,
            entityName: "AspNetUsers",
            entityId: currentUser);

        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}