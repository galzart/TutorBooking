using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;
using TutorBooking.Web.ViewModels;

namespace TutorBooking.Web.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    public AccountController(AppDbContext db) => _db = db;

    [HttpGet]
    public IActionResult Register() => View(new RegisterVm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        // Админом через форму зарегистрироваться нельзя
        if (vm.Role != RoleNames.Student && vm.Role != RoleNames.Tutor)
            ModelState.AddModelError(nameof(vm.Role), "Недопустимая роль");

        var email = vm.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(vm.Email), "Пользователь с таким email уже существует");

        if (!ModelState.IsValid) return View(vm);

        var role = await _db.Roles.FirstAsync(r => r.Name == vm.Role);
        var user = new User
        {
            Email = email,
            FullName = vm.FullName.Trim(),
            PasswordHash = PasswordService.Hash(vm.Password),
            RoleId = role.Id
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        if (role.Name == RoleNames.Tutor)
        {
            _db.TutorProfiles.Add(new TutorProfile { UserId = user.Id });
            await _db.SaveChangesAsync();
        }

        await SignInAsync(user, role.Name);
        return role.Name == RoleNames.Tutor
            ? RedirectToAction("Profile", "Cabinet")
            : RedirectToAction("Index", "Tutors");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginVm { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || !PasswordService.Verify(vm.Password, user.PasswordHash))
        {
            ModelState.AddModelError("", "Неверный email или пароль");
            return View(vm);
        }

        await SignInAsync(user, user.Role.Name);

        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
            return Redirect(vm.ReturnUrl);

        return user.Role.Name switch
        {
            RoleNames.Admin => RedirectToAction("Index", "Admin"),
            RoleNames.Tutor => RedirectToAction("Index", "Cabinet"),
            _ => RedirectToAction("Index", "Tutors")
        };
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Denied() => View();

    private Task SignInAsync(User user, string roleName)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, roleName)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
}
