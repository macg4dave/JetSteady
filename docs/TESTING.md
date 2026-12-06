# Testing

## Automated

```powershell
dotnet build JetSteady.sln -c Release
dotnet test --solution JetSteady.sln -c Release --no-build
```

| Tests | Needs the game | What they show |
|---|---|---|
| `WindCompensationTests` | no | The rule: limits, no over-correction, stronger wind never pushes less. |
| `PackageTests` | no | `About.xml` matches the code; text and images fit the Workshop limits. |
| `GameRuntimeTests` | yes | The built mod, loaded through `OnLoaded`, patches the real `Human.PhysicsUpdate` inside the game's own Mono runtime. Checks the velocity after a step with and without the mod, for every movement mode, the settings, the stabiliser switch, propellant, a suit-worn jetpack and other players. |

`GameRuntimeTests` replaces Unity's native functions with stubs and sets the wind directly. It does **not** cover PhysX, the atmosphere simulation, jetpack input, networking, LaunchPad's loader or how flying feels. GitHub's hosted runners have no game, so it is skipped there: a green CI run says nothing about game compatibility.

**Last run:** 6 December 2026, game 0.2.6429.27802: 15 passed. Without the game: 14 passed, 1 skipped. Six deliberate faults (no restore, affecting other players, ignoring the stabiliser switch, scaling by height efficiency, a wrong field name, over-correction) each made the suite fail.

## In game

Fill in the result when you run a check. Turn on **Debug Logging** to see the wind and the correction in `BepInEx\LogOutput.log`.

| # | Check | Expected | Result |
|---|---|---|---|
| 1 | Start the game with the mod installed. | The log says `JetSteady 1.0.0 loaded.` and has no JetSteady errors. The settings panel shows tick boxes for Enabled and Debug Logging, and a four-option drop-down for Stabilisation Strength. | partly: the 6 December 2026 log shows 0.1.0 loading under LaunchPad 1.3.0 with no JetSteady errors; settings panel not recorded |
| 2 | In a suit, hover in a room with a small pressure difference (a vent running, or a door just opened). Switch **Enabled** off and on. | Clearly less drift with the mod on. | not run |
| 3 | Repeat 2 while flying slowly sideways and while building. | You go where you steer. | not run |
| 4 | Repeat 2 at minimum, default and maximum jetpack thrust. | Steadier with more thrust. | not run |
| 5 | Repeat 2 with the basic, space and hard jetpacks, then without a suit. | Same behaviour. | not run |
| 6 | Switch the jetpack's stabiliser off, then run out of propellant. | Normal game drift in both cases. | not run |
| 7 | Breach a room at about 100 kPa into a near-vacuum while hovering next to the hole. | You are still thrown, even at maximum thrust. | not run |
| 8 | Fly in still air, and compare top speed and propellant use with the mod off. | No difference. | not run |
| 9 | Walk, climb a ladder and sit down near moving air. | Same as the normal game. | not run |
| 10 | Fly in a storm, in low and high gravity, and in zero gravity. | Less drift, no jitter. | not run |
| 11 | Join a server without the mod. Have another player watch you hover, and watch them. | You are steady on both screens with no snapping back. They drift as normal. | not run |
| 12 | Repeat 2 with Wind Vs Gravity, then with Fuel Jetpack. | No errors, still steady. | not run |
