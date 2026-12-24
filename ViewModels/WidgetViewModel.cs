using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class WidgetViewModel : ObservableObject
{
    private readonly SceneViewModel _owner;
    private WidgetSpec _spec;
    private string _dynamic = "";
    private string _colorEntry;
    public WidgetViewModel(WidgetSpec spec, SceneViewModel owner)
    {
        _spec = spec with { };
        _spec.Clamp();
        _owner = owner;
        PickInkCommand = new RelayCommand(parameter =>
        {
            if (parameter is string hex && WidgetSpec.IsColor(hex)) { AutoInk = false; ColorEntry = hex; }
        });
        _colorEntry = _spec.Color;
    }

    internal void UpdateFrom(WidgetSpec value)
    {
        if (_spec == value) return;
        _spec = value with { };
        _colorEntry = value.Color;
        OnPropertyChanged(string.Empty);
    }

    public WidgetSpec Snapshot() => _spec with { };
    public string Id => _spec.Id;
    public WidgetKind Kind => _spec.Kind;
    public string Alias
    {
        get => _spec.Alias;
        set { if (Alias != value) { _spec.Alias = value; Notify(); } }
    }
    public string Group
    {
        get => _spec.Group;
        set { if (Group != value) { _spec.Group = value; Notify(); } }
    }
    public string Name => (string.IsNullOrWhiteSpace(Group) ? "" : Group + "  /  ") +
        (string.IsNullOrWhiteSpace(Alias) ? DefaultTitle : Alias);
    private string DefaultTitle => Kind switch
    {
        WidgetKind.Clock => "Часы",
        WidgetKind.Date => "Дата",
        WidgetKind.Countdown => "До Нового года",
        WidgetKind.Greeting => "Поздравление",
        WidgetKind.Weather => "Погода",
        WidgetKind.Salad => "Селёдка под шубой",
        WidgetKind.Decoration => $"Декор  {int.Parse(Id[6..]) + 1}   ·   {OrnamentName}",
        _ => "Текст  ·  " + Text
    };

    public int Order => Kind switch
    {
        WidgetKind.Clock => 0, WidgetKind.Date => 1, WidgetKind.Countdown => 2,
        WidgetKind.Greeting => 3, WidgetKind.Weather => 4, WidgetKind.Salad => 5, WidgetKind.Label => 6,
        _ => 7 + int.Parse(Id[6..])
    };
    public bool CanEditText => Kind is WidgetKind.Greeting or WidgetKind.Label;
    public bool IsImage => Kind == WidgetKind.Salad;
    public bool IsOrnament => Kind == WidgetKind.Decoration;
    public bool IsText => !IsImage && !IsOrnament;
    public bool HasColor => !IsImage;
    public string OrnamentName => Text switch { "ice" => "Снежинка", "star" => "Звезда", _ => "Блик" };
    public string Shape => Text switch
    {
        "ice" => "M50,0 L54,7 54,24 68,16 72,22 56,32 56,42 65,37 82,39 83,46 68,45 60,50 68,55 83,54 82,61 65,63 56,58 56,68 72,78 68,84 54,76 54,93 50,100 46,93 46,76 32,84 28,78 44,68 44,58 35,63 18,61 17,54 32,55 40,50 32,45 17,46 18,39 35,37 44,42 44,32 28,22 32,16 46,24 46,7 Z",
        "star" => "M50,0 L58,35 85,15 65,42 100,50 65,58 85,85 58,65 50,100 42,65 15,85 35,58 0,50 35,42 15,15 42,35 Z",
        _ => "M50,0 Q54,46 100,50 Q54,54 50,100 Q46,54 0,50 Q46,46 50,0Z"
    };
    public bool IsLabel => Kind == WidgetKind.Label;
    public bool FadeEnabled => _owner.Plan is { CanMove: true, Options.Fade: true } && !_owner.IsSnowPaused;
    public bool CanDrag => _owner.IsEditable && !Locked;
    private bool _marked;
    public bool Marked
    {
        get => _marked;
        internal set { if (SetProperty(ref _marked, value)) OnPropertyChanged(nameof(Resizable)); }
    }
    public bool Resizable => Marked && CanDrag;
    public bool Locked
    {
        get => _spec.Locked;
        set { if (Locked != value) { _spec.Locked = value; Notify(); } }
    }
    public int Stack
    {
        get => _spec.Stack;
        internal set { if (value != Stack) { _spec.Stack = value; Notify(); } }
    }
    public bool IsClock => Kind == WidgetKind.Clock;
    public RotateTransform Spin { get; } = new();
    public void Swing(double x, double y, double dt)
    {
        double dx = x-X-Width/2;
        double dy = y-Y-Height/2;
        var target = 32 * Math.Clamp(dx/55,-1,1) * SnowDrift.Force(Math.Sqrt(dx*dx+dy*dy),180);
        Spin.Angle += (target-Spin.Angle)*(1-Math.Exp(-11*dt));
    }
    public TranslateTransform Motion { get; } = new();
    public void SetDepth(double dx, double dy)
    {
        var factor = IsImage ? .78 : IsOrnament ? 1 : IsClock ? .21 : .12;
        var x = Math.Clamp(dx * factor,-X,Math.Max(-X,1280-X-Width));
        var y = Math.Clamp(dy * factor,-Y,Math.Max(-Y,720-Y-Height));
        if (Motion.X != x) Motion.X = x;
        if (Motion.Y != y) Motion.Y = y;
    }
    public bool AnimateClock => _owner.Plan is { CanMove: true } && !_owner.IsSnowPaused;
    public bool SpecialClock => IsClock && _spec.Face != ClockFace.Digital;
    public bool PlainText => IsText && !IsClock;
    public DropShadowEffect? ClockEffect => SpecialClock ? Halo : null;
    public string[] ClockFaces { get; } = ["Цифровые", "Стрелочные", "Минимализм", "Перекидные", "Неон"];
    public int FaceIndex
    {
        get => (int)_spec.Face;
        set { if (!Locked && value is >= 0 and <= 4 && value != FaceIndex) { _spec.Face = (ClockFace)value; Notify(); } }
    }
    public DateTime Instant { get; private set; }
    public bool WithSeconds { get; private set; }
    private string? _displayFormat;
    private DateTime _calendarDay;

    internal void UpdateClock(DateTime now, bool seconds, string format)
    {
        var period = seconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        var refresh = _dynamic.Length == 0 || _displayFormat != format || seconds != WithSeconds ||
            Instant.Ticks / period != now.Ticks / period;
        Instant = now;
        WithSeconds = seconds;
        _displayFormat = format;
        if (refresh) UpdateText(DisplayOptions.FormatTime(now, format, seconds));
        if (FaceIndex == (int)ClockFace.Dial) OnPropertyChanged(nameof(Instant));
    }

    internal void UpdateCalendar(DateTime now, string format)
    {
        if (_dynamic.Length > 0 && _calendarDay == now.Date && _displayFormat == format) return;
        _calendarDay = now.Date;
        _displayFormat = format;
        UpdateText(DisplayOptions.FormatDate(now, format));
    }
    public bool Removed => _spec.Removed;
    public string RemoveTitle => Removed ? "Вернуть" : "Удалить";
    public string Font
    {
        get => _spec.Typeface;
        set { if (!string.IsNullOrEmpty(value) && Font != value) { _spec.Typeface = value; Notify(); } }
    }
    private static readonly Lazy<string[]> Families = new(() => Fonts.SystemFontFamilies
        .Select(f => f.Source).Distinct().OrderBy(f => f).ToArray());
    public string[] InstalledFonts => Families.Value;
    public ImageSource? Picture => IsImage ? _owner.SaladImage : null;
    public double InkOpacity => _spec.InkOpacity;
    public string DisplayText => Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Weather or WidgetKind.Countdown ? _dynamic : Text;
    public string Text
    {
        get => _spec.Text;
        set
        {
            if (!CanEditText || value == Text) return;
            _spec.Text = value ?? "";
            Notify();
        }
    }

    public bool Visible
    {
        get => _spec.Visible;
        set
        {
            if (value == Visible) return;
            if (value) _spec.Removed = false;
            _spec.Visible = value;
            Notify();
        }
    }

    public bool CanToggle => !(_owner.PhotoOnly && (IsImage || IsOrnament));
    public bool Rendered => Visible && CanToggle && (IsImage || !string.IsNullOrWhiteSpace(DisplayText));
    public int MinSize => _spec.MinSize;
    public int MaxSize => _spec.MaxSize;
    public int Size
    {
        get => _spec.Size;
        set { if (!Locked && Size != value) { _spec.Size = value; Notify(); } }
    }
    public System.Windows.Input.ICommand PickInkCommand { get; }
    public string ColorEntry
    {
        get => _colorEntry;
        set
        {
            if (!SetProperty(ref _colorEntry, value ?? "")) return;
            OnPropertyChanged(nameof(ColorError));
            if (WidgetSpec.IsColor(value))
            {
                _spec.AutoInk = false;
                _spec.Color = ColorEntry;
                Notify();
            }
        }
    }

    public string ColorError => WidgetSpec.IsColor(ColorEntry) ? "" : "Введите #RRGGBB";
    public bool AutoInk
    {
        get => _spec.AutoInk;
        set { if (value != AutoInk) { _spec.AutoInk = value; Notify(); } }
    }
    private (string Ink, double Ratio, double Risk) Analyse()
    {
        var ink = MediaLoader.BrushFromHex(_spec.Color).Color;
        if (_owner.Colors is not { } colors || !IsText) return (_spec.Color, 0, 0);
        var tint = _spec.Background switch
        {
            Backdrop.Light => Color.FromRgb(245,249,255),
            Backdrop.Glass => Color.FromArgb(96,241,248,255),
            Backdrop.Template => MediaLoader.BrushFromHex(_owner.Template.BackgroundColor).Color,
            _ => Color.FromRgb(16,23,36)
        };
        return colors.Inspect(_spec, tint, ink, _owner.Plan?.Options ?? new SceneEffects());
    }
    public string Legibility
    {
        get
        {
            if (!IsText || _owner.Colors == null) return "";
            var a = Analyse();
            if (AutoInk) return "Автоцвет  ·  " + a.Ink;
            return $"Контраст ≈ {a.Ratio:F1} к 1" + (a.Ratio < 4.5 ? "  ·  проверьте читаемость" : "");
        }
    }
    internal void RefreshInk()
    {
        if (AutoInk) OnPropertyChanged(nameof(Ink));
        OnPropertyChanged(nameof(Legibility));
        OnPropertyChanged(nameof(Halo));
        if (IsClock) OnPropertyChanged(nameof(ClockEffect));
        OnPropertyChanged(nameof(AnimateClock));
    }
    public int ClockRate => _owner.SnowFps;
    public int GlassRadius
    {
        get => _spec.GlassRadius;
        set { if (value != GlassRadius && !Locked) { _spec.GlassRadius = value; Notify(); } }
    }
    public DropShadowEffect? Halo
    {
        get
        {
            if (!IsText) return null;
            bool neon = IsClock && _spec.Face == ClockFace.Neon;
            double risk = _owner.Plan?.Options.ContrastGuard == true ? Analyse().Risk : 0;
            if (!neon && risk <= .03 && SpecialClock) return null;
            var ink = ((SolidColorBrush)Ink).Color;
            var shade = Palette.Luminance(ink.R,ink.G,ink.B) > .18 ? Color.FromRgb(5,12,25) : Colors.White;
            var glow = new DropShadowEffect
            {
                Color = risk > .03 ? shade : neon ? ink : Color.FromRgb(11,20,34),
                ShadowDepth = risk > .03 || neon ? 0 : 2,
                BlurRadius = risk > .03 ? 6 - 3*risk : neon ? 13 : 7,
                Opacity = risk > .03 ? .68+.32*risk : neon ? .94 : .62
            };
            glow.Freeze();
            return glow;
        }
    }
    public Brush Ink => MediaLoader.BrushFromHex(AutoInk ? Analyse().Ink : _spec.Color);
    public IReadOnlyList<string> Styles { get; } = new[] { "Без фона · мягкая тень", "Матовое стекло", "Тёмная карточка", "Стиль шаблона", "Светлая карточка" };
    public int StyleIndex
    {
        get => (int)_spec.Background;
        set
        {
            if (value is < 0 or > 4 || value == StyleIndex) return;
            _spec.Background = (Backdrop)value;
            Notify();
        }
    }
    public int Opacity
    {
        get => _spec.Opacity;
        set { if (Opacity != value) { _spec.Opacity = value; Notify(); } }
    }
    public bool HasSurface => _spec.Background != Backdrop.None;
    public double Alpha => _spec.Alpha;
    public bool Glass => _spec.Background == Backdrop.Glass && Alpha > 0;
    public Brush Surface => _spec.Background switch
    {
        Backdrop.Glass => MediaLoader.BrushFromHex("#60F1F8FF"),
        Backdrop.Light => MediaLoader.BrushFromHex("#F5F9FF"),
        Backdrop.Dark => MediaLoader.BrushFromHex("#101724"),
        Backdrop.Template => new LinearGradientBrush(MediaLoader.BrushFromHex(_owner.Template.BackgroundColor).Color,
            MediaLoader.BrushFromHex("#152131").Color, 35),
        _ => Brushes.Transparent
    };
    public Brush Edge => _spec.Background switch
    {
        Backdrop.Glass => MediaLoader.BrushFromHex("#9AFFFFFF"),
        Backdrop.Template => MediaLoader.BrushFromHex(_owner.Template.AccentColor),
        _ => Brushes.Transparent
    };
    public Brush Frost
    {
        get
        {
            if (!Glass || _owner.BackgroundImage is not { } image) return Brushes.Transparent;
            var scale = Math.Max(1280 / image.Width, 720 / image.Height);
            var width = image.Width * scale;
            var height = image.Height * scale;
            return new ImageBrush(image)
            {
                ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
                Viewbox = new Rect((X + (width - 1280) / 2) / width, (Y + (height - 720) / 2) / height,
                    Width / width, Height / height),
                Stretch = Stretch.Fill
            };
        }
    }

    public double TextWidth => Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Weather or WidgetKind.Countdown
        ? 10000 : Width - 12;
    public double Width => _spec.Width;
    public double Height => _spec.Height;
    public double MaxX => WidgetLayout.CanvasWidth - Width;
    public double MaxY => WidgetLayout.CanvasHeight - Height;
    public double X { get => _spec.X; set => Move(value, Y); }
    public double Y { get => _spec.Y; set => Move(X, value); }

    public void Select() => _owner.Selected = this;

    public void Move(double x, double y)
    {
        if (Locked || (x == X && y == Y)) return;
        _spec.X = x;
        _spec.Y = y;
        _spec.Clamp();
        OnPropertyChanged(nameof(X));
        OnPropertyChanged(nameof(Y));
        RefreshInk();
        OnPropertyChanged(nameof(Frost));
        _owner.Edited(this);
    }

    public void ToggleRemoval()
    {
        _spec.Removed = !Removed;
        _spec.Visible = !Removed;
        Notify();
    }

    internal void UpdateText(string text)
    {
        if (_dynamic == text) return;
        _dynamic = text;
        OnPropertyChanged(nameof(DisplayText));
        OnPropertyChanged(nameof(Rendered));
    }

    internal void UpdateBackdrop()
    {
        RefreshInk();
        OnPropertyChanged(nameof(Frost));
        OnPropertyChanged(nameof(CanToggle));
        OnPropertyChanged(nameof(Rendered));
    }

    private void Notify()
    {
        _spec.Clamp();
        OnPropertyChanged(string.Empty);
        _owner.Edited(this);
    }
}
