using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Rendering;

public sealed class ColorShader : ShaderEffect
{
    private static readonly Lazy<byte[]> Bytecode = new(Compile);
    [ThreadStatic] private static PixelShader? _shader;
    [ThreadStatic] private static bool _failed;
    public static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty(nameof(Input), typeof(ColorShader), 0);
    public static readonly DependencyProperty LiftProperty = Constant(nameof(Lift), 0, 0);
    public static readonly DependencyProperty GainProperty = Constant(nameof(Gain), 1, 1);
    public static readonly DependencyProperty ChromaProperty = Constant(nameof(Chroma), 2, 1);

    private static DependencyProperty Constant(string name, int register, double initial) =>
        DependencyProperty.Register(name, typeof(double), typeof(ColorShader),
            new UIPropertyMetadata(initial, PixelShaderConstantCallback(register)));

    public Brush Input { get => (Brush)GetValue(InputProperty); set => SetValue(InputProperty, value); }
    public double Lift { get => (double)GetValue(LiftProperty); set => SetValue(LiftProperty, value); }
    public double Gain { get => (double)GetValue(GainProperty); set => SetValue(GainProperty, value); }
    public double Chroma { get => (double)GetValue(ChromaProperty); set => SetValue(ChromaProperty, value); }

    public ColorShader()
    {
        if (_shader == null)
        {
            using var stream = new MemoryStream(Bytecode.Value, writable: false);
            var pixel = new PixelShader { ShaderRenderMode = ShaderRenderMode.Auto };
            pixel.SetStreamSource(stream);
            pixel.Freeze();
            _shader = pixel;
        }
        PixelShader = _shader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(LiftProperty);
        UpdateShaderValue(GainProperty);
        UpdateShaderValue(ChromaProperty);
    }

    public static ColorShader? TryCreate(SceneEffects options)
    {
        if (_failed || options.SoftwareColor || (RenderCapability.Tier >> 16) == 0 ||
            !RenderCapability.IsPixelShaderVersionSupported(2, 0)) return null;
        try
        {
            return new ColorShader
            {
                Lift = options.Brightness / 100.0,
                Gain = options.Contrast / 100.0,
                Chroma = options.Saturation / 100.0
            };
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _failed = true;
            Trace.TraceWarning("Шейдер недоступен. Цвет будет рассчитан на CPU. " + ex.Message);
            return null;
        }
    }

    [ComImport, Guid("8BA5FB08-5195-40E2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IBlob
    {
        [PreserveSig] IntPtr GetBufferPointer();
        [PreserveSig] nuint GetBufferSize();
    }

    [DllImport("d3dcompiler_47.dll", ExactSpelling = true, CharSet = CharSet.Ansi)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int D3DCompile(byte[] data, nuint length, string name, IntPtr macros, IntPtr include,
        string entry, string target, uint flags, uint flags2, out IBlob? code, out IBlob? errors);

    private static byte[] Compile()
    {
        using var source = typeof(ColorShader).Assembly.GetManifestResourceStream("Winter.Color.hlsl")
            ?? throw new InvalidDataException("Нет встроенной программы цветокоррекции.");
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        var bytes = buffer.ToArray();
        var result = D3DCompile(bytes, (nuint)bytes.Length, "Color.hlsl", IntPtr.Zero, IntPtr.Zero,
            "main", "ps_2_0", 0, 0, out var code, out var errors);
        try
        {
            if (result < 0 || code == null)
                throw new InvalidOperationException(errors == null ? $"D3DCompile 0x{result:X8}" :
                    Marshal.PtrToStringAnsi(errors.GetBufferPointer()));
            var output = new byte[checked((int)code.GetBufferSize())];
            Marshal.Copy(code.GetBufferPointer(), output, 0, output.Length);
            return output;
        }
        finally
        {
            if (errors != null) Marshal.ReleaseComObject(errors);
            if (code != null) Marshal.ReleaseComObject(code);
        }
    }
}
