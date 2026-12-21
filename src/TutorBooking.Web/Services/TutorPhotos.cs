namespace TutorBooking.Web.Services;

/// <summary>
/// Фото репетиторов. Файлы лежат в wwwroot/uploads/tutors/{id профиля}.jpg|png|webp,
/// поэтому схема БД не меняется и существующую базу пересоздавать не нужно.
/// </summary>
public class TutorPhotos
{
    private const long MaxBytes = 3 * 1024 * 1024;
    private static readonly string[] Extensions = { ".jpg", ".png", ".webp" };
    private readonly string _dir;

    public TutorPhotos(IWebHostEnvironment env)
    {
        _dir = Path.Combine(env.WebRootPath, "uploads", "tutors");
        Directory.CreateDirectory(_dir);
    }

    /// <summary>Адрес фото или null, если фото не загружено.</summary>
    public string? GetUrl(int profileId)
    {
        foreach (var ext in Extensions)
        {
            var path = Path.Combine(_dir, profileId + ext);
            if (File.Exists(path))
                return $"/uploads/tutors/{profileId}{ext}?v={File.GetLastWriteTimeUtc(path).Ticks}";
        }
        return null;
    }

    /// <summary>Сохраняет фото. Возвращает текст ошибки или null, если всё хорошо.</summary>
    public async Task<string?> SaveAsync(int profileId, IFormFile file)
    {
        if (file.Length == 0) return null;
        if (file.Length > MaxBytes) return "Фото слишком большое: максимум 3 МБ.";

        // Тип определяем по содержимому, а не по имени файла
        var head = new byte[12];
        await using (var s = file.OpenReadStream())
            if (await s.ReadAsync(head, 0, head.Length) < head.Length) return "Файл не похож на изображение.";

        string? ext = null;
        if (head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) ext = ".jpg";
        else if (head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47) ext = ".png";
        else if (head[0] == 'R' && head[1] == 'I' && head[2] == 'F' && head[3] == 'F'
                 && head[8] == 'W' && head[9] == 'E' && head[10] == 'B' && head[11] == 'P') ext = ".webp";
        if (ext == null) return "Подходят только фото в форматах JPG, PNG и WebP.";

        Delete(profileId);
        await using var fs = File.Create(Path.Combine(_dir, profileId + ext));
        await file.CopyToAsync(fs);
        return null;
    }

    public void Delete(int profileId)
    {
        foreach (var ext in Extensions)
        {
            var path = Path.Combine(_dir, profileId + ext);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
