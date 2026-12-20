using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.ViewModels;

namespace TutorBooking.Web.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(new AdminIndexVm
    {
        Users = await _db.Users.CountAsync(),
        Tutors = await _db.TutorProfiles.CountAsync(),
        Bookings = await _db.Bookings.CountAsync(),
        PendingProfiles = await _db.TutorProfiles.CountAsync(t => t.Status == ProfileStatus.Pending),
        OpenComplaints = await _db.Complaints.CountAsync(c => !c.IsResolved)
    });

    // Модерация анкет
    public async Task<IActionResult> Profiles() =>
        View(await _db.TutorProfiles.AsNoTracking()
            .Include(t => t.User).Include(t => t.City)
            .Include(t => t.Subjects).ThenInclude(s => s.Subject)
            .OrderBy(t => t.Status).ThenBy(t => t.Id).ToListAsync());

    [HttpPost]
    public Task<IActionResult> Approve(int id) => SetStatusAsync(id, ProfileStatus.Approved, "Ваша анкета одобрена и опубликована.");

    [HttpPost]
    public Task<IActionResult> Reject(int id) => SetStatusAsync(id, ProfileStatus.Rejected, "Ваша анкета отклонена модератором. Исправьте её и отправьте повторно.");

    private async Task<IActionResult> SetStatusAsync(int id, ProfileStatus status, string message)
    {
        var p = await _db.TutorProfiles.FindAsync(id);
        if (p == null) return NotFound();
        p.Status = status;
        _db.Notifications.Add(new Notification { UserId = p.UserId, Text = message });
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Profiles));
    }

    // Справочники
    public async Task<IActionResult> Dictionaries() => View(new DictionariesVm
    {
        Subjects = await _db.Subjects.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
        Cities = await _db.Cities.AsNoTracking().OrderBy(c => c.Name).ToListAsync()
    });

    [HttpPost]
    public async Task<IActionResult> AddSubject(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length is > 0 and <= 80 && !await _db.Subjects.AnyAsync(s => s.Name == name))
        {
            _db.Subjects.Add(new Subject { Name = name });
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Dictionaries));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        var s = await _db.Subjects.FindAsync(id);
        if (s != null) { _db.Subjects.Remove(s); await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Dictionaries));
    }

    [HttpPost]
    public async Task<IActionResult> AddCity(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length is > 0 and <= 80 && !await _db.Cities.AnyAsync(c => c.Name == name))
        {
            _db.Cities.Add(new City { Name = name });
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Dictionaries));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCity(int id)
    {
        var c = await _db.Cities.FindAsync(id);
        if (c != null) { _db.Cities.Remove(c); await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Dictionaries));
    }

    // Жалобы
    public async Task<IActionResult> Complaints() =>
        View(await _db.Complaints.AsNoTracking()
            .Include(c => c.Author).Include(c => c.TutorProfile).ThenInclude(t => t.User)
            .OrderBy(c => c.IsResolved).ThenByDescending(c => c.CreatedAt).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Resolve(int id)
    {
        var c = await _db.Complaints.FindAsync(id);
        if (c != null) { c.IsResolved = true; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Complaints));
    }
}
