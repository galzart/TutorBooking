using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Data;
using TutorBooking.Web.Models;

namespace TutorBooking.Web.Services;

public record OperationResult(bool Success, string? Error = null, int? Id = null)
{
    public static OperationResult Ok(int? id = null) => new(true, null, id);
    public static OperationResult Fail(string error) => new(false, error);
}

/// <summary>
/// Паттерн «Фасад»: единый простой интерфейс к сложной подсистеме
/// (слоты + бронирования + правила отмены + уведомления).
/// Контроллеры не знают, как всё это устроено внутри.
/// </summary>
public class BookingFacade
{
    private readonly AppDbContext _db;
    private readonly ICancellationPolicy _policy;
    private readonly INotificationService _notifier;
    private readonly IClock _clock;

    public BookingFacade(AppDbContext db, ICancellationPolicy policy, INotificationService notifier, IClock clock)
    {
        _db = db; _policy = policy; _notifier = notifier; _clock = clock;
    }

    /// <summary>Бронирование слота с автоматическим подтверждением.</summary>
    public async Task<OperationResult> BookAsync(int studentId, int slotId)
    {
        var slot = await _db.Slots.Include(s => s.TutorProfile).FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null) return OperationResult.Fail("Слот не найден.");
        if (slot.IsBooked) return OperationResult.Fail("Это время уже занято.");
        if (slot.Start <= _clock.Now) return OperationResult.Fail("Нельзя записаться на прошедшее время.");
        if (slot.TutorProfile.Status != ProfileStatus.Approved)
            return OperationResult.Fail("Анкета репетитора не опубликована.");
        if (slot.TutorProfile.UserId == studentId)
            return OperationResult.Fail("Нельзя записаться к самому себе.");

        slot.IsBooked = true;
        var booking = new Booking { SlotId = slot.Id, StudentId = studentId, CreatedAt = _clock.Now };
        _db.Bookings.Add(booking);

        _notifier.Notify(studentId, $"Занятие {slot.Start:dd.MM.yyyy HH:mm} подтверждено.");
        _notifier.Notify(slot.TutorProfile.UserId, $"Новая запись на {slot.Start:dd.MM.yyyy HH:mm}.");

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail("Это время только что занял другой ученик.");
        }
        return OperationResult.Ok(booking.Id);
    }

    /// <summary>Отмена записи учеником с учётом правил отмены (стратегия).</summary>
    public async Task<OperationResult> CancelAsync(int bookingId, int studentId)
    {
        var booking = await LoadAsync(bookingId);
        if (booking == null || booking.StudentId != studentId) return OperationResult.Fail("Бронирование не найдено.");

        if (!_policy.CanCancel(booking, _clock.Now, out var reason))
            return OperationResult.Fail(reason ?? "Отмена невозможна.");

        booking.Status = BookingStatus.Cancelled;
        booking.Slot.IsBooked = false;
        _notifier.Notify(booking.Slot.TutorProfile.UserId,
            $"Ученик отменил занятие {booking.Slot.Start:dd.MM.yyyy HH:mm}.");
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    /// <summary>Отклонение бронирования репетитором.</summary>
    public async Task<OperationResult> RejectAsync(int bookingId, int tutorUserId)
    {
        var booking = await LoadAsync(bookingId);
        if (booking == null || booking.Slot.TutorProfile.UserId != tutorUserId)
            return OperationResult.Fail("Бронирование не найдено.");
        if (booking.Status != BookingStatus.Confirmed)
            return OperationResult.Fail("Отклонить можно только подтверждённое бронирование.");

        booking.Status = BookingStatus.Rejected;
        booking.Slot.IsBooked = false;
        _notifier.Notify(booking.StudentId,
            $"Репетитор отклонил занятие {booking.Slot.Start:dd.MM.yyyy HH:mm}.");
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    /// <summary>Отметка занятия проведённым (после его окончания).</summary>
    public async Task<OperationResult> CompleteAsync(int bookingId, int tutorUserId)
    {
        var booking = await LoadAsync(bookingId);
        if (booking == null || booking.Slot.TutorProfile.UserId != tutorUserId)
            return OperationResult.Fail("Бронирование не найдено.");
        if (booking.Status != BookingStatus.Confirmed)
            return OperationResult.Fail("Занятие уже закрыто.");
        if (booking.Slot.End > _clock.Now)
            return OperationResult.Fail("Занятие ещё не закончилось.");

        booking.Status = BookingStatus.Completed;
        _notifier.Notify(booking.StudentId,
            $"Занятие {booking.Slot.Start:dd.MM.yyyy HH:mm} проведено. Вы можете оставить отзыв.");
        await _db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private Task<Booking?> LoadAsync(int id) =>
        _db.Bookings
            .Include(b => b.Slot).ThenInclude(s => s.TutorProfile)
            .FirstOrDefaultAsync(b => b.Id == id);
}
