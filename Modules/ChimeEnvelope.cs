using System.IO;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.Modules;

public static class ChimeEnvelope
{
    private static readonly Lazy<double[]> Data = new(Decode);
    public static double At(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || seconds >= 60) return 0;
        var index = (int)(seconds * 30);
        return index < Data.Value.Length ? Data.Value[index] : 0;
    }

    private static double[] Decode()
    {
        using var input = SoundAssets.Open("newyear.wav");
        using var reader = new BinaryReader(input);
        if (reader.ReadUInt32() != 0x46464952) return [];
        input.Position = 20;
        if (reader.ReadInt16() != 1 || reader.ReadInt16() != 1 || reader.ReadInt32() != 22050) return [];
        input.Position = 34;
        if (reader.ReadInt16() != 16 || reader.ReadUInt32() != 0x61746164) return [];
        int samples = checked((int)reader.ReadUInt32() / 2);
        if (samples <= 0 || samples > 22050 * 60 || input.Length - input.Position < samples * 2) return [];
        const int stride = 735;
        var result = new double[(samples + stride - 1) / stride];
        for (int i = 0; i < samples; i++)
        {
            double sample = reader.ReadInt16() / 32768.0;
            result[i / stride] += sample * sample;
        }
        var peak = result.Max();
        if (peak > 0) for (int i = 0; i < result.Length; i++) result[i] = Math.Sqrt(result[i] / peak);
        return result;
    }
}
