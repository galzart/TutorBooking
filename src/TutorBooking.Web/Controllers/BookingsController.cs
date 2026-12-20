using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;
using TutorBooking.Web.ViewModels;

namespace TutorBooking.Web.Controllers;

[Authorize(Roles = RoleNames.Student)]
public class BookingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly BookingFacade _facade;
    private readonly IClock _clock;

    public BookingsController(AppDbContext db, BookingFacade facade, IClock clock)
    { _db = db; _facade = facade; _clock = clock; }

    // История занятий и статусы бронирований
    public async Task<IActionResult> My()
    {
        var uid = User.GetId();
        var list = await _db.Bookings.AsNoTracking()
            .Include(b => b.Slot).ThenInclude(s => s.TutorProfile).ThenInclude(t => t.User)
            .Include(b => b.Review)
            .Where(b => b.StudentId == uid)
            .OrderByDescending(b => b.Slot.Start)
            .ToListAsync();
        ViewBag.Now = _clock.Now;
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int slotId, int tutorId)
    {
        var result = await _facade.BookAsync(User.GetId(), slotId);
        if (result.Success) { TempData["Success"] = "Занятие забронировано и подтверждено."; return RedirectToAction(nameof(My)); }
        TempData["Error"] = result.Error;
        return RedirectToAction("Details", "Tutors", new { id = tutorId });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _facade.CancelAsync(id, User.GetId());
        if (result.Success) TempData["Success"] = "Бронирование отменено.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(My));
    }

    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var booking = await FindReviewableAsync(id);
        if (booking == null) return NotFound();
        return View(new ReviewFormVm { BookingId = id });
    }

    [HttpPost]
    public async Task<IActionResult> Review(ReviewFormVm vm)
    {
        var booking = await FindReviewableAsync(vm.BookingId);
        if (booking == null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        _db.Reviews.Add(new Review
        {
            BookingId = booking.Id,
            StudentId = booking.StudentId,
            TutorProfileId = booking.Slot.TutorProfileId,
            Rating = vm.Rating,
            Text = vm.Text?.Trim() ?? ""
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Спасибо за отзыв!";
        return RedirectToAction(nameof(My));
    }

    // Отзыв можно оставить только о проведённом занятии и только один раз
    private Task<Booking?> FindReviewableAsync(int id)
    {
        var uid = User.GetId();
        return _db.Bookings.Include(b => b.Slot).Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == id && b.StudentId == uid
                                      && b.Status == BookingStatus.Completed && b.Review == null);
    }
}
