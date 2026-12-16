using static System.Math;
namespace Dustline;

public sealed partial class Scene
{
    void RigArt()
    {
        Rig r = g.Truck;
        var car = r.Car;
        double a = car.Axle * 50, radius = car.Radius * 50;
        double x = X(r.X), y = Y(r.Y), scale = Scale / 50;
        double shadow = Clamp(1 - (Ground(x) - y) / 190, .08, .68);
        p.Oval(x, Ground(x) + 4, a * scale * 1.6, 8 * scale, InkBlue, shadow);
        p.Push(x, y, scale, -r.Pitch);
        uint color = car.Paint;
        bool wagon = g.Data.Car == 1, coupe = g.Data.Car == 2;
        double roof = coupe ? -39 : -53, rear = wagon ? -81 : -40;
        if (Region == 2)
        {
            for (int i = 1; i <= 7; i++)
                p.Line(a + 28, -11, a + 232, 20, 18 * i, 0xffed99, .045);
        }
        p.Box(-a - 31, -9, 2 * a + 61, 23, 6, InkBlue);
        p.Poly(InkBlue, rear - 21, -15, rear, roof - 4, 17, roof - 4, 49, -19, a + 30, -16, a + 36, 3, -a - 26, 4, -a - 30, -17);
        p.Poly(color, rear - 17, -12, rear + 2, roof, 16, roof, 49, -16, a + 28, -13, a + 30, -1, -a - 25, 0, -a - 26, -14);
        p.Poly(0x162539, rear + 9, roof + 5, 13, roof + 5, 37, -16, rear, -16);
        p.Poly(0x477388, -10, roof + 6, 12, roof + 6, 32, -19, 19, -19);
        p.Poly(0x96ced0, 3, roof + 6, 11, roof + 6, 30, -20, 25, -20);
        p.Line(-14, roof + 3, -14, -14, 5, color);
        if (wagon) p.Line(-42, roof + 2, -42, -15, 5, color);
        if (!coupe)
        {
            p.Box(rear - 3, roof - 9, 60, 7, 2, InkBlue);
            for (int i = 0; i < 4; i++) p.Box(rear + 5 + i * 13, roof - 8, 9, 4, 1, 0xffe590);
        }
        else
        {
            p.Line(-a, -11, -a - 8, -33, 6, InkBlue);
            p.Box(-a - 27, -36, 40, 6, 2, InkBlue);
        }
        p.Poly(color, -a - 26, -15, a + 30, -15, a + 25, 6, 37, 6, 29, 16, -36, 16, -46, 5, -a - 26, 0);
        p.Line(-a - 23, -14, a + 26, -14, 2.8, 0xffdc88);
        p.Poly(0x212638, -43, 12, -30, -12, 25, -12, 12, 13);
        p.Poly(White, -36, 12, -23, -12, 15, -12, 2, 13);
        p.Label("0" + (g.Data.Car + 1), -10, 0, 17, InkBlue, true);
        if (!Home && g.Pedal < 0)
        {
            p.Oval(-a - 25, -9, 21, 17, 0xff2424, .35);
            p.Oval(-a - 25, -9, 12, 10, 0xff4927, .55);
        }
        p.Box(-a - 28, -12, 9, 8, 2, 0xff362b);
        p.Box(a + 17, -12, 14, 7, 2, White);
        p.Oval(a + 26, -8, 14 + Sin(g.Time * 3), 11, Gold, .24);
        p.Box(a + 22, 0, 18, 7, 3, 0x273247);
        p.Box(-a - 34, -1, 18, 7, 3, 0x273247);
        for (int side = -1; side <= 1; side += 2)
        {
            double u = side * a;
            p.Poly(InkBlue, u - 34, 10, u - 25, -6, u + 22, -6, u + 34, 10, u + 29, 17, u - 32, 17);
            p.Line(u - 22, -5, u + 20, -5, 3, 0x465063);
        }
        p.Pop();
        Tire(r.Rear, -1);
        Tire(r.Front, 1);

        void Tire(Wheel wheel, int side)
        {
            double u = Home ? x + side * a * scale : X(wheel.X);
            double v = Home ? Ground(u) - radius * scale : Y(wheel.Y);
            p.Line(x + side * a * scale * .55, y + 9 * scale, u, v, 7 * scale, 0x242335);
            p.Push(u, v, scale * radius / 25, wheel.Spin);
            p.Oval(0, 0, 25, 25, 0x0c1221);
            for (int j = 0; j < 14; j++)
            {
                double dx = Cos(j * Tau / 14), dy = Sin(j * Tau / 14);
                p.Line(dx * 21, dy * 21, dx * 25, dy * 25, 5, 0x252a38);
            }
            p.Oval(0, 0, 18, 18, 0x383b49);
            p.Oval(0, 0, 14, 14, White);
            p.Oval(0, 0, 11, 11, 0x202737);
            for (int j = 0; j < 5; j++) p.Line(0, 0, 11 * Cos(j * Tau / 5), 11 * Sin(j * Tau / 5), 3, 0xabb4ba);
            p.Oval(0, 0, 5, 5, color);
            p.Pop();
        }
    }
}
