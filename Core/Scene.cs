using static System.Math;
namespace Dustline;

public abstract class Ink
{
    public abstract void Box(double x, double y, double w, double h, double radius, uint color, double alpha = 1);
    public abstract void Oval(double x, double y, double rx, double ry, uint color, double alpha = 1);
    public abstract void Line(double x, double y, double u, double v, double size, uint color, double alpha = 1);
    public abstract void Poly(uint color, params ReadOnlySpan<double> points);
    public virtual void Stamp(uint color, double x, double y, double size, double[] outline)
    {
        Push(x, y, size, 0);
        Poly(color, outline);
        Pop();
    }
    public abstract void Label(string text, double x, double y, double size, uint color, bool center = false);
    public abstract void Push(double x, double y, double scale, double angle);
    public abstract void Pop();
    public abstract void Sky(uint top, uint bottom);
    public virtual void Haze(double t) { }
}

public readonly record struct Button(ActionId Id, double X, double Y, double W, double H)
{
    public bool Contains(double x, double y) => x >= X && x <= X + W && y >= Y && y <= Y + H;
}

public sealed partial class Scene(Game g, Ink p)
{
    const uint White = 0xfff6e5, InkBlue = 0x11192c, Gold = 0xffcb43, Mint = 0x64ebcd, Grey = 0xb5c2d6;
    public readonly List<Button> Buttons = new(16);
    public ActionId? Hover;
    int Region => g.Data.Region;
    bool Home => g.Mode == Screen.Garage;
    double Scale => Home ? 85 : 48;
    double X(double m) => (Home ? 327 : 400) + (m - g.CameraX) * Scale;
    double Y(double m) => (Home ? 548 : 439) - (m - g.CameraY) * Scale;
    double World(double x) => (x - X(0)) / Scale;
    double Ground(double x) => Y(g.Road.Height(World(x)));
    uint Pick(uint mesa, uint pine, uint ice) => Region == 0 ? mesa : Region == 1 ? pine : ice;

    public void Draw()
    {
        Buttons.Clear();
        Landscape();
        Earth();
        if (!Home) Items();
        RigArt();
        foreach (var d in g.Dust)
            if (d.Life > 0) p.Oval(X(d.X), Y(d.Y), 4 + d.Life * 6, 3 + d.Life * 5, d.Color, d.Life);
        if (Home) Garage();
        else Hud();
        if (g.Time < g.NoticeUntil)
        {
            p.Box(463, 112, 354, 48, 20, InkBlue, .94);
            p.Label(g.Notice, 640, 136, 20, White, true);
        }
    }

