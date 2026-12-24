using System.Diagnostics;
using System.IO;

namespace NovogodniyRabochiyStol.Services;

internal static class Polaris
{
    public static async Task LaunchAsync()
    {
        const string file="Polaris-100.html";
        var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovogodniyRabochiyStol","Studio");
        Directory.CreateDirectory(folder);
        var page=Path.Combine(folder,file);
        var temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
        try
        {
            await using var bundled=typeof(Polaris).Assembly.GetManifestResourceStream("Winter.Polaris") ??
                throw new InvalidDataException("В сборке отсутствует студия.");
            await using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true))
                await bundled.CopyToAsync(stream);
            File.Move(temp,page,true);
            Process.Start(new ProcessStartInfo(page){UseShellExecute=true})?.Dispose();
        }
        finally { if(File.Exists(temp))File.Delete(temp); }
    }
}
