# Сайт поиска и бронирования занятий у репетиторов

Курсовой проект. ASP.NET Core 8 MVC + EF Core (SQLite).

## Роли
- **Ученик** — регистрация, поиск с фильтрами (предмет, цена, опыт, формат, рейтинг, город), просмотр профиля и свободных слотов, бронирование с автоподтверждением, отмена (за 24 часа), отзывы, жалобы.
- **Репетитор** — анкета, управление слотами, входящие записи (отклонить / отметить проведённым), статистика.
- **Администратор** — модерация анкет, справочники (предметы, города), жалобы, общая статистика.

## Паттерны проектирования
- **Фасад** — `Services/BookingFacade.cs`
- **Стратегия** — `Services/CancellationPolicy.cs` (`ICancellationPolicy`, две реализации)

## Безопасность
Пароли — PBKDF2-SHA256 с солью; EF Core (параметризованные запросы, без SQL-инъекций); Razor кодирует вывод (XSS); `AutoValidateAntiforgeryToken` (CSRF); доступ по ролям через `[Authorize(Roles=...)]`; защита от двойного бронирования — `ConcurrencyCheck` на `Slot.IsBooked`.

## Запуск
Нужен [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/TutorBooking.Web
```
БД `tutorbooking.db` создаётся автоматически при первом запуске.

Демо-аккаунты: `admin@tutor.local` / `Admin123!`, `tutor@tutor.local` / `Tutor123!`, `student@tutor.local` / `Student123!`.

## Тесты
```bash
dotnet test
```

## Дизайн

Оформление выполнено по макету лендинга: чёрный и лаймовый акценты, скруглённые карточки, навигация-«таблетки», шрифт Manrope.
Стили лежат в `src/TutorBooking.Web/wwwroot/css/site.css`, главная страница - `Views/Home/Index.cshtml`, макет - `Views/Shared/_Layout.cshtml`.

## Окно «О проекте»

Пункт меню «О проекте» открывает страницу с темой курсового проекта и фамилией исполнителя (`Views/Home/About.cshtml`).
