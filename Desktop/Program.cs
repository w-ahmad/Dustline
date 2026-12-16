using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;
using System.Numerics;
using Windows.Gaming.Input;
using Windows.System;
using Windows.UI.Core;
using static Dustline.ActionId;

namespace Dustline;

static class Program
{
    [STAThread]
    static void Main()
    {
        if (Environment.GetCommandLineArgs().Contains("--smoke"))
            AppDomain.CurrentDomain.UnhandledException += (_, e) => File.WriteAllText("smoke-error.txt", e.ExceptionObject.ToString());
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(initialization =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()));
            _ = new RallyApp();
        });
    }
}

sealed partial class RallyApp : Application
{
    RallyWindow? window;
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (Environment.GetCommandLineArgs().Contains("--smoke"))
            UnhandledException += (_, e) => File.WriteAllText("smoke-xaml.txt", e.Exception.ToString());
        window = new RallyWindow();
        window.Activate();
    }
}

sealed partial class RallyWindow : Window
{
    readonly bool smoke = Environment.GetCommandLineArgs().Contains("--smoke");
    int presented;
    readonly CanvasSwapChainPanel surface = new();
    readonly Game game;
    readonly AudioMixer audio = new();
    readonly Stopwatch timer = Stopwatch.StartNew();
    readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dustline", "driver.json");
    readonly Dictionary<uint, ActionId> fingers = [];
    readonly HashSet<VirtualKey> previous = [];
    GamepadButtons lastPad;
    CanvasSwapChain? chain;
    CanvasDevice? device;
    WinInk? ink;
    Scene? scene;
    bool active = true;
    float scale = 1, left, top;
    double last;
    int focus = -1;

