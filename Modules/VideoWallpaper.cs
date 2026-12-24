using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Modules;

internal sealed class VideoWallpaper(Grid host, Action<string> status) : IDisposable
{
    private MediaElement? _player;
    private string _current = "";
    private bool _paused;

    public void Show(string file, bool paused)
    {
        _paused = paused;
        if (_current == file)
        {
            if (_player != null)
            {
                if (paused) _player.Pause();
                else _player.Play();
            }
            return;
        }
        Dispose();
        _current = file;
        if (file.Length == 0) { status(""); return; }
        try
        {
            if (!SceneEffects.IsVideoPath(file) ||
                new DriveInfo(file[..3]).DriveType is not (DriveType.Fixed or DriveType.Removable) ||
                !File.Exists(file))
            {
                status("Видео недоступно. Показан фон проекта.");
                return;
            }
            var player = new MediaElement
            {
                LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close,
                IsMuted = true, Volume = 0, Stretch = Stretch.UniformToFill, Opacity = 0
            };
            _player = player;
            player.MediaOpened += Opened;
            player.MediaFailed += Failed;
            player.MediaEnded += Ended;
            host.Children.Add(player);
            status("Открываем видео…");
            player.Source = new Uri(file, UriKind.Absolute);
            if (!paused) player.Play();
            else player.Pause();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Fallback(); }
    }

    private void Opened(object? sender, RoutedEventArgs e)
    {
        if (sender != _player || _player == null) return;
        if (_player.NaturalVideoWidth == 0) { Fallback(); return; }
        _player.Opacity = 1;
        if (_paused) _player.Pause();
        status("Локальное видео · без звука");
    }

    private void Ended(object? sender, RoutedEventArgs e)
    {
        if (sender != _player || _player == null) return;
        _player.Position = TimeSpan.Zero;
        if (!_paused) _player.Play();
    }

    private void Failed(object? sender, ExceptionRoutedEventArgs e)
    {
        if (sender == _player) Fallback();
    }

    private void Fallback()
    {
        var file = _current;
        Dispose();
        _current = file;
        status("Не удалось воспроизвести видео. Показан фон проекта.");
    }

    public void Dispose()
    {
        _current = "";
        if (_player is not { } player) return;
        _player = null;
        player.MediaOpened -= Opened;
        player.MediaFailed -= Failed;
        player.MediaEnded -= Ended;
        player.Close();
        host.Children.Remove(player);
    }
}
