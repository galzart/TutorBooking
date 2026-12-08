using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;
using TutorBooking.Web.Services;

namespace TutorBooking.Tests;

public class FakeClock : IClock
{
    public DateTime Now { get; set; } = new DateTime(2026, 11, 11, 12, 0, 0);
}

/// <summary>Общая основа: чистая SQLite in-memory база и базовые данные для каждого теста.</summary>
public abstract class TestBase : IDisposable
{
    private readonly SqliteConnection _connection;
    protected readonly AppDbContext Db;
    protected readonly FakeClock Clock = new();
    protected readonly User Student;
    protected readonly User TutorUser;
    protected readonly TutorProfile Tutor;

    protected TestBase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();

        var studentRole = new Role { Name = RoleNames.Student };
        var tutorRole = new Role { Name = RoleNames.Tutor };
        Db.Roles.AddRange(studentRole, tutorRole);
        Db.SaveChanges();

        Student = new User { Email = "s@t.t", FullName = "Ученик", PasswordHash = "x", RoleId = studentRole.Id };
        TutorUser = new User { Email = "t@t.t", FullName = "Репетитор", PasswordHash = "x", RoleId = tutorRole.Id };
        Db.Users.AddRange(Student, TutorUser);
        Db.SaveChanges();

        Tutor = new TutorProfile { UserId = TutorUser.Id, Status = ProfileStatus.Approved, PricePerHour = 1000 };
        Db.TutorProfiles.Add(Tutor);
        Db.SaveChanges();
    }

    protected Slot AddSlot(TimeSpan fromNow, int minutes = 60)
    {
        var start = Clock.Now + fromNow;
        var slot = new Slot { TutorProfileId = Tutor.Id, Start = start, End = start.AddMinutes(minutes) };
        Db.Slots.Add(slot);
        Db.SaveChanges();
        return slot;
    }

    protected BookingFacade CreateFacade(ICancellationPolicy? policy = null) =>
        new(Db, policy ?? new StandardCancellationPolicy(), new NotificationService(Db), Clock);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
