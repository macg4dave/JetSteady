using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using Assets.Scripts;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Entities;
using Assets.Scripts.Objects.Items;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JetSteady
{
    /// <summary>
    /// Reduces the wind the local player's body feels while their jetpack is stabilising.
    ///
    /// DynamicThing.OnThreadUpdate (worker thread) stores the local wind in _atmosphericVelocity, and
    /// DynamicThing.PhysicsUpdate (main thread) pulls the body's velocity towards it. The patch lowers
    /// the stored value just for the player's own PhysicsUpdate call and puts it back afterwards, so
    /// the atmosphere, other objects and jetpack controls are untouched and nothing accumulates when
    /// several physics steps run between worker updates.
    /// </summary>
    internal static class PlayerWindPatch
    {
        private static AccessTools.FieldRef<DynamicThing, Vector3> _wind;
        private static JetSteadyConfig _config;
        private static ManualLogSource _log;
        private static bool _failed;
        private static float _nextDebugLog;

        /// <summary>Applies the patch. Throws, leaving the game unmodified, if the game no longer matches.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Install(JetSteadyConfig config, ManualLogSource log)
        {
            _config = config;
            _log = log;
            _wind = AccessTools.FieldRefAccess<DynamicThing, Vector3>("_atmosphericVelocity");

            new Harmony(PluginInfo.ModId).Patch(
                AccessTools.DeclaredMethod(typeof(Human), nameof(Human.PhysicsUpdate)),
                prefix: new HarmonyMethod(typeof(PlayerWindPatch), nameof(Prefix)),
                postfix: new HarmonyMethod(typeof(PlayerWindPatch), nameof(Postfix)));
        }

        private static void Prefix(Human __instance, out Vector3? __state)
        {
            __state = null;
            if (_failed)
            {
                return;
            }

            try
            {
                ReduceWind(__instance, ref __state);
            }
            catch (Exception ex)
            {
                // This runs inside the game's physics loop: stop after one error instead of breaking it.
                _failed = true;
                _log.LogError("Stabilisation switched off until the game is restarted. " + ex);
            }
        }

        private static void Postfix(Human __instance, Vector3? __state)
        {
            if (__state.HasValue)
            {
                _wind(__instance) = __state.Value;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReduceWind(Human human, ref Vector3? original)
        {
            if (!_config.Enabled.Value || !human.IsLocalPlayer || !TryGetStabilisingJetpack(human, out Jetpack jetpack))
            {
                return;
            }

            // Not scaled by Jetpack.GetHeightEfficiency(): the game only calculates that for a jetpack in
            // the player's own back slot, so it can stay 0 for one worn on a suit.
            Vector3 wind = _wind(human);
            float jetAcceleration = jetpack.JetPackPower * jetpack.OutputSetting / human.RigidBody.mass;
            float remaining = WindCompensation.RemainingWind(wind.magnitude, jetAcceleration, _config.StrengthFraction);
            if (remaining >= 1f)
            {
                return;
            }

            original = wind;
            _wind(human) = wind * remaining;

            if (_config.DebugLogging.Value && Time.unscaledTime >= _nextDebugLog)
            {
                _nextDebugLog = Time.unscaledTime + 1f;
                _log.LogInfo(string.Format(CultureInfo.InvariantCulture,
                    "{0}: wind {1:0.00} m/s reduced to {2:0.00} m/s, jet {3:0.00} m/s2, player speed {4:0.00} m/s",
                    jetpack.PrefabName, wind.magnitude, wind.magnitude * remaining, jetAcceleration, human.RigidBody.velocity.magnitude));
            }
        }

        /// <summary>Flying, with the game's own stabiliser switch on and propellant or power available.</summary>
        private static bool TryGetStabilisingJetpack(Human human, out Jetpack jetpack)
        {
            jetpack = null;
            MovementController movement = human.MovementController;
            return movement != null
                && movement.enabled
                && (movement.ControlMode == MovementController.Mode.Jetpack
                    || movement.ControlMode == MovementController.Mode.JetpackGravity)
                && human.TryGetJetpack(out jetpack)
                && jetpack.OnOff
                && jetpack.HasPropellent;
        }
    }
}
