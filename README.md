# JetSteady

![JetSteady](src/JetSteady/About/Preview.png)

A Stationeers mod that stops small pressure differences from pushing you around while you fly with a jetpack.

Your jetpack uses its own thrust to push back against moving air. Light draughts are cancelled. Strong ones are weakened, and a serious decompression will still throw you.

- **More thrust makes you steadier.** Turn it up on the jetpack when you need to hold still. It uses more propellant, as it always has.
- It works while you are flying with the jetpack's **stabiliser** switched on (it is on by default) and there is propellant left.
- Flying speed, thrust, controls and fuel use are unchanged, and so is walking.
- Storm winds count as moving air too.
- It has no effect on the turbine jetpack.

> JetSteady 0.1.0 is a test version. It has passed automated checks against the game's code (0.2.6429.27802), but has not been tested in the game yet.

## Installation

1. Install BepInEx 5 and StationeersLaunchPad by following the [StationeersLaunchPad installation guide](https://github.com/StationeersLaunchPad/StationeersLaunchPad#installation).
2. Download `JetSteady-0.1.0.zip` from the [Releases page](https://github.com/macg4dave/JetSteady/releases).
3. Put the `JetSteady` folder from the zip into your Stationeers `mods` folder:
   - **Windows:** `%USERPROFILE%\Documents\My Games\Stationeers\mods`
   - **Linux / Steam Deck:** `~/.local/share/Steam/steamapps/compatdata/544550/pfx/drive_c/users/steamuser/Documents/My Games/Stationeers/mods`
4. Start the game. On the loading screen, click the **LaunchPad** box and check that **JetSteady** is ticked.

You should end up with `mods\JetSteady\JetSteady.dll` and `mods\JetSteady\About\`. Putting the DLL in `BepInEx\plugins` will not work.

To uninstall, delete the `JetSteady` folder. Nothing is stored in your saves.

## Settings

Settings are in **main menu > Workshop > JetSteady > Mod Configuration**, or in the LaunchPad window while the game is loading. Changes apply straight away.

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | On | Tick box. Turns the mod on or off. |
| Stabilisation Strength | Strong (75%) | Drop-down list: Light (25%), Medium (50%), Strong (75%) or Maximum (100%). How much of the jetpack's thrust is used to hold you steady. |
| Debug Logging | Off | Tick box. Writes the wind and the correction to the log once a second, for bug reports. |

## Multiplayer and other mods

Each player who wants JetSteady installs it. The server does not need it, and other players are not affected. This comes from reading the game's code and has not been tested in a multiplayer game yet.

JetSteady should work alongside Wind Vs Gravity and Fuel Jetpack, which change different parts of the game. With Wind Vs Gravity, the two reductions add up.

## Problems

Search `BepInEx\LogOutput.log` in the game folder for **JetSteady**. If a game update breaks the mod, it says so there and leaves the game as normal. Report bugs on [GitHub](https://github.com/macg4dave/JetSteady/issues) with that log attached.

## Contributing

You need the .NET 10 SDK and a Stationeers install with BepInEx. Copy `Stationeers.User.props.example` to `Stationeers.User.props`, set your game folder, then run:

```powershell
dotnet build JetSteady.sln -c Release
dotnet test --solution JetSteady.sln -c Release --no-build
```

The build writes the player download to `artifacts\`. Add `-p:DeployToGame=true` to copy the mod into your own `mods` folder. [AGENTS.md](AGENTS.md) explains how the mod works, and [docs/TESTING.md](docs/TESTING.md) lists what has and has not been tested.

Released under the [MIT licence](LICENSE). Stationeers is developed by RocketWerkz; JetSteady is an independent community mod.
