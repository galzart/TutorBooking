using System.ComponentModel.DataAnnotations;
using TutorBooking.Web.Models;

namespace TutorBooking.Web.ViewModels;

public class RegisterVm
{
    [Required(ErrorMessage = "Введите ФИО"), StringLength(100)]
    [Display(Name = "ФИО")] public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Введите email"), EmailAddress(ErrorMessage = "Некорректный email")]
    [Display(Name = "Email")] public string Email { get; set; } = "";

    [Required(ErrorMessage = "Введите пароль"), StringLength(100, MinimumLength = 6, ErrorMessage = "Минимум 6 символов")]
    [DataType(DataType.Password), Display(Name = "Пароль")] public string Password { get; set; } = "";

    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password), Display(Name = "Повторите пароль")] public string ConfirmPassword { get; set; } = "";

    [Required, Display(Name = "Я регистрируюсь как")] public string Role { get; set; } = RoleNames.Student;
}

public class LoginVm
{
    [Required(ErrorMessage = "Введите email"), EmailAddress]
    [Display(Name = "Email")] public string Email { get; set; } = "";

    [Required(ErrorMessage = "Введите пароль")]
    [DataType(DataType.Password), Display(Name = "Пароль")] public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class TutorFilterVm
{
    public int? SubjectId { get; set; }
    public int? CityId { get; set; }
    public int? MaxPrice { get; set; }
    public int? MinExperience { get; set; }
    public LessonFormat? Format { get; set; }
    public double? MinRating { get; set; }
}

public class TutorCardVm
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public int Price { get; set; }
    public int Experience { get; set; }
    public LessonFormat Format { get; set; }
    public string? City { get; set; }
    public List<string> Subjects { get; set; } = new();
    public double Rating { get; set; }
    public int ReviewCount { get; set; }
    public string? PhotoUrl { get; set; }
}

/// <summary>Аватар: фото или кружок с инициалами. Size: sm, md, lg.</summary>
public record AvatarVm(string Name, string? Url, string Size = "md");

public class TutorsIndexVm
{
    public TutorFilterVm Filter { get; set; } = new();
    public List<TutorCardVm> Tutors { get; set; } = new();
    public List<Subject> Subjects { get; set; } = new();
    public List<City> Cities { get; set; } = new();
}

public class ReviewVm
{
    public string Author { get; set; } = "";
    public int Rating { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class TutorDetailsVm
{
    public TutorCardVm Card { get; set; } = new();
    public string Description { get; set; } = "";
    public string Education { get; set; } = "";
    public List<ReviewVm> Reviews { get; set; } = new();
    public List<Slot> FreeSlots { get; set; } = new();
    public DateTime? Date { get; set; }
    public bool IsStudent { get; set; }
}

public class TutorProfileVm
{
    [StringLength(2000), Display(Name = "О себе")] public string Description { get; set; } = "";
    [StringLength(500), Display(Name = "Образование")] public string Education { get; set; } = "";
    [Range(0, 60, ErrorMessage = "От 0 до 60"), Display(Name = "Опыт, лет")] public int ExperienceYears { get; set; }
    [Range(100, 100000, ErrorMessage = "От 100 до 100000"), Display(Name = "Стоимость часа, руб.")] public int PricePerHour { get; set; } = 1000;
    [Display(Name = "Формат занятий")] public LessonFormat Format { get; set; }
    [Display(Name = "Город")] public int? CityId { get; set; }
    public List<int> SelectedSubjects { get; set; } = new();

    public List<Subject> Subjects { get; set; } = new();
    public List<City> Cities { get; set; } = new();
    public ProfileStatus Status { get; set; }
    public string FullName { get; set; } = "";
    public string? PhotoUrl { get; set; }
}

public class ReviewFormVm
{
    public int BookingId { get; set; }
    [Range(1, 5, ErrorMessage = "Оценка от 1 до 5"), Display(Name = "Оценка")] public int Rating { get; set; } = 5;
    [StringLength(1000), Display(Name = "Отзыв")] public string Text { get; set; } = "";
}

public class CabinetIndexVm
{
    public ProfileStatus Status { get; set; }
    public int Completed { get; set; }
    public int Upcoming { get; set; }
    public double Rating { get; set; }
    public int ReviewCount { get; set; }
}

public class AdminIndexVm
{
    public int Users { get; set; }
    public int Tutors { get; set; }
    public int Bookings { get; set; }
    public int PendingProfiles { get; set; }
    public int OpenComplaints { get; set; }
}

public class DictionariesVm
{
    public List<Subject> Subjects { get; set; } = new();
    public List<City> Cities { get; set; } = new();
}
