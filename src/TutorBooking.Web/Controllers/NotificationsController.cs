using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Services;

namespace TutorBooking.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly AppDbContext _db;
    public NotificationsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var uid = User.GetId();
        var list = await _db.Notifications.Where(n => n.UserId == uid)
            .OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync();
        var snapshot = list.Select(n => new { n.Text, n.CreatedAt, n.IsRead }).ToList();
        foreach (var n in list) n.IsRead = true;
        await _db.SaveChangesAsync();
        return View(snapshot.Select(x => (x.Text, x.CreatedAt, x.IsRead)).ToList());
    }
}
