using System.IO;
using System.Security.Cryptography;

namespace NovogodniyRabochiyStol.Services;

public static class SoundAssets
{
    public static Stream Open(string file)
    {
        if (file is not ("ambient.wav" or "apply.wav" or "bells.wav" or "click.wav" or "newyear.wav" or "restore.wav"))
            throw new ArgumentException("Неизвестный звуковой эффект.", nameof(file));
        return typeof(SoundAssets).Assembly.GetManifestResourceStream("Winter.Sounds." + file)
            ?? throw new FileNotFoundException("В сборке отсутствует звуковой эффект.", file);
    }

    internal static string Materialize(string file)
    {
        using var source = Open(file);
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        var data = buffer.ToArray();
        var digest = Convert.ToHexString(SHA256.HashData(data));
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NovogodniyRabochiyStol", "Sounds");
        Directory.CreateDirectory(dir);
        var target = Path.Combine(dir, digest + ".wav");
        if (File.Exists(target) && new FileInfo(target).Length == data.Length &&
            File.ReadAllBytes(target).AsSpan().SequenceEqual(data)) return target;
        var temp = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(temp, data);
            File.Move(temp, target, true);
            return target;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
