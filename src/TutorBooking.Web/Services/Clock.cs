namespace TutorBooking.Web.Services;

/// <summary>Абстракция времени - позволяет подменять "сейчас" в модульных тестах.</summary>
public interface IClock { DateTime Now { get; } }

public class SystemClock : IClock { public DateTime Now => DateTime.Now; }
