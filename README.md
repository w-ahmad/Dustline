# Dustline

An endless side-view rally for Windows x64. Cross the mesas at sunset, climb through Pine Pass and drive on ice under the aurora. Collect coins to tune your suspension, improve grip and unlock the rest of the garage.

![Dustline garage](docs/garage.png)

## Play

Download **Dustline-x64** from a successful [Windows workflow run](https://github.com/w-ahmad/Game/actions/workflows/windows.yml). Extract the entire ZIP into a writable folder and run **Dustline.exe**. Keep its libraries and resources together. The build is unsigned and includes .NET and the Windows App SDK runtime. Use Windows 11 22H2 or newer on an x64 PC with current graphics drivers. If the system lacks the Visual C++ runtime, install Microsoft's [x64 redistributable](https://aka.ms/vs/17/release/vc_redist.x64.exe).

Dustline opens in a resizable window. Press **F11** at any time to enter fullscreen or return to the previous window. Use **Quit** in the garage or press **Alt+F4** to exit. To return to the garage while driving, pause and select **Garage**.

Start with the Kestrel on Mesa Run. Ease off the gas just before a crest. In the air, tap the brake to lower the nose or gas to raise it. Try to match the slope before landing. A roof impact ends the run. Fuel cans refill the tank and the HUD shows the distance to the next one. If you run dry, you can still coast to a nearby can.

| Action | Keyboard | Gamepad | Touch or mouse |
|---|---|---|---|
| Accelerate / pitch up | D or Right | Right trigger | Hold Gas |
| Brake / reverse / pitch down | A or Left | Left trigger | Hold Brake |
| Navigate menu | Up / Down | D-pad up / down | Tap a tile |
| Cycle vehicle, or route when highlighted | Left / Right | D-pad left / right | Tap vehicle or trail |
| Activate highlighted item, or default action | Enter or Space | A | Tap button |
| Pause / resume, return from results | Escape | Menu or B | Pause, Resume or Garage |
| Toggle audio | M | Select Sound in garage | Sound in garage |

The Nomad has the biggest tank and most grip. The lighter Viper accelerates quickly and needs a careful throttle hand. Each vehicle has separate motor, tire, damper and tank upgrades with five levels each. Coins, purchases, selection, sound and best distance per trail are saved in `%LOCALAPPDATA%\Dustline\driver.json`. The game writes a replacement file on menu actions, fuel collection, run end and normal exit. A missing or unreadable save starts a fresh profile. Back up the file before resetting it.

![Kestrel on a downhill section](docs/mesa.png)

## Build from source

Install the **.NET 10 x64 SDK** on Windows. For IDE development use Visual Studio 2026 with the WinUI tools and Windows 11 SDK. Open `Dustline.slnx` or run these commands in PowerShell at the repository root.

```powershell
dotnet run --project Tests -c Release
dotnet run --project Desktop -c Release
dotnet publish Desktop/Dustline.csproj -c Release -r win-x64 -o out
.\out\Dustline.exe
```

NuGet restores the pinned Windows App SDK, Win2D and ComputeSharp packages. The desktop release is an unpackaged, self-contained application. Windows is required for the shader compiler, application manifest and resource generation. Native AOT is verified for the core through the test executable. The shipping WinUI executable uses the standard .NET runtime. Native AOT publishing of the WinUI host has not been validated.

## Verification

The test executable needs only .NET 10 and exits with a nonzero code on failure. It covers controlled drives with all nine combinations, wheel contact and flight, continuous terrain, 60 vs 144 Hz simulation cadence, braking, pause, restart, fuel, collision, coins, upgrade limits, save validation and scene controls.

```sh
dotnet run --project Tests -c Release -- snapshots
dotnet publish Tests -r linux-x64 -c Release -p:PublishAot=true -o native
./native/Tests
```

The optional snapshots directory receives six SVG frames from the shared scene code. The PNG illustrations here were rasterized from those snapshots. Fonts and GPU-only effects can differ on Windows. The Linux AOT example requires Clang and zlib development headers.

The Windows workflow builds, publishes and launches the game with `--smoke`. It presents 180 frames, checks resizing and two fullscreen round trips using simulated F11 input, switches through every environment and records aurora initialization. The test uses a temporary in-memory profile. It writes a completion marker and two raw BGRA frames in the working directory. The workflow converts the frames to JPEG for the **Win2D-frames** artifact. A normal launch skips capture and uses the real profile.

The target is 60–144 FPS depending on the display and GPU. CI verifies startup and frame presentation. It does not establish sustained frame rates on physical integrated GPUs. Check frame pacing, DPI transitions, audio playback, controller triggers, multitouch and resume behavior on target hardware.

## Implementation

- **Core/World.cs** computes terrain at any coordinate from smooth seeded segments and harmonics. The same height function drives rendering and contacts. A fixed 240 Hz solver integrates chassis translation and rotation, tire angular speed, load-limited slip forces, spring compression, damping, gravity and air control. Suspension is a compliant contact model with simplified wheel mass.
- **Core/Game.cs** handles progression, a bounded particle pool, fuel, pickups, camera tracking and screen transitions. **Profile.cs** uses source-generated JSON metadata.
- **Core/Scene.cs**, **VehicleArt.cs** and **Menu.cs** draw the world, vehicles and interface through a shared vector drawing API. The viewport uses a 1280 × 720 design space with aspect-preserving scaling.
- **Desktop** hosts a Win2D swap chain in WinUI 3. It caches geometry for repeated scenery, fonts and gradients. A ComputeSharp kernel synthesizes the polar light texture on first use, then Win2D animates it. A device without a working compute path retains the night sky. A separate PCM mixer synthesizes engine and event sounds.
- **Tests** provides a deterministic driving harness and SVG drawing backend.

All vehicle artwork, scenery, UI shapes and synthesized audio are original to this project. Fonts come from the operating system. No external game art, sound packs or traditional game engine are bundled. Third-party dependencies retain their respective licenses.
