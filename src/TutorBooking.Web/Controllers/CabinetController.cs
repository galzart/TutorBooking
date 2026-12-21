using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;
using TutorBooking.Web.ViewModels;

namespace TutorBooking.Web.Controllers;

[Authorize(Roles = RoleNames.Tutor)]
public class CabinetController : Controller
{
    private readonly AppDbContext _db;
    private readonly BookingFacade _facade;
    private readonly IClock _clock;
    private readonly TutorPhotos _photos;

    public CabinetController(AppDbContext db, BookingFacade facade, IClock clock, TutorPhotos photos)
    { _db = db; _facade = facade; _clock = clock; _photos = photos; }

    private async Task<TutorProfile> GetProfileAsync()
    {
        var uid = User.GetId();
        var profile = await _db.TutorProfiles.Include(t => t.Subjects)
            .FirstOrDefaultAsync(t => t.UserId == uid);
        if (profile == null)
        {
            profile = new TutorProfile { UserId = uid };
            _db.TutorProfiles.Add(profile);
            await _db.SaveChangesAsync();
        }
        return profile;
    }

    // Статистика по проведённым занятиям
    public async Task<IActionResult> Index()
    {
        var p = await GetProfileAsync();
        var now = _clock.Now;
        var bookings = _db.Bookings.Where(b => b.Slot.TutorProfileId == p.Id);
        return View(new CabinetIndexVm
        {
            Status = p.Status,
            Completed = await bookings.CountAsync(b => b.Status == BookingStatus.Completed),
            Upcoming = await bookings.CountAsync(b => b.Status == BookingStatus.Confirmed && b.Slot.Start > now),
            ReviewCount = await _db.Reviews.CountAsync(r => r.TutorProfileId == p.Id),
            Rating = await _db.Reviews.Where(r => r.TutorProfileId == p.Id).AverageAsync(r => (double?)r.Rating) ?? 0
        });
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var p = await GetProfileAsync();
        return View(await ToVmAsync(p));
    }

    [HttpPost]
    public async Task<IActionResult> Profile(TutorProfileVm vm, IFormFile? photo, bool removePhoto)
    {
        var p = await GetProfileAsync();
        string? photoError = null;
        if (ModelState.IsValid && photo is { Length: > 0 })
            photoError = await _photos.SaveAsync(p.Id, photo);
        if (photoError != null) ModelState.AddModelError("", photoError);

        if (!ModelState.IsValid)
        {
            await FillListsAsync(vm);
            vm.Status = p.Status;
            await FillPhotoAsync(vm, p);
            return View(vm);
        }
        if (removePhoto && photo is not { Length: > 0 }) _photos.Delete(p.Id);

        p.Description = vm.Description?.Trim() ?? "";
        p.Education = vm.Education?.Trim() ?? "";
        p.ExperienceYears = vm.ExperienceYears;
        p.PricePerHour = vm.PricePerHour;
        p.Format = vm.Format;
        p.CityId = vm.CityId;
        // Любое изменение анкеты отправляет её на повторную модерацию
        p.Status = ProfileStatus.Pending;

        var validIds = await _db.Subjects.Where(s => vm.SelectedSubjects.Contains(s.Id)).Select(s => s.Id).ToListAsync();
        _db.TutorSubjects.RemoveRange(p.Subjects);
        p.Subjects = validIds.Select(id => new TutorSubject { TutorProfileId = p.Id, SubjectId = id }).ToList();

        await _db.SaveChangesAsync();
        TempData["Success"] = "Анкета сохранена и отправлена на модерацию.";
        return RedirectToAction(nameof(Index));
    }

    // Управление расписанием
    public async Task<IActionResult> Schedule()
    {
        var p = await GetProfileAsync();
        var slots = await _db.Slots.AsNoTracking()
            .Where(s => s.TutorProfileId == p.Id && s.End > _clock.Now)
            .OrderBy(s => s.Start).ToListAsync();
        return View(slots);
    }

    [HttpPost]
    public async Task<IActionResult> AddSlot(DateTime date, TimeSpan startTime, int durationMinutes)
    {
        var p = await GetProfileAsync();
        if (durationMinutes < 30 || durationMinutes > 240)
        {
            TempData["Error"] = "Длительность занятия: от 30 до 240 минут.";
            return RedirectToAction(nameof(Schedule));
        }
        var start = date.Date + startTime;
        var end = start.AddMinutes(durationMinutes);
        if (start <= _clock.Now)
        {
            TempData["Error"] = "Нельзя добавить слот в прошлом.";
            return RedirectToAction(nameof(Schedule));
        }
        var overlaps = await _db.Slots.AnyAsync(s => s.TutorProfileId == p.Id && s.Start < end && s.End > start);
        if (overlaps)
        {
            TempData["Error"] = "Слот пересекается с уже существующим.";
            return RedirectToAction(nameof(Schedule));
        }
        _db.Slots.Add(new Slot { TutorProfileId = p.Id, Start = start, End = end });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Слот добавлен.";
        return RedirectToAction(nameof(Schedule));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSlot(int id)
    {
        var p = await GetProfileAsync();
        var slot = await _db.Slots.FirstOrDefaultAsync(s => s.Id == id && s.TutorProfileId == p.Id);
        if (slot == null) return NotFound();
        if (slot.IsBooked) TempData["Error"] = "Слот забронирован - сначала отклоните бронирование.";
        else
        {
            _db.Slots.Remove(slot);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Слот удалён.";
        }
        return RedirectToAction(nameof(Schedule));
    }

    // Входящие бронирования
    public async Task<IActionResult> Bookings()
    {
        var p = await GetProfileAsync();
        var list = await _db.Bookings.AsNoTracking()
            .Include(b => b.Slot).Include(b => b.Student)
            .Where(b => b.Slot.TutorProfileId == p.Id)
            .OrderByDescending(b => b.Slot.Start).ToListAsync();
        ViewBag.Now = _clock.Now;
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id)
    {
        var r = await _facade.RejectAsync(id, User.GetId());
        if (r.Success) TempData["Success"] = "Бронирование отклонено."; else TempData["Error"] = r.Error;
        return RedirectToAction(nameof(Bookings));
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id)
    {
        var r = await _facade.CompleteAsync(id, User.GetId());
        if (r.Success) TempData["Success"] = "Занятие отмечено проведённым."; else TempData["Error"] = r.Error;
        return RedirectToAction(nameof(Bookings));
    }

    private async Task<TutorProfileVm> ToVmAsync(TutorProfile p)
    {
        var vm = new TutorProfileVm
        {
            Description = p.Description, Education = p.Education,
            ExperienceYears = p.ExperienceYears, PricePerHour = p.PricePerHour > 0 ? p.PricePerHour : 1000,
            Format = p.Format, CityId = p.CityId, Status = p.Status,
            SelectedSubjects = p.Subjects.Select(s => s.SubjectId).ToList()
        };
        await FillListsAsync(vm);
        await FillPhotoAsync(vm, p);
        return vm;
    }

    private async Task FillPhotoAsync(TutorProfileVm vm, TutorProfile p)
    {
        vm.FullName = await _db.Users.Where(u => u.Id == p.UserId).Select(u => u.FullName).FirstAsync();
        vm.PhotoUrl = _photos.GetUrl(p.Id);
    }

    private async Task FillListsAsync(TutorProfileVm vm)
    {
        vm.Subjects = await _db.Subjects.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        vm.Cities = await _db.Cities.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    }
}
