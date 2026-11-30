using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;

namespace TutorBooking.Tests;

public class FakeClock : IClock
{
    public DateTime Now { get; set; } = new(2026, 11, 11, 12, 0, 0);
}

/// <summary>БД SQLite в памяти: живёт, пока открыто соединение.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    public AppDbContext Db { get; }
    public FakeClock Clock { get; } = new();
    public int StudentId { get; private set; }
    public int TutorUserId { get; private set; }
    public int ProfileId { get; private set; }

    public TestDb()
    {
        _conn.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options);
        Db.Database.EnsureCreated();
        DbSeeder.Seed(Db);

        var student = new User { Email = "s@t.ru", FullName = "Ученик", PasswordHash = "x", RoleId = Db.Roles.First(r => r.Name == RoleNames.Student).Id };
        var tutor = new User { Email = "t@t.ru", FullName = "Репетитор", PasswordHash = "x", RoleId = Db.Roles.First(r => r.Name == RoleNames.Tutor).Id };
        Db.Users.AddRange(student, tutor);
        Db.SaveChanges();
        var profile = new TutorProfile { UserId = tutor.Id, Status = ProfileStatus.Approved, PricePerHour = 1000 };
        Db.TutorProfiles.Add(profile);
        Db.SaveChanges();
        StudentId = student.Id; TutorUserId = tutor.Id; ProfileId = profile.Id;
    }

    public Slot AddSlot(TimeSpan fromNow, int minutes = 60)
    {
        var s = new Slot { TutorProfileId = ProfileId, Start = Clock.Now + fromNow, End = Clock.Now + fromNow + TimeSpan.FromMinutes(minutes) };
        Db.Slots.Add(s);
        Db.SaveChanges();
        return s;
    }

    public BookingFacade Facade(ICancellationPolicy? policy = null) =>
        new(Db, policy ?? new StandardCancellationPolicy(), new NotificationService(Db), Clock);

    public void Dispose() { Db.Dispose(); _conn.Dispose(); }
}
