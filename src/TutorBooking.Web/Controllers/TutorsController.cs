using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;
using TutorBooking.Web.ViewModels;

namespace TutorBooking.Web.Controllers;

public class TutorsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly TutorPhotos _photos;
    public TutorsController(AppDbContext db, IClock clock, TutorPhotos photos) { _db = db; _clock = clock; _photos = photos; }

    // Поиск репетиторов с фильтрацией
    public async Task<IActionResult> Index([FromQuery] TutorFilterVm filter)
    {
        var q = _db.TutorProfiles.AsNoTracking().Where(t => t.Status == ProfileStatus.Approved);

        if (filter.SubjectId.HasValue)
            q = q.Where(t => t.Subjects.Any(s => s.SubjectId == filter.SubjectId));
        if (filter.CityId.HasValue)
            q = q.Where(t => t.CityId == filter.CityId);
        if (filter.MaxPrice.HasValue)
            q = q.Where(t => t.PricePerHour <= filter.MaxPrice);
        if (filter.MinExperience.HasValue)
            q = q.Where(t => t.ExperienceYears >= filter.MinExperience);
        if (filter.Format.HasValue)
            q = q.Where(t => t.Format == filter.Format || t.Format == LessonFormat.Both);

        var cards = await q.Select(t => new TutorCardVm
        {
            Id = t.Id,
            FullName = t.User.FullName,
            Price = t.PricePerHour,
            Experience = t.ExperienceYears,
            Format = t.Format,
            City = t.City != null ? t.City.Name : null,
            Subjects = t.Subjects.Select(s => s.Subject.Name).ToList(),
            Rating = t.Reviews.Average(r => (double?)r.Rating) ?? 0,
            ReviewCount = t.Reviews.Count
        }).ToListAsync();

        foreach (var card in cards) card.PhotoUrl = _photos.GetUrl(card.Id);

        if (filter.MinRating.HasValue)
            cards = cards.Where(c => c.Rating >= filter.MinRating.Value).ToList();

        return View(new TutorsIndexVm
        {
            Filter = filter,
            Tutors = cards.OrderByDescending(c => c.Rating).ThenBy(c => c.Price).ToList(),
            Subjects = await _db.Subjects.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
            Cities = await _db.Cities.AsNoTracking().OrderBy(c => c.Name).ToListAsync()
        });
    }

    // Профиль репетитора, отзывы, свободные слоты
    public async Task<IActionResult> Details(int id, DateTime? date)
    {
        var t = await _db.TutorProfiles.AsNoTracking()
            .Include(x => x.User).Include(x => x.City)
            .Include(x => x.Subjects).ThenInclude(s => s.Subject)
            .Include(x => x.Reviews).ThenInclude(r => r.Student)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == ProfileStatus.Approved);
        if (t == null) return NotFound();

        var now = _clock.Now;
        var slotsQuery = _db.Slots.AsNoTracking()
            .Where(s => s.TutorProfileId == id && !s.IsBooked && s.Start > now);
        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            slotsQuery = slotsQuery.Where(s => s.Start >= from && s.Start < to);
        }

        var vm = new TutorDetailsVm
        {
            Card = new TutorCardVm
            {
                Id = t.Id,
                FullName = t.User.FullName,
                Price = t.PricePerHour,
                Experience = t.ExperienceYears,
                Format = t.Format,
                City = t.City?.Name,
                Subjects = t.Subjects.Select(s => s.Subject.Name).ToList(),
                Rating = t.Reviews.Count == 0 ? 0 : t.Reviews.Average(r => r.Rating),
                ReviewCount = t.Reviews.Count,
                PhotoUrl = _photos.GetUrl(t.Id)
            },
            Description = t.Description,
            Education = t.Education,
            Reviews = t.Reviews.OrderByDescending(r => r.CreatedAt).Select(r => new ReviewVm
            {
                Author = r.Student.FullName, Rating = r.Rating, Text = r.Text, CreatedAt = r.CreatedAt
            }).ToList(),
            FreeSlots = await slotsQuery.OrderBy(s => s.Start).Take(60).ToListAsync(),
            Date = date,
            IsStudent = User.IsInRole(RoleNames.Student)
        };
        return View(vm);
    }

    // Жалоба на репетитора
    [HttpPost, Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Complain(int id, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000)
        {
            TempData["Error"] = "Опишите жалобу (до 1000 символов).";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (!await _db.TutorProfiles.AnyAsync(t => t.Id == id)) return NotFound();

        _db.Complaints.Add(new Complaint { AuthorId = User.GetId(), TutorProfileId = id, Text = text.Trim() });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Жалоба отправлена администратору.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
