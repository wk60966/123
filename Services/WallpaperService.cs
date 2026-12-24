using System.IO;
using System.Diagnostics;
using System.Text.Json;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed partial class WallpaperService : IWallpaperService
{
    public string? Import(string sourcePath, out string error)
    {
        error = string.Empty;

        try
        {
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                error = "Файл не найден.";
                return null;
            }

            var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                error = "Поддерживаются изображения PNG, JPG и BMP.";
                return null;
            }

            if (new FileInfo(sourcePath).Length > MaxFileSizeBytes)
            {
                error = "Файл слишком большой (максимум 30 МБ).";
                return null;
            }

            Directory.CreateDirectory(_directory);
            var target = Path.Combine(_directory, Guid.NewGuid().ToString("N") + extension);
            File.Copy(sourcePath, target, false);

            if (MediaLoader.TryLoadImageFromFile(target, 64) == null)
            {
                File.Delete(target);
                error = "Изображение повреждено или превышает 64 Мп либо 16 384 пикселя по стороне.";
                return null;
            }

            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            Trace.TraceError("Не удалось добавить обои: " + ex);
            error = "Не удалось добавить обои: " + ex.Message;
            return null;
        }
    }

}