    public RallyWindow()
    {
        Title = "Dustline   /   Overland Rally";
        Content = surface;
        game = new(smoke ? new Profile() : Profile.Load(path));
        game.Save += SaveProgress;
        game.Sound += cue => { if (!game.Data.Muted) audio.Play(cue); };
        surface.PointerPressed += Pressed;
        surface.PointerMoved += (_, e) =>
        {
            if (scene == null) return;
            focus = -1;
            scene.Hover = Hit(e);
        };
        surface.PointerReleased += Release;
        surface.PointerCanceled += Release;
        surface.PointerCaptureLost += Release;
        Activated += (_, e) =>
        {
            active = e.WindowActivationState != WindowActivationState.Deactivated;
            if (!active && !smoke)
            {
                fingers.Clear();
                audio.Engine = 0;
                if (game.Mode == Screen.Drive) Select(Pause);
            }
            last = timer.Elapsed.TotalSeconds;
        };
        Closed += (_, _) =>
        {
            CompositionTarget.Rendering -= Render;
            SaveProgress();
            ResetGraphics();
            audio.Dispose();
        };
        CompositionTarget.Rendering += Render;
    }
    void SaveProgress()
    {
        if (!smoke && !game.Data.Save(path)) game.Message("Save unavailable");
    }
    void ResetGraphics()
    {
        surface.SwapChain = null;
        chain?.Dispose();
        chain = null;
        ink?.Dispose();
        ink = null;
        device = null;
    }
    ActionId? Hit(PointerRoutedEventArgs e)
    {
        var pt = e.GetCurrentPoint(surface).Position;
        if (scene != null)
            foreach (var button in scene.Buttons)
                if (button.Contains((pt.X - left) / scale, (pt.Y - top) / scale)) return button.Id;
        return null;
    }
    void Release(object sender, PointerRoutedEventArgs e) => fingers.Remove(e.Pointer.PointerId);
    void Pressed(object sender, PointerRoutedEventArgs e)
    {
        if (Hit(e) is not ActionId id) return;
        if (id is Gas or Brake)
        {
            surface.CapturePointer(e.Pointer);
            fingers[e.Pointer.PointerId] = id;
        }
        else Select(id);
    }
    void Select(ActionId id, int direction = 1)
    {
        if (id == Quit)
        {
            DispatcherQueue.TryEnqueue(() => Close());
            return;
        }
        game.Choose(id, direction);
        focus = -1;
        if (scene != null) scene.Hover = null;
        fingers.Clear();
    }
    static bool Down(VirtualKey key) =>
        (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key) & CoreVirtualKeyStates.Down) != 0;

    bool Edge(VirtualKey key) => Edge(key, Down(key));

    bool Edge(VirtualKey key, bool down)
    {
        if (down) return previous.Add(key);
        previous.Remove(key);
        return false;
    }

    double Controls()
    {
        var pads = Gamepad.Gamepads;
        var pad = pads.Count == 0 ? default : pads[0].GetCurrentReading();
        var pressed = pad.Buttons & ~lastPad;
        lastPad = pad.Buttons;
        bool Has(GamepadButtons key) => (pressed & key) != 0;
        bool back = Edge(VirtualKey.Escape) | Has(GamepadButtons.B) | Has(GamepadButtons.Menu);
        bool enter = Edge(VirtualKey.Enter) | Edge(VirtualKey.Space) | Has(GamepadButtons.A);
        bool prev = Edge(VirtualKey.Up) | Has(GamepadButtons.DPadUp);
        bool next = Edge(VirtualKey.Down) | Has(GamepadButtons.DPadDown);
        bool less = Edge(VirtualKey.Left) | Has(GamepadButtons.DPadLeft);
        bool more = Edge(VirtualKey.Right) | Has(GamepadButtons.DPadRight);
        if (Edge(VirtualKey.M)) Select(Mute);
        if (back && game.Mode != Screen.Garage)
            Select(game.Mode == Screen.Results ? Garage : Pause);
        else if (game.Mode != Screen.Drive && scene is not null && scene.Buttons.Count > 0)
        {
            var list = scene.Buttons;
            int count = list.Count;
            if (focus >= count) focus = -1;
            if (prev || next)
            {
                focus = focus < 0 ? (prev ? count - 1 : 0) : (focus + count + (prev ? -1 : 1)) % count;
                scene.Hover = list[focus].Id;
            }
            if ((less || more) && game.Mode == Screen.Garage)
                Select(focus >= 0 && list[focus].Id == Route ? Route : Car, less ? -1 : 1);
            else if (enter)
                Select(focus >= 0 ? list[focus].Id : game.Mode == Screen.Garage ? Start : game.Mode == Screen.Pause ? Pause : Retry);
        }
        double gas = Down(VirtualKey.Right) || Down(VirtualKey.D) || fingers.ContainsValue(Gas) ? 1 : pad.RightTrigger;
        double brake = Down(VirtualKey.Left) || Down(VirtualKey.A) || fingers.ContainsValue(Brake) ? 1 : pad.LeftTrigger;
        return gas - brake;
    }

    // The default presenter retains the user's normal bounds and maximize state.
    void UpdateWindowMode(bool f11Down)
    {
        if (!Edge(VirtualKey.F11, f11Down)) return;
        AppWindow.SetPresenter(AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen
            ? AppWindowPresenterKind.Default
            : AppWindowPresenterKind.FullScreen);
    }

    Windows.Graphics.PointInt32 smokePosition;
    Windows.Graphics.SizeInt32 smokeSize;

    void CheckWindowMode()
    {
        switch (presented)
        {
            case 0:
                if (AppWindow.Presenter is not OverlappedPresenter { IsResizable: true })
                    throw new InvalidOperationException("Expected a resizable window at launch");
                AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(40, 50, 880, 540));
                break;
            case 10:
                smokePosition = AppWindow.Position;
                smokeSize = AppWindow.Size;
                if (smokeSize.Width != 880 || smokeSize.Height != 540)
                    throw new InvalidOperationException("Window resize failed");
                break;
            case 50:
            case 130:
                if (AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen)
                    throw new InvalidOperationException("Expected fullscreen after F11");
                break;
            case 90:
            case 170:
                if (AppWindow.Presenter is not OverlappedPresenter { IsResizable: true }
                    || !AppWindow.Size.Equals(smokeSize) || !AppWindow.Position.Equals(smokePosition))
                    throw new InvalidOperationException("F11 did not restore the original window");
                break;
        }
        // Hold each simulated keypress across several frames to catch repeated toggles.
        UpdateWindowMode(presented % 40 is >= 20 and < 25);
    }

    void Render(object? sender, object args)
    {
        if ((!active && !smoke) || surface.XamlRoot == null) return;
        if (smoke) CheckWindowMode();
        else UpdateWindowMode(Down(VirtualKey.F11));
        float w = (float)surface.ActualWidth, h = (float)surface.ActualHeight;
        if (w < 2 || h < 2) return;
        double now = timer.Elapsed.TotalSeconds;
        double dt = now - last;
        last = now;
        try
        {
            float dpi = (float)(96 * surface.XamlRoot.RasterizationScale);
            if (chain == null)
            {
                device = CanvasDevice.GetSharedDevice();
                ink = new WinInk(device);
                scene = new(game, ink);
                chain = new CanvasSwapChain(device, w, h, dpi);
                surface.SwapChain = chain;
            }
            else if (Math.Abs(chain.Size.Width - w) > 1 || Math.Abs(chain.Size.Height - h) > 1 || chain.Dpi != dpi)
                chain.ResizeBuffers(w, h, dpi);
            scale = Math.Min(w / 1280, h / 720);
            left = (w - scale * 1280) / 2;
            top = (h - scale * 720) / 2;
            Screen before = game.Mode;
            if (smoke)
            {
                if (presented == 2) Select(Start);
                if (presented == 80) { Select(Garage); Select(Route); Select(Start); }
                if (presented == 120) { Select(Garage); Select(Route); Select(Start); }
                game.Advance(1d / 60, 1);
            }
            else game.Advance(dt, Controls());
            if (game.Mode != before) { focus = -1; scene!.Hover = null; fingers.Clear(); }
            audio.Engine = game.Mode != Screen.Drive || game.Data.Muted ? 0 :
                (float)(36 + Math.Abs(game.Truck.Rear.Speed) * 1.7 + Math.Abs(game.Pedal) * 15);
            using (var frame = chain.CreateDrawingSession(Microsoft.UI.Colors.Black))
            {
                frame.Transform = Matrix3x2.CreateScale(scale) * Matrix3x2.CreateTranslation(left, top);
                using var clip = frame.CreateLayer(1, new Windows.Foundation.Rect(0, 0, 1280, 720));
                ink!.Frame = frame;
                scene!.Draw();
            }
            chain.Present(0);
            if (smoke && presented is 1 or 179)
            {
                using var capture = new CanvasRenderTarget(device, 640, 360, 96);
                using (var session = capture.CreateDrawingSession())
                {
                    session.Transform = Matrix3x2.CreateScale(.5f);
                    ink.Frame = session;
                    scene!.Draw();
                }
                File.WriteAllBytes($"frame-{presented}.bgra", capture.GetPixelBytes());
            }
            if (smoke && ++presented == 180)
            {
                File.WriteAllText("dustline-smoke.txt", $"Presented {presented} frames, resize and two F11 round trips passed, presenter={AppWindow.Presenter.Kind}, aurora={ink.HazeAvailable}");
                DispatcherQueue.TryEnqueue(() => Close());
            }
        }
        catch (Exception e) when (device?.IsDeviceLost(e.HResult) == true)
        {
            device.RaiseDeviceLost();
            ResetGraphics();
        }
    }
}
