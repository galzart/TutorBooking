using System.Collections.Concurrent;
using Microsoft.AspNetCore.Html;

namespace TutorBooking.Web.Services;

/// <summary>
/// Иллюстрации предметов и главной страницы. SVG вставляются в разметку, а не через &lt;img&gt;,
/// чтобы цвета подстраивались под карточку (переменные --a, --b, --c, --bg) и работал шрифт сайта.
/// </summary>
public static class SvgArt
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();

    // Ключ файла wwwroot/img/subjects/{ключ}.svg по названию предмета.
    private static readonly Dictionary<string, string> Keys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Английский язык"] = "english",
        ["Биология"] = "biology",
        ["Информатика"] = "informatics",
        ["Математика"] = "math",
        ["Обществознание"] = "social",
        ["Русский язык"] = "russian",
        ["Физика"] = "physics",
        ["Химия"] = "chemistry",
    };

    public static IHtmlContent Subject(IWebHostEnvironment env, string subjectName) =>
        Keys.TryGetValue(subjectName.Trim(), out var key) ? Load(env, $"subjects/{key}.svg") : HtmlString.Empty;

    public static IHtmlContent Hero(IWebHostEnvironment env) => Load(env, "hero.svg");

    private static IHtmlContent Load(IWebHostEnvironment env, string relative)
    {
        var svg = Cache.GetOrAdd(relative, r =>
        {
            var path = Path.Combine(env.WebRootPath, "img", r);
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        });
        return new HtmlString(svg);
    }
}
