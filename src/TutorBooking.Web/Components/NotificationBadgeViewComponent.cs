using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Services;

namespace TutorBooking.Web.Components;

public class NotificationBadgeViewComponent : ViewComponent
{
    private readonly AppDbContext _db;
    public NotificationBadgeViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (User.Identity?.IsAuthenticated != true) return Content("");
        var uid = ((System.Security.Claims.ClaimsPrincipal)User).GetId();
        var count = await _db.Notifications.CountAsync(n => n.UserId == uid && !n.IsRead);
        return View(count);
    }
}
