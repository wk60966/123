namespace NovogodniyRabochiyStol.Helpers;

public sealed class SnowEngine
{
    public const int MaxParticles = 220;

    private readonly Random _random = new();
    private Flake[] _flakes = Array.Empty<Flake>();

    public struct Flake
    {
        public double X;
        public double Y;
        public double Radius;
        public double Speed;
        public double Drift;
        public double Phase;
        public double PhaseSpeed;
        public byte Layer;
    }

    public int Count => _flakes.Length;

    public ref readonly Flake this[int index] => ref _flakes[index];

    public static int ParticleCountFor(int intensity)
    {
        return intensity switch
        {
            <= 1 => 60,
            2 => 120,
            _ => MaxParticles
        };
    }

    public void SetCount(int count, double width, double height)
    {
        count = Math.Clamp(count, 0, MaxParticles);
        if (count == _flakes.Length)
        {
            return;
        }

        var next = new Flake[count];
        var keep = Math.Min(_flakes.Length, count);
        Array.Copy(_flakes, next, keep);
        for (var i = keep; i < count; i++)
        {
            next[i] = CreateFlake(width, height, true);
        }

        _flakes = next;
    }

    public void Clear()
    {
        _flakes = Array.Empty<Flake>();
    }

    public void Update(double seconds, double width, double height, double wind = 0.0, ISnowCollision? drift = null)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        seconds = Math.Min(seconds, 0.1);

        for (var i = 0; i < _flakes.Length; i++)
        {
            ref var flake = ref _flakes[i];

            flake.Phase += flake.PhaseSpeed * seconds;
            var previousY = flake.Y;
            flake.Y += flake.Speed * seconds;
            flake.X += (flake.Drift + Math.Sin(flake.Phase) * 12.0 + wind * (0.6 + flake.Layer * 0.2)) * seconds;

            if (drift?.Land(ref flake,previousY,seconds) == true || flake.Y - flake.Radius > height)
            {
                flake.Y = -flake.Radius;
                flake.X = _random.NextDouble() * width;
            }

            if (flake.X < -flake.Radius)
            {
                flake.X = width + flake.Radius;
            }
            else if (flake.X > width + flake.Radius)
            {
                flake.X = -flake.Radius;
            }
        }
    }

    private Flake CreateFlake(double width, double height, bool randomY)
    {
        var layer = _random.Next(0, 3);
        var radius = 1.2 + layer * 1.1 + _random.NextDouble() * 0.6;

        return new Flake
        {
            X = _random.NextDouble() * Math.Max(width, 1.0),
            Y = randomY ? _random.NextDouble() * Math.Max(height, 1.0) : -radius,
            Radius = radius,
            Speed = 22.0 + layer * 18.0 + _random.NextDouble() * 14.0,
            Drift = (_random.NextDouble() - 0.5) * 14.0,
            Phase = _random.NextDouble() * Math.PI * 2.0,
            PhaseSpeed = 0.6 + _random.NextDouble() * 1.2,
            Layer = (byte)layer
        };
    }
}
public interface ISnowCollision { bool Land(ref SnowEngine.Flake f,double previousY,double seconds); }