    void Landscape()
    {
        p.Sky(Pick(0xa64670, 0x247999, 0x10193e), Pick(0xffce78, 0xffedba, 0x48bec5));
        double sun = Home ? 526 : 964;
        double y = 230 + g.CameraY * 1.5;
        if (Region == 2)
            for (int i = 0; i < 120; i++)
                p.Oval(1280 * Track.Noise(i), 300 * Track.Noise(i + 300), 1.4, 1.4, White, .65 + .32 * Sin(i + g.Time * 2));
        for (int i = 8; i > 0; i--) p.Oval(sun, y, 83 + 15 * i, 83 + 15 * i, White, .04);
        p.Oval(sun, y, 83, 83, 0xffefb9);
        if (Region == 2) p.Oval(sun + 25, y - 18, 70, 70, 0x23446b);
        for (int i = 0; i < 15; i++)
        {
            double u = (i * 373 + 320 - (g.Time * 5 + g.CameraX * 2) % 1640 + 1640) % 1640 - 240;
            double v = 80 + Track.Noise(70 + i) * 196;
            p.Box(u, v, 82 + i * 8, 5 + i % 3 * 4, 6, White, .23);
            p.Box(u + 41, v - 7, 52 + i * 2, 10, 5, White, .21);
        }
        if (Region == 2) p.Haze(g.Time);
        for (int layer = 0; layer < 3; layer++)
        {
            double scroll = g.CameraX * (3 + layer * layer * 3);
            int first = (int)Floor(scroll / 207);
            uint col = layer switch
            {
                0 => Pick(0xde8064, 0x78a7a3, 0x456499),
                1 => Pick(0xad5060, 0x397986, 0x34396c),
                _ => Pick(0x703653, 0x20516a, 0x212749)
            };
            for (int i = first - 2; i <= first + 8; i++)
            {
                double u = i * 207 - scroll, h = Track.Noise(i + layer * 10 + 91);
                if (u < -255 || u > 1520) continue;
                double v = 271 + layer * 75 + g.CameraY * (3 + layer * 3) - h * 110;
                if (Region == 0)
                {
                    p.Poly(col, u - 132, v + 200, u - 36, v + 95, u - 24, v + 22, u - 12, v + 22, u - 10, v, u + 45, v, u + 54, v + 54, u + 81, v + 61, u + 95, v + 120, u + 233, v + 211, u + 233, 850, u - 132, 850);
                    p.Poly(layer == 0 ? 0xf69b66u : layer == 1 ? 0xc96358u : 0x904156u, u - 36, v + 95, u - 24, v + 22, u - 12, v + 22, u - 10, v, u + 10, v, u - 1, v + 74);
                    p.Line(u + 30, v + 19, u + 41, v + 94, 6, InkBlue, .12);
                }
                else
                {
                    p.Poly(col, u - 230, v + 225, u, v, u + 252, v + 218, u + 252, 810, u - 230, 810);
                    p.Poly(layer == 0 ? 0xb8d9deu : col, u - 68, v + 67, u, v, u + 79, v + 69, u + 15, v + 40, u + 2, v + 52, u - 13, v + 39);
                    if (layer == 2) for (int n = -4; n <= 4; n++)
                        Pine(u + n * 23, v + Abs(n) * 21 + 30, 60 + Track.Noise(n + i * 15) * 90, col);
                }
            }
        }
    }
    static readonly double[] Tree = [-.034,0,-.034,-.16,-.28,-.12,-.14,-.36,-.24,-.33,
        -.12,-.56,-.19,-.54,0,-1,.19,-.54,.12,-.56,.24,-.33,.14,-.36,.28,-.12,.034,-.16,.034,0];
    static readonly double[] Stone = [-1, 0, 0, -.5, 1, 0, .4, .34];
    void Pine(double x, double y, double h, uint c)
    {
        if (x + h * .3 > 0 && x - h * .3 < 1280) p.Stamp(c, x, y, h, Tree);
    }
    void Earth()
    {
        uint surface = Pick(0xffbc59, 0xa4df68, 0xe1ffff);
        int first = (int)Floor(World(-70) / 5);
        for (int i = first; i < first + 10; i++)
        {
            double m = i * 5 + Track.Noise(i + 5) * 2, x = X(m), y = Ground(x) + 6;
            if (Home && x < 570) continue;
            if (Region != 0) Pine(x, y, 80 + Track.Noise(i) * 120, Pick(0, 0x173d46, 0x15213d));
            else
            {
                uint c = 0x502946;
                p.Box(x - 8, y - 86, 16, 90, 8, c);
                p.Box(x - 29, y - 63, 11, 39, 6, c);
                p.Box(x - 29, y - 36, 32, 12, 6, c);
                p.Box(x + 19, y - 75, 11, 33, 6, c);
                p.Box(x, y - 51, 30, 10, 5, c);
            }
        }
        Span<double> points = stackalloc double[2 * 165];
        for (int i = 0; i <= 162; i++)
        {
            double x = i * 8 - 8;
            points[i * 2] = x;
            points[i * 2 + 1] = Ground(x);
        }
        points[^4] = 1288; points[^3] = 950; points[^2] = -8; points[^1] = 950;
        Span<double> strip = stackalloc double[652];
        points.CopyTo(strip);
        p.Poly(Pick(0xbf5840, 0x598849, 0x548bc3), points);
        for (int k = 0; k < 3; k++)
        {
            for (int i = 0; i <= 162; i++)
            {
                double m = World(points[2 * i]);
                points[2 * i + 1] = strip[2 * i + 1] + (k == 0 ? 22 : k == 1 ? 45 + 8 * Sin(m * 1.8) : 108 + 17 * Sin(m));
                strip[650 - 2 * i] = points[2 * i];
                strip[651 - 2 * i] = strip[2 * i + 1] + 8;
            }
            p.Poly(k == 0 ? Pick(0x693047, 0x284046, 0x293c63) : k == 1 ? Pick(0x422538, 0x203346, 0x1d2741) : InkBlue, points);
        }
        p.Poly(surface, strip);
        for (int i = 0; i < 128; i++)
        {
            int id = i + (int)Floor(World(0) * 4);
            double x = X(id * .25), y = Ground(x) + 18 + Track.Noise(id + 98) * 236;
            double w = 3 + Track.Noise(id) * 15;
            p.Stamp(Pick(0x50283a, 0x253b46, 0x283857), x, y, w, Stone);
        }
    }
    void Items()
    {
        int start = Max(0, (int)(g.Truck.X / 32) - 1) * 6;
        for (int i = start; i < start + 18; i++)
        {
            double x = X(g.Road.CoinX(i));
            if (x < -24 || x > 1304 || g.Collected.Contains(i)) continue;
            double y = Y(g.Road.CoinY(i)) + Sin(g.Time * 4 + i) * 3;
            Coin(x, y, 16);
        }
        double can = g.Road.FuelX(g.NextFuel), u = X(can), v = Y(g.Road.Height(can) + 1);
        if (u < 1350)
        {
            p.Oval(u, v, 44, 44, Mint, .24);
            p.Box(u - 19, v - 22, 38, 46, 6, 0xf23742);
            p.Box(u - 15, v - 28, 17, 7, 2, InkBlue);
            p.Poly(White, u + 6, v - 15, u - 10, v + 3, u - 1, v + 3, u - 5, v + 16, u + 11, v - 4, u + 3, v - 4);
        }
    }
    void Coin(double x, double y, double r)
    {
        p.Oval(x, y, r * 1.45, r * 1.45, Gold, .16);
        p.Oval(x, y + 2, r, r, 0xb66522);
        p.Oval(x, y, r, r, 0xffed87);
        p.Oval(x, y, r * .77, r * .77, 0xffac18);
        p.Poly(White, x, y - r * .56, x + r * .34, y, x, y + r * .56, x - r * .34, y);
    }
}
