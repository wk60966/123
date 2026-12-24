using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views;

namespace NovogodniyRabochiyStol.Services;

internal static class ClockVerification
{
    private static UserSettings Example(string template)
    {
        var settings = new UserSettings
        {
            Template = template, Snow = false, Weather = false, PauseOnFullscreen = false,
            ShowSeconds = true, TimeFormat = DisplayOptions.Time24, ReduceMotion = true
        };
        var widgets = WidgetCatalog.Build(settings);
        foreach (var spec in widgets) spec.Visible = spec.Kind == WidgetKind.Clock;
        WidgetCatalog.Store(settings, widgets);
        return settings;
    }

    private static int[] Frame(SceneView view, SceneViewModel scene, WidgetViewModel clock, DateTimeOffset instant)
    {
        scene.RefreshClock(instant);
        int width = (int)view.Width, height = (int)view.Height;
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(view);
        double scale = width / 1280d;
        var crop = new Int32Rect((int)((clock.X + 22) * scale), (int)((clock.Y + 8) * scale),
            (int)((clock.Width - 44) * scale), (int)((clock.Height - 16) * scale));
        var pixels = new int[crop.Width * crop.Height];
        target.CopyPixels(crop, pixels, crop.Width * 4, 0);
        return pixels;
    }

    private static int WhiteInk(int[] frame, int[] hidden)
    {
        var count = 0;
        for (int i = 0; i < frame.Length; i++)
        {
            var c = frame[i];
            if (c != hidden[i] && (c & 255) >= 210 && ((c >> 8) & 255) >= 210 && ((c >> 16) & 255) >= 210)
                count++;
        }
        return count;
    }

    private static void CheckFace(ClockFace face, bool seconds, bool editor = false, bool gallery = false,
        string format = DisplayOptions.Time24)
    {
        var start = new DateTimeOffset(new DateTime(2026, 12, 21, 9, 55, seconds ? 58 : 59, DateTimeKind.Local));
        var settings = Example(editor ? "polar" : gallery ? "winter" : "classic");
        settings.ShowSeconds = seconds;
        settings.TimeFormat = format;
        settings.DrawBackdrop = editor || gallery;
        var spec = settings.Widgets.Single(w => w.Kind == WidgetKind.Clock);
        spec.Face = face;
        spec.Size = 120;
        spec.Color = "#FFFFFF";
        spec.AutoInk = false;
        spec.Background = Backdrop.None;
        using var sample = new SceneViewModel(isEditable: editor, thumbnail: gallery, poster: true);
        sample.Apply(settings, "");
        var widget = sample.Widgets.Single(w => w.IsClock);
        if (!widget.Rendered || sample.Widgets.Any(w => !w.IsClock && w.Rendered))
            throw new InvalidOperationException("Не удалось изолировать часы в пробной сцене.");
        var view = new SceneView { DataContext = sample, Width = gallery ? 320 : 640, Height = gallery ? 180 : 360 };
        try
        {
            var a = Frame(view, sample, widget, start);
            var next = start.AddSeconds(face == ClockFace.Digital ? 1 : 19);
            var b = Frame(view, sample, widget, next);
            widget.Visible = false;
            var hidden = Frame(view, sample, widget, next);
            var name = $"{widget.ClockFaces[(int)face]} · {settings.Template} · {format} · секунды {(seconds ? "вкл" : "выкл")}";
            if (WhiteInk(a, hidden) < 20 || WhiteInk(b, hidden) < 20)
                throw new InvalidOperationException($"Не видны цифры или стрелки внутри рамки. {name}");
            if (a.AsSpan().SequenceEqual(b))
                throw new InvalidOperationException($"Изображение часов не изменилось. {name}");
            widget.Visible = true;
            var restored = Frame(view, sample, widget, next);
            if (WhiteInk(restored, hidden) < 20)
                throw new InvalidOperationException($"Часы не появились после повторного включения. {name}");
        }
        finally { view.DataContext = null; }
    }

    private static async Task TestRenderAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        CheckFace(ClockFace.Digital, false, editor: true);
        CheckFace(ClockFace.Digital, false, gallery: true);
        CheckFace(ClockFace.Digital, true, format: DisplayOptions.Time12);
        foreach (var face in Enum.GetValues<ClockFace>())
        {
            token.ThrowIfCancellationRequested();
            CheckFace(face, true);
            await Dispatcher.Yield(DispatcherPriority.Background);
        }
    }

    private static async Task<string> ObserveAsync(SceneViewModel scene, CancellationToken token)
    {
        var first = scene.ReadClock();
        await Task.Delay(1450, token);
        await Dispatcher.Yield(DispatcherPriority.Background);
        token.ThrowIfCancellationRequested();
        var last = scene.ReadClock();
        if (last.ProblemSince(first) is { } problem) throw new InvalidOperationException(problem);
        if (!first.Matches || !last.Seconds || first.Text == last.Text)
            throw new InvalidOperationException("Не обновился текст с секундами.");
        return first.Text + " → " + last.Text;
    }

    internal static async Task<string> VerifyAsync(CancellationToken token = default)
    {
        await TestRenderAsync(token);
        using var scene = new SceneViewModel(isEditable: true);
        scene.Apply(Example("classic"), "");
        var first = await ObserveAsync(scene, token);
        scene.SetPreviewActive(false);
        if (scene.ReadClock().Running) throw new InvalidOperationException("Таймер скрытого редактора не остановился.");
        scene.Apply(Example("winter"), "");
        scene.SetPreviewActive(true);
        var second = await ObserveAsync(scene, token);
        return "Пробная сцена · " + first + "\nПосле смены шаблона и возврата · " + second +
            "\nПроверены пять циферблатов, смена минуты в редакторе и каталоге, скрытие и повторный показ.";
    }
}
