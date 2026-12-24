using System.IO;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed record ShelfItem(string DirectoryName, string Title, DateTime Created, bool Favorite)
{
    public string Archive => Path.Combine(DirectoryName,"project.nrst");
    public string Preview => Path.Combine(DirectoryName,"preview.png");
}

public sealed class ProjectShelf(string folder)
{
    public IReadOnlyList<ShelfItem> Find(string query, bool favorites)
    {
        var list = new List<ShelfItem>();
        if (!Directory.Exists(folder)) return list;
        foreach (var dir in Directory.EnumerateDirectories(folder))
        {
            if (!Guid.TryParseExact(Path.GetFileName(dir),"N",out _) ||
                (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
            try
            {
                var titlePath = Path.Combine(dir,"title.txt");
                var info = new FileInfo(titlePath);
                if (!info.Exists || info.Length > 1024) continue;
                var item = new ShelfItem(dir,File.ReadAllText(titlePath),info.LastWriteTime,File.Exists(Path.Combine(dir,"star")));
                if (File.Exists(item.Archive) && (!favorites || item.Favorite) &&
                    item.Title.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)) list.Add(item);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { System.Diagnostics.Trace.TraceWarning(ex.Message); }
        }
        return list.OrderByDescending(x => x.Favorite).ThenByDescending(x => x.Created).ToArray();
    }

    public void Add(string title, UserSettings scene, BitmapSource preview)
    {
        title = title.Trim();
        if (title.Length is 0 or > 64) throw new ArgumentException("Введите название длиной до 64 символов.");
        var id = Guid.NewGuid().ToString("N");
        var temp = Path.Combine(folder,".saving-"+id);
        Directory.CreateDirectory(temp);
        try
        {
            WinterProject.Write(Path.Combine(temp,"project.nrst"),scene);
            ScenePrint.Write(preview, Path.Combine(temp,"preview.png"));
            File.WriteAllText(Path.Combine(temp,"title.txt"),title);
            Directory.Move(temp,Path.Combine(folder,id));
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp,true);
        }
    }

    public void Toggle(ShelfItem item)
    {
        var id = Path.GetFileName(item.DirectoryName);
        if (!Guid.TryParseExact(id,"N",out _) || item.DirectoryName != Path.Combine(folder,id) ||
            (File.GetAttributes(item.DirectoryName) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Неизвестный проект.");
        var marker = Path.Combine(item.DirectoryName,"star");
        if (File.Exists(marker)) File.Delete(marker);
        else { using var file = new FileStream(marker,FileMode.CreateNew,FileAccess.Write); }
    }
}
