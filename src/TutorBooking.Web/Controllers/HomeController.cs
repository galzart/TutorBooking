using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;

namespace TutorBooking.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.Subjects = await _db.Subjects.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        return View();
    }

    // Окно с информацией о курсовом проекте (пункт меню «О проекте»)
    public IActionResult About() => View();

    public IActionResult Error() => View();
}
