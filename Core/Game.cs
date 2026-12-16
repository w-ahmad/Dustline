using static System.Math;
namespace Dustline;

public enum Screen { Garage, Drive, Pause, Results }
public enum Cue { Click, Coin, Fuel, Crash, Thud, Buy, Empty }
public enum ActionId { Start, Car, Route, Motor, Tires, Dampers, Tank, Pause, Garage, Retry, Mute, Gas, Brake, Quit }
public struct Particle
{
    public double X, Y, U, V, Life;
    public uint Color;
}

public sealed class Game
{
    public const double Step = 1.0 / 240;
    public Profile Data { get; }
    public Screen Mode { get; private set; }
    public Rig Truck { get; private set; }
    public Track Road => new(Data.Region);
    public readonly Particle[] Dust = new Particle[150];
    public readonly HashSet<int> Collected = [];
    public int NextFuel, Distance, Earned;
    public double Time, Fuel, CameraX, CameraY, Pedal;
    public string Result = "", Notice = "";
    public double NoticeUntil;
    public event Action<Cue>? Sound;
    public event Action? Save;
    readonly Random rng = new(100);
    int head;
    double accumulator, landingCooldown, dry;
    public Game(Profile profile)
    {
        Data = profile;
        Truck = CreateRig();
        Truck.Move(Road, 0, 0);
        Fuel = Truck.Capacity;
    }
    Rig CreateRig() => new(Fleet.Cars[Data.Car], Data.Parts[Data.Car]);
    public int Cost(int i) => (1 + Data.Parts[Data.Car][i]) * 12;
    public void Message(string text)
    {
        Notice = text;
        NoticeUntil = Time + 1.7;
    }
    public void Choose(ActionId action, int delta = 1)
    {
        int car = Data.Car;
        if (action == ActionId.Mute) Data.Muted = !Data.Muted;
        else if (Mode == Screen.Garage)
        {
            switch (action)
            {
                case ActionId.Car:
                    Data.Car = (car + 3 + delta) % 3;
                    Truck = CreateRig();
                    break;
                case ActionId.Route: Data.Region = (Data.Region + 3 + delta) % 3; break;
                case ActionId.Start:
                    if (!Data.Owned[car])
                    {
                        if (!Spend(Truck.Car.Price)) return;
                        Data.Owned[car] = true;
                        Message("Vehicle unlocked");
                    }
                    else Begin();
                    break;
                case >= ActionId.Motor and <= ActionId.Tank:
                    int i = action - ActionId.Motor;
                    if (!Data.Owned[car]) { Message("Unlock this vehicle first"); return; }
                    if (Data.Parts[car][i] == 5 || !Spend(Cost(i))) return;
                    Data.Parts[car][i]++;
                    Message(Fleet.Parts[i] + " upgraded");
                    break;
                default: return;
            }
        }
        else if (action == ActionId.Pause && Mode is Screen.Pause or Screen.Drive)
            Mode = Mode == Screen.Pause ? Screen.Drive : Screen.Pause;
        else if (action == ActionId.Garage)
        {
            Mode = Screen.Garage;
            Truck = CreateRig();
            CameraX = CameraY = 0;
            Array.Clear(Dust);
        }
        else if (action == ActionId.Retry) Begin();
        else return;
        Sound?.Invoke(Cue.Click);
        Save?.Invoke();

        bool Spend(int amount)
        {
            if (Data.Coins < amount) { Message($"Need {amount - Data.Coins} more coins"); return false; }
            Data.Coins -= amount;
            Sound?.Invoke(Cue.Buy);
            return true;
        }
    }

    void Begin()
    {
        Mode = Screen.Drive;
        Truck = CreateRig();
        Truck.Move(Road, 0, 0);
        Fuel = Truck.Capacity;
        NextFuel = Distance = Earned = 0;
        CameraX = CameraY = accumulator = dry = landingCooldown = NoticeUntil = Pedal = 0;
        Array.Clear(Dust);
        Collected.Clear();
    }
    public void Advance(double seconds, double input)
    {
        Time += seconds;
        if (Mode != Screen.Drive) return;
        accumulator += Min(.1, seconds);
        while (accumulator >= Step && Mode == Screen.Drive)
        {
            Tick(Clamp(input, -1, 1));
            accumulator -= Step;
        }
    }
    void Tick(double input)
    {
        var v = Truck;
        Pedal = Fuel > 0 ? input : 0;
        Fuel = Max(0, Fuel - Step * (.38 + .62 * Abs(Pedal)));
        bool flying = !v.Grounded;
        v.Move(Road, Pedal, Step);
        Distance = Max(Distance, (int)v.X);
        Data.Records[Data.Region] = Max(Data.Records[Data.Region], Distance);
        CameraX += (v.X + Clamp(v.Vx * .21, -1, 4) - CameraX) * Step * 6;
        CameraY += (v.Y - 1 + Clamp(v.Vy * .14, -1.1, 1.1) - CameraY) * Step * 5;
        landingCooldown -= Step;
        if (flying && v.Grounded && v.Impact > 3 && landingCooldown <= 0)
        {
            Sound?.Invoke(Cue.Thud);
            landingCooldown = .25;
            Burst(v.X, v.Y - .8, 12, 0xffd398);
        }
        if (v.Rear.Touch && Abs(v.Vx) > 1 && rng.NextDouble() < .15)
            Burst(v.Rear.X, v.Rear.Y - v.Car.Radius, 1, Data.Region == 0 ? 0xfab570u : 0xc1edeeu);
        for (int k = 0; k < Dust.Length; k++)
        {
            ref var p = ref Dust[k];
            if (p.Life <= 0) continue;
            p.X += Step * p.U;
            p.Y += Step * p.V;
            p.V -= Step * 6;
            p.Life -= Step;
        }
        int start = Max(0, (int)(v.X / 32) - 1) * 6;
        for (int i = start; i < start + 18; i++)
        {
            double x = Road.CoinX(i);
            if (Abs(x - v.X) > 1.8 || Collected.Contains(i)) continue;
            double y = Road.CoinY(i);
            if (Abs(y - v.Y) > 1.6) continue;
            Collected.Add(i);
            Data.Coins++;
            Earned++;
            Sound?.Invoke(Cue.Coin);
            Burst(x, y, 7, 0xffde35);
        }
        double can = Road.FuelX(NextFuel);
        if (Abs(can - v.X) < 1.85 && Abs(Road.Height(can) + 1 - v.Y) < 1.9)
        {
            Fuel = v.Capacity;
            Sound?.Invoke(Cue.Fuel);
            Message("Tank full");
            Save?.Invoke();
            NextFuel++;
        }
        else if (v.X > can + 3) NextFuel++;
        if (Fuel <= 0) dry += Step;
        else dry = 0;
        if (v.Wrecked(Road) || dry > 4 || (dry > .5 && Abs(v.Vx) < .35))
        {
            Mode = Screen.Results;
            Result = v.Wrecked(Road) ? "Rolled over" : "Out of fuel";
            Sound?.Invoke(Result == "Rolled over" ? Cue.Crash : Cue.Empty);
            Save?.Invoke();
        }
    }
    void Burst(double x, double y, int count, uint color)
    {
        while (count-- > 0)
        {
            Dust[head++ % Dust.Length] = new() { X = x, Y = y, U = rng.NextDouble() * 6 - 4, V = rng.NextDouble() * 4, Life = .3 + rng.NextDouble() * .5, Color = color };
        }
    }
}
