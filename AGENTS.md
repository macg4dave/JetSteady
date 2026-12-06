# AGENTS.md: guidance for AI and human contributors

## Scope

JetSteady reduces the wind felt by the **local player's body** while they fly with a stabilising jetpack. It must not change the atmosphere simulation, jetpack thrust, speed, fuel or controls, other players, or objects. Keep it to one small patch. Add no dependencies without a real need.

## How it works

| File | Role |
|---|---|
| `JetSteadyMod` | StationeersLaunchPad Default Entrypoint (`OnLoaded(ConfigFile)`). No Stationeers types, and never a `BaseUnityPlugin`, which LaunchPad would load a second time. |
| `JetSteadyConfig` | Settings, read live. LaunchPad draws a `bool` as a tick box and the `StabilisationStrength` enum as a drop-down. |
| `PlayerWindPatch` | Harmony prefix and postfix on `Human.PhysicsUpdate`. Lowers `_atmosphericVelocity` for that one call, then restores it. |
| `WindCompensation` | The rule, free of game types: `remaining = 1 - thrust * strength / push`, at least 0. |

`push` is `0.5 * wind` and `thrust` is `JetPackPower * OutputSetting / mass`, both in m/s². The correction is therefore limited by what the jetpack could really do, and large decompressions exceed it.

## Verified game facts (0.2.6429.27802)

From the decompiled `Assembly-CSharp.dll` and from prefab data (`tools/dump_flight_data.py`). Check them again after a game update.

**Wind**

1. `Atmosphere.MixInWorld` (atmosphere thread, server only) builds `Atmosphere.Direction` from pressure differences between neighbouring cells. It is sent to clients. Differences with the outside atmosphere are not log-damped, so breaches are far stronger than draughts between rooms.
2. `DynamicThing.OnThreadUpdate` (worker thread) computes
   `_atmosphericVelocity = (Direction * scale + towardsCellCentre) * pressureFactor`, plus the storm wind (up to 15 m/s) outside rooms. `pressureFactor` is pressure / 90 kPa, at most 1, and halved in rooms.
3. `DynamicThing.PhysicsUpdate` (main thread, every 0.02 s) sets
   `velocity = Lerp(velocity, _atmosphericVelocity, fixedDeltaTime * 0.5)` if the wind is above 0.1 m/s.

**Jetpack**

- `MovementController` pushes with `JetPackPower * OutputSetting` (no `OutputSetting` in zero gravity). Player mass is 1, drag is 0. `OutputSetting` is 0.1 to 2, default 0.5.
- `JetPackPower` is 7.5 on the basic, space and hard packs, and 0 on `ItemJetpackTurbine`. With no thrust to use, the mod does nothing for the turbine pack.
- The vanilla stabiliser (`StabilizeJetpack`) only brakes while no movement key is held, so wind is unopposed during any input.
- `MovementController.PhysicsUpdate` calls `CalculateHeightEfficiency` only for a jetpack in `Human.BackpackSlot`. With a suit on, the jetpack is in the suit's `BackSlot`, so its height efficiency can stay at 0, which would also zero the vanilla stabiliser's braking. This is read from the code, not confirmed in game. **Never scale by `GetHeightEfficiency()`.**

**Multiplayer.** The owning client simulates its own body and sends the position to the server (`OwnerMessage`, `BuildOwnerUpdate`). `ProcessPhysicsUpdate` ignores incoming positions for a body you control. The mod is therefore client-side and acts only when `IsLocalPlayer`.

## Decisions

- **Not `AtmosphereDampeningScale`.** It is a real per-object multiplier (the player's is already 0.5), but it is applied on the worker thread, counts twice in the towards-centre term, ignores storms, and would have to be reset whenever flight stops. Wind Vs Gravity also writes to it. Working on the final wind value composes with that mod.
- **Only the wind is reduced.** The lerp's drag is kept, because it helps the player to stop.
- **Requires the vanilla stabiliser switch**, which gives players an in-game toggle without a new key.
- **Errors inside the patch switch it off** for the session, because it runs in the game's physics loop.
- **Worker-thread overlap is accepted.** If the worker writes a new wind during the call, one step uses a slightly stale value until the next worker update.

## Conventions

- C# 9, `netstandard2.1`, built against the game's own assemblies. Warnings are errors.
- Never commit game binaries or decompiled code. Decompile outside the repository.
- Do not reference `StationeersLaunchPad.dll`; it is not a stable API.
- The version is in `JetSteady.csproj`, `PluginInfo.cs` and `About.xml`. The Release build and the tests check that they match.
- Follow [docs/TESTING.md](docs/TESTING.md). Do not describe behaviour as tested in game unless someone has done it and recorded the result.
- Do not publish to the Workshop or deploy to someone's game without their approval.
