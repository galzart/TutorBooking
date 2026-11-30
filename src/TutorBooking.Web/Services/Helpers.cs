using System.Security.Claims;
using TutorBooking.Web.Models;

namespace TutorBooking.Web.Services;

public static class ClaimsExtensions
{
    public static int GetId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

/// <summary>Русские названия перечислений для отображения.</summary>
public static class Display
{
    public static string Name(this LessonFormat f) => f switch
    {
        LessonFormat.Online => "Онлайн",
        LessonFormat.Offline => "Офлайн",
        _ => "Онлайн и офлайн"
    };

    public static string Name(this ProfileStatus s) => s switch
    {
        ProfileStatus.Pending => "На модерации",
        ProfileStatus.Approved => "Опубликована",
        _ => "Отклонена"
    };

    public static string Name(this BookingStatus s) => s switch
    {
        BookingStatus.Confirmed => "Подтверждено",
        BookingStatus.Cancelled => "Отменено учеником",
        BookingStatus.Rejected => "Отклонено репетитором",
        _ => "Проведено"
    };
}
