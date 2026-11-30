using TutorBooking.Web.Data;
using TutorBooking.Web.Models;

namespace TutorBooking.Web.Services;

public interface INotificationService
{
    /// <summary>Добавляет уведомление в контекст; сохраняет вызывающий код.</summary>
    void Notify(int userId, string text);
}

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    public NotificationService(AppDbContext db) => _db = db;

    public void Notify(int userId, string text) =>
        _db.Notifications.Add(new Notification { UserId = userId, Text = text, CreatedAt = DateTime.Now });
}
