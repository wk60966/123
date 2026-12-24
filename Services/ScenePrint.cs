using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views;

namespace NovogodniyRabochiyStol.Services;

public static class ScenePrint
{
    public static BitmapSource Render(UserSettings source, string weather, int width, bool bare = false)
    {
        if (width is < 160 or > 3840 || width % 16 != 0) throw new ArgumentOutOfRangeException(nameof(width));
        var s = source.Copy();
        s.DrawBackdrop = true;
        s.StaticComposition = false;
        s.Effects = bare ? new SceneEffects() : s.Effects with { Video = false, Playlist = false, Fade = false };
        if (bare)
        {
            s.Snow = false;
            WidgetCatalog.Store(s, WidgetCatalog.Build(s).Select(w => w with { Visible = false }));
        }
        using var vm = new SceneViewModel(poster: true);
        vm.Apply(s, weather);
        if (vm.BackgroundImage == null) throw new InvalidDataException("Фоновое изображение недоступно.");
        var h = width * 9 / 16;
        var view = new SceneView { DataContext = vm, Width = width, Height = h };
        try
        {
            view.Measure(new Size(width,h));
            view.Arrange(new Rect(0,0,width,h));
            view.UpdateLayout();
            view.Particles.Pose();
            var target = new RenderTargetBitmap(width,h,96,96,PixelFormats.Pbgra32);
            target.Render(view);
            target.Freeze();
            return target;
        }
        finally { view.DataContext = null; }
    }

    public static void Write(BitmapSource image, string path, bool replace = true)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var stream = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                encoder.Save(stream);
            File.Move(temp,path,replace);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
