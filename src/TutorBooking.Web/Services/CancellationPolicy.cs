using TutorBooking.Web.Models;

namespace TutorBooking.Web.Services;

/// <summary>
/// Паттерн «Стратегия»: правило отмены бронирования вынесено в отдельный
/// взаимозаменяемый объект. Новое правило = новый класс + одна строка в Program.cs.
/// </summary>
public interface ICancellationPolicy
{
    string Name { get; }
    bool CanCancel(Booking booking, DateTime now, out string? reason);
}

/// <summary>Отмена возможна не позднее чем за 24 часа до начала занятия.</summary>
public class StandardCancellationPolicy : ICancellationPolicy
{
    public string Name => "Стандартная (за 24 часа)";

    public bool CanCancel(Booking booking, DateTime now, out string? reason)
    {
        if (booking.Status != BookingStatus.Confirmed)
        {
            reason = "Отменить можно только подтверждённое бронирование.";
            return false;
        }
        if (booking.Slot.Start - now < TimeSpan.FromHours(24))
        {
            reason = "Отмена возможна не позднее чем за 24 часа до начала занятия.";
            return false;
        }
        reason = null;
        return true;
    }
}

/// <summary>Мягкое правило: отмена не позднее чем за 2 часа.</summary>
public class FlexibleCancellationPolicy : ICancellationPolicy
{
    public string Name => "Гибкая (за 2 часа)";

    public bool CanCancel(Booking booking, DateTime now, out string? reason)
    {
        if (booking.Status != BookingStatus.Confirmed)
        {
            reason = "Отменить можно только подтверждённое бронирование.";
            return false;
        }
        if (booking.Slot.Start - now < TimeSpan.FromHours(2))
        {
            reason = "Отмена возможна не позднее чем за 2 часа до начала занятия.";
            return false;
        }
        reason = null;
        return true;
    }
}
