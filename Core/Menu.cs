using static System.Math;
namespace Dustline;

public sealed partial class Scene
{
    void Tile(ActionId id, double x, double y, double w, double h, string title = "", bool primary = false)
    {
        Buttons.Add(new(id, x, y, w, h));
        bool focus = Hover == id;
        if (focus) p.Box(x - 3, y - 3, w + 6, h + 6, 17, White);
        p.Box(x, y, w, h, 14, primary ? Gold : 0x253049);
        if (title.Length > 0) p.Label(title, x + w / 2, y + h / 2, 23, primary ? InkBlue : White, true);
    }
    void Balance(double x, double y, int coins)
    {
        Coin(x, y, 13);
        p.Label(coins.ToString(), x + 24, y, 24, White);
    }
    void Garage()
    {
        var data = g.Data;
        int car = data.Car;
        p.Push(62, 133, 1, -.086);
        for (int j = 0; j < 3; j++) p.Line(9 + j * 17, -66, 0 + j * 17, -42, 11, Gold);
        p.Label("OVERLAND   /   RALLY", 62, -54, 18, White);
        p.Label("DUSTLINE", 3, 12, 101, InkBlue);
        p.Label("DUSTLINE", 0, 5, 101, White);
        p.Poly(Gold, 2, 59, 416, 59, 8, 67);
        p.Pop();
        p.Box(60, 610, 535, 63, 18, InkBlue, .88);
        p.Label("BEST", 88, 642, 17, Grey);
        p.Label($"{data.Records[Region]} m", 154, 642, 23, White);
        p.Label("A / D   BRAKE  •  GAS", 350, 642, 17, Gold);

        p.Box(664, 44, 554, 642, 31, InkBlue, .28);
        p.Box(664, 35, 554, 642, 31, InkBlue, .98);
        p.Label("GARAGE", 700, 87, 26, White);
        Tile(ActionId.Quit, 856, 63, 80, 48);
        p.Label("QUIT", 896, 87, 15, White, true);
        Balance(965, 87, data.Coins);
        Tile(ActionId.Mute, 1102, 63, 84, 48);
        p.Label(data.Muted ? "MUTED" : "SOUND", 1144, 87, 15, data.Muted ? Grey : Mint, true);
        Tile(ActionId.Car, 696, 137, 490, 91);
        p.Label($"VEHICLE   0{car + 1} / 03", 721, 163, 14, Mint);
        p.Label(g.Truck.Car.Name, 721, 197, 28, White);
        p.Label(car switch { 0 => "All-rounder", 1 => "High grip", _ => "Lightweight" }, 960, 187, 18, Grey);
        p.Label("›", 1152, 182, 36, Gold, true);
        Tile(ActionId.Route, 696, 241, 490, 86);
        p.Label($"TRAIL   0{Region + 1} / 03", 721, 267, 14, Mint);
        p.Label(Fleet.Routes[Region], 721, 299, 26, White);
        p.Label(Region switch { 0 => "Rolling dunes", 1 => "Steep climbs", _ => "Low traction" }, 960, 288, 18, Grey);
        p.Label("›", 1152, 284, 36, Gold, true);
        p.Label("UPGRADES", 698, 365, 16, Grey);
        for (int i = 0; i < 4; i++)
        {
            double x = 696 + i % 2 * 251, y = 390 + i / 2 * 85;
            Tile(ActionId.Motor + i, x, y, 239, 74);
            int level = data.Parts[car][i];
            p.Label(Fleet.Parts[i], x + 17, y + 24, 19, White);
            if (level != 5) Coin(x + 167, y + 24, 9);
            p.Label(level == 5 ? "MAX" : g.Cost(i).ToString(), x + 184, y + 24, 17, Gold);
            for (int j = 0; j < 5; j++) p.Box(x + 17 + j * 42, y + 48, 36, 7, 3, j < level ? Mint : 0x45516a);
        }
        Tile(ActionId.Start, 696, 573, 490, 73, data.Owned[car] ? "START RUN     ›" : $"UNLOCK   /   {g.Truck.Car.Price} COINS", true);
    }
    void Hud()
    {
        p.Box(30, 26, 315, 80, 18, InkBlue, .92);
        double fuel = g.Fuel / g.Truck.Capacity;
        uint color = fuel > .25 ? Mint : 0xff5937;
        p.Label($"FUEL   {(int)Ceiling(fuel * 100)}%", 51, 51, 17, White);
        p.Label($"NEXT   {Max(0, (int)(g.Road.FuelX(g.NextFuel) - g.Truck.X))} m", 198, 51, 16, Grey);
        p.Box(51, 74, 273, 10, 5, 0x45455d);
        if (fuel > .001) p.Box(51, 74, 273 * fuel, 10, 5, color);
        p.Box(515, 26, 250, 80, 18, InkBlue, .92);
        p.Label($"{g.Distance} m", 640, 55, 32, White, true);
        p.Label($"{Abs(g.Truck.Vx) * 3.6:0} KM/H", 640, 87, 16, Gold, true);
        p.Box(991, 26, 174, 66, 17, InkBlue, .92);
        Balance(1021, 59, g.Earned);
        if (g.Mode == Screen.Drive)
        {
            Tile(ActionId.Pause, 1179, 26, 70, 66, "II");
            Tile(ActionId.Brake, 35, 580, 179, 105, "BRAKE", g.Pedal < 0);
            Tile(ActionId.Gas, 1066, 580, 179, 105, "GAS", g.Pedal > 0);
            if (g.Distance < 25) p.Label("IN AIR     /     BRAKE tilts down     •     GAS tilts up", 640, 662, 18, White, true);
            return;
        }
        bool pause = g.Mode == Screen.Pause;
        p.Box(0, 0, 1280, 720, 0, InkBlue, .55);
        p.Box(380, 160, 520, 405, 28, InkBlue);
        p.Label(Fleet.Routes[Region].ToUpperInvariant(), 640, 207, 18, Mint, true);
        p.Label(pause ? "Paused" : g.Result, 640, 265, 44, White, true);
        p.Label($"{g.Distance} m     /     +{g.Earned} coins", 640, 326, 24, Gold, true);
        p.Label($"Personal best    {g.Data.Records[Region]} m", 640, 365, 19, Grey, true);
        Tile(pause ? ActionId.Pause : ActionId.Retry, 413, 404, 454, 65, pause ? "RESUME" : "RUN AGAIN", true);
        Tile(ActionId.Garage, 413, 483, 454, 57, "GARAGE");
    }
}
