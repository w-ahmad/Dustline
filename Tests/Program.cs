using Dustline;
using System.Diagnostics;
using System.Globalization;
using static Dustline.ActionId;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int checks = 0;
void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
    checks++;
}
Game NewRun(int car = 0, int region = 0)
{
    Game g = new(new Profile { Car = car, Region = region, Owned = [true, true, true] });
    g.Choose(Start);
    return g;
}
void Frames(Game g, int n, double pedal = 1, int fps = 60)
{
    for (int k = 0; k < n; k++) g.Advance(1d / fps, pedal);
}
double Pilot(Rig r) => r.Grounded ? (r.Vx > 8 ? 0 : 1) : Math.Clamp(-r.Pitch * 7 - r.Rate * 3, -1, 1);

var watch = Stopwatch.StartNew();
int frames = 0;
for (int car = 0; car < 3; car++)
    for (int region = 0; region < 3; region++)
    {
        var g = NewRun(car, region);
        bool air = false, land = false;
        int refills = 0;
        g.Sound += cue => { if (cue == Cue.Fuel) refills++; };
        for (int k = 0; k < 3600 && g.Mode == Screen.Drive; k++)
        {
            g.Advance(1d / 60, Pilot(g.Truck));
            frames++;
            air |= !g.Truck.Grounded;
            land |= air && g.Truck.Grounded;
            Check(double.IsFinite(g.Truck.Y + g.Truck.X + g.Truck.Rate), "non-finite state");
            Check(g.Fuel >= 0 && g.Fuel <= g.Truck.Capacity, "fuel bounds");
        }
        Console.WriteLine($"{g.Truck.Car.Name} / {Fleet.Routes[region]}   {g.Distance} m   {g.Earned} coins   {refills} refills");
        Check(g.Distance > 200 && refills >= 1, "controlled drive failed");
        Check(g.Earned == g.Collected.Count && g.Earned > 10 && g.Earned == g.Data.Coins, "duplicate collection");
        Check(g.Distance == g.Data.Records[region], "record lost");
        Check(land, "suspension never landed");
        var road = g.Road;
        for (int k = -2000; k <= 2000; k++)
        {
            double x = 16d * k;
            Check(Math.Abs(road.Height(x - .001) - road.Height(x + .001)) < .01, "terrain seam");
            Check(Math.Abs(road.Slope(x - .001) - road.Slope(x + .001)) < .01, "slope discontinuity");
        }
    }
Console.WriteLine($"{frames} simulation frames and terrain checks in {watch.ElapsedMilliseconds} ms");
var slow = NewRun();
var fast = NewRun();
Frames(slow, 240);
Frames(fast, 576, 1, 144);
Check(Math.Abs(slow.Truck.X - fast.Truck.X) < .08, "render cadence changed physics");
slow.Choose(Pause);
double frozen = slow.Truck.X;
Frames(slow, 60);
Check(slow.Truck.X == frozen, "pause drift");
slow.Choose(Pause);
Frames(slow, 120, -1);
Check(slow.Truck.Vx < 1, "brake");
slow.Choose(Retry);
Frames(slow, 5200, 0);
Check(slow.Result == "Out of fuel", "fuel depletion");
slow.Choose(Retry);
slow.Truck.Pitch = Math.PI;
Frames(slow, 2);
Check(slow.Mode == Screen.Results && slow.Result == "Rolled over", "roof impact");
slow.Choose(Retry);
Check(slow.Distance == 0 && slow.Earned == 0 && slow.Fuel == slow.Truck.Capacity, "restart");
var shop = new Game(new());
shop.Choose(Car);
shop.Choose(Start);
Check(!shop.Data.Owned[1] && shop.Mode == Screen.Garage, "unaffordable purchase");
shop.Data.Coins = 500;
shop.Choose(Start);
Check(shop.Data.Owned[1] && shop.Data.Coins == 455, "unlock");
for (int i = 0; i < 6; i++) shop.Choose(Tank);
Check(shop.Data.Parts[1][3] == 5 && shop.Data.Coins == 275, "upgrade cap or price");
shop.Choose(Start);
Check(shop.Fuel == 66, "fuel upgrade");
string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
try
{
    Check(shop.Data.Save(path), "save");
    var data = Profile.Load(path);
    Check(data.Coins == 275 && data.Parts[1][3] == 5 && data.Owned[1], "round trip");
    File.WriteAllText(path, "{\"Car\":42}");
    Check(Profile.Load(path).Car == 0, "invalid car accepted");
    File.WriteAllText(path, "bad");
    Check(Profile.Load(path).Owned[0], "corrupt save");
}
finally { File.Delete(path); }

for (int i = 0; i < 6; i++)
{
    var g = NewRun(i % 3, i % 3);
    Frames(g, 164);
    if (i == 0) g.Choose(Garage);
    if (i == 4) g.Choose(Pause);
    if (i == 5) Frames(g, 600);
    var svg = new Svg();
    Scene scene = new(g, svg);
    scene.Draw();
    Check(scene.Buttons.Count > 0 && scene.Buttons.All(b => b.X >= 0 && b.Y >= 0 && b.X + b.W <= 1280 && b.Y + b.H <= 720), "controls clipped");
    if (args.Length > 0)
    {
        Directory.CreateDirectory(args[0]);
        svg.Write(Path.Combine(args[0], $"shot{i}.svg"));
    }
}
Console.WriteLine($"Passed {checks} checks");
