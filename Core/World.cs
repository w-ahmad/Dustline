using static System.Math;
namespace Dustline;

public record Vehicle(string Name, double Mass, double Axle, double Radius, double Power, double Grip, double Tank, uint Paint, int Price);
public static class Fleet
{
    public static readonly Vehicle[] Cars = [
        new("Kestrel", 930, 1.25, .49, 3750, 1.1, 30, 0xff5937, 0),
        new("Nomad", 1380, 1.48, .58, 5250, 1.28, 40, 0xffbc29, 45),
        new("Viper", 780, 1.32, .43, 4200, 1.18, 28, 0x22e7cc, 90)
    ];
    public static readonly string[] Routes = ["Mesa Run", "Pine Pass", "Polar Night"];
    public static readonly string[] Parts = ["Motor", "Tires", "Dampers", "Fuel tank"];
}

public readonly record struct Track(int Region)
{
    public static double Noise(int i)
    {
        uint h = unchecked((uint)i * 0x9e3779b9u);
        h ^= h >> 16;
        h *= 0x7feb352d;
        h ^= h >> 15;
        return h / (double)uint.MaxValue;
    }

    // Hermite segments keep the contact normal continuous across sector boundaries.
    public double Height(double x)
    {
        double t = x / 16;
        int i = (int)Floor(t);
        t -= i;
        int seed = i + 321 + Region * 527;
        double ridge = (Noise(seed) - .5 + (Noise(seed + 1) - Noise(seed)) * t * t * (3 - 2 * t)) * 6;
        double challenge = Min(1, Abs(x) / 700);
        double fade = Clamp((x - 3) / 19, 0, 1);
        return fade * fade * (3 - 2 * fade) * (.76 + challenge * .77 + Region * .09) *
            (ridge + 2.5 * Sin(x * .149 + Region) + .72 * Sin(x * .41) + (.09 + challenge * .17) * Sin(x * .99));
    }

    public double Slope(double x) => (Height(x + .12) - Height(x - .12)) / .24;
    public double FuelX(int i) => 140 + i * 195;
    public double CoinX(int i) => 11 + i / 6 * 32 + (i % 6) * 1.9;
    public double CoinY(int i) => Height(CoinX(i)) + 1.05 + .82 * Sin(i % 6 * PI / 5);
}

public struct Wheel
{
    public double X, Y, Spin, Speed;
    public bool Touch;
}

public sealed class Rig(Vehicle car, int[] parts)
{
    public readonly Vehicle Car = car;
    public double X, Y = car.Radius + .43, Vx, Vy, Pitch, Rate;
    public Wheel Rear, Front;
    public bool Grounded => Rear.Touch || Front.Touch;
    public double Impact;
    public double Capacity => Car.Tank * (1 + .13 * parts[3]);

    // SI units, positive pitch is nose up. Integrate forces at the two tire patches.
    public void Move(Track road, double pedal, double dt)
    {
        double c = Cos(Pitch), s = Sin(Pitch), fx = 0, fy = -9.81, torque = 0;
        Impact = 0;
        Contact(ref Rear, -Car.Axle);
        Contact(ref Front, Car.Axle);
        Vx += (fx - Vx * (.055 + .006 * Abs(Vx))) * dt;
        Vy += fy * dt;
        Rate += (torque / (.64 * Car.Axle * Car.Axle + .26) - Rate * .95 + (!Grounded ? pedal * 3.65 : 0)) * dt;
        Rate = Clamp(Rate, -5, 5);
        Pitch = IEEERemainder(Pitch + Rate * dt, Tau);
        X += Vx * dt;
        Y += Vy * dt;
        if (X < -3) { X = -3; Vx = Max(0, Vx); }

        void Contact(ref Wheel wheel, double side)
        {
            double r = Car.Radius;
            double dx = c * side + s * .57, dy = s * side - c * .57;
            double x = X + dx;
            double slope = road.Slope(x);
            double ny = 1 / Sqrt(1 + slope * slope), nx = -slope * ny;
            double compression = r - (Y + dy - road.Height(x)) * ny;
            wheel.X = x;
            wheel.Y = Y + dy + Clamp(compression / ny, 0, .55);
            wheel.Touch = compression >= 0;
            double drive = Car.Power * (1 + .1 * parts[0]) * pedal;
            if (pedal < 0 && Vx < -5) drive = 0;
            if (pedal > 0) drive *= Clamp(1 - wheel.Speed * r / 34, 0, 1);
            double traction = 0;
            if (wheel.Touch)
            {
                double vx = Vx - Rate * dy, vy = Vy + Rate * dx;
                double normalSpeed = vx * nx + vy * ny;
                Impact = Max(Impact, -normalSpeed);
                double load = Clamp(35 * compression - (5.6 + parts[2] * .48) * normalSpeed + 180 * Max(0, compression - .36), 0, 95);
                double limit = load * (Car.Grip + .09 * parts[1]) * (1 - road.Region * .09);
                double slip = wheel.Speed * r - (vx * ny - vy * nx);
                traction = Clamp(slip * 4, -limit, limit);
                double ax = nx * load + ny * traction, ay = ny * load - nx * traction;
                fx += ax;
                fy += ay;
                torque += dx * ay - (dy - r + compression) * ax;
            }
            // Effective wheel inertia includes reflected drivetrain inertia.
            wheel.Speed += ((drive / Car.Mass - traction) / (.068 * r) - .16 * wheel.Speed) * dt;
            wheel.Speed = Clamp(wheel.Speed, -65, 85);
            wheel.Spin = IEEERemainder(wheel.Spin + wheel.Speed * dt, Tau);
        }
    }

    public bool Wrecked(Track road)
    {
        for (int i = -1; i <= 1; i++)
        {
            double x = X + i * .68 * Cos(Pitch) - .88 * Sin(Pitch);
            if (Y + i * .68 * Sin(Pitch) + .88 * Cos(Pitch) < road.Height(x) + .11) return true;
        }
        return false;
    }
}
