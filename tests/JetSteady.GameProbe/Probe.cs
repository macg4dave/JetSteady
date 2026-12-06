using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using Assets.Scripts;
using Assets.Scripts.Atmospherics;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Clothing.Suits;
using Assets.Scripts.Objects.Entities;
using Assets.Scripts.Objects.Items;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Mode = Assets.Scripts.MovementController.Mode;

namespace JetSteady.GameProbe
{
    /// <summary>A jetpack whose switch and fuel state can be set directly; everything else is the game's.</summary>
    public sealed class TestJetpack : Jetpack
    {
        public bool On = true;
        public bool Fuelled = true;

        public override bool OnOff { get => On; set => On = value; }

        public override bool HasPropellent => Fuelled;
    }

    /// <summary>
    /// Steps the game's real Human.PhysicsUpdate on one hand-built player, before and after loading the
    /// mod through its real entry point, and compares the resulting velocity with the expected value.
    /// </summary>
    public static class Probe
    {
        private const float StepLerp = 0.02f * 0.5f; // the game's fixedDeltaTime * 0.5
        private static readonly StringBuilder Report = new StringBuilder();

        private static Human _human;
        private static Brain _brain;
        private static TestJetpack _jetpack;

        private static Mode ControlMode
        {
            set => Set(_human.MovementController, typeof(MovementController), "_controlMode", value);
        }

        private static float Output
        {
            set => Set(_jetpack, typeof(Jetpack), "_outputSetting", value);
        }

        /// <summary>Returns one "PASS ..." or "FAIL ..." line per check.</summary>
        public static string Run()
        {
            try
            {
                RunChecks();
            }
            catch (Exception ex)
            {
                Report.AppendLine("FAIL probe threw: " + ex.ToString().Replace('\n', ' '));
            }

            return Report.ToString();
        }

        private static void RunChecks()
        {
            StubWorldState();
            BuildPlayer();
            Expect("game without the mod applies the full wind", 20f, remaining: 1f);

            ConfigFile config = LoadMod();
            config.TryGetEntry("JetSteady", "Enabled", out ConfigEntry<bool> enabled);
            config.TryGetEntry("JetSteady", "Strength", out ConfigEntry<StabilisationStrength> strength);
            Check("defaults are enabled at 75%", enabled.Value && strength.Value == StabilisationStrength.Strong);

            // Default thrust: 7.5 * 0.5 * 75% = 2.8125 m/s2 against a push of 20 * 0.5 = 10 m/s2.
            Expect("default thrust reduces a 20 m/s wind", 20f, remaining: 1f - 0.28125f);
            Expect("a second step does not compound", 20f, remaining: 1f - 0.28125f);
            Expect("light wind is cancelled but normal drag is kept", 3f, remaining: 0f, startSpeed: 2f);

            Output = 2f;
            Expect("maximum thrust cancels a 20 m/s wind", 20f, remaining: 0f);
            Expect("a 200 m/s decompression still pushes", 200f, remaining: 1f - 0.1125f);

            foreach (StabilisationStrength option in Enum.GetValues(typeof(StabilisationStrength)))
            {
                strength.Value = option;
                Expect($"strength {option} applies immediately", 200f, remaining: 1f - 0.15f * (int)option / 100f);
            }

            strength.SetSerializedValue("Light");
            Check("option names are read from the config file", strength.Value == StabilisationStrength.Light);
            strength.SetSerializedValue("60");
            Expect("a hand-typed 60 is used as 60%", 200f, remaining: 1f - 0.09f);
            strength.SetSerializedValue("0");
            Expect("strength 0 is vanilla", 20f, remaining: 1f);
            strength.SetSerializedValue("1000");
            Expect("a hand-typed 1000 is limited to 100%", 200f, remaining: 1f - 0.15f);
            enabled.Value = false;
            Expect("disabled is vanilla", 20f, remaining: 1f);
            enabled.Value = true;

            _jetpack.On = false;
            Expect("jetpack stabiliser off is vanilla", 20f, remaining: 1f);
            _jetpack.On = true;
            _jetpack.Fuelled = false;
            Expect("no propellant is vanilla", 20f, remaining: 1f);
            _jetpack.Fuelled = true;
            _jetpack.JetPackPower = 0f;
            Expect("a jetpack with no thrust is vanilla", 20f, remaining: 1f);
            _jetpack.JetPackPower = 7.5f;

            foreach (Mode mode in Enum.GetValues(typeof(Mode)))
            {
                ControlMode = mode;
                bool flying = mode == Mode.Jetpack || mode == Mode.JetpackGravity;
                Expect($"movement mode {mode} is {(flying ? "stabilised" : "vanilla")}", 20f, remaining: flying ? 0f : 1f);
            }

            ControlMode = Mode.JetpackGravity;
            _brain.LocalControl = false;
            Expect("another player's body is vanilla", 20f, remaining: 1f);
            _brain.LocalControl = true;

            _human.BackpackSlot = SlotHolding(null);
            Expect("no jetpack is vanilla", 20f, remaining: 1f);

            // The game moves the back slot to the suit, and never calculates height efficiency there.
            NormalSuit suit = New<NormalSuit>();
            suit.Slots = Enumerable.Range(0, 10).Select(i => SlotHolding(i == 9 ? _jetpack : null)).ToList();
            _human.SuitSlot = SlotHolding(suit);
            Expect("a jetpack worn on a suit is stabilised", 20f, remaining: 0f);
        }

        private static void Expect(string name, float wind, float remaining, float startSpeed = 0f)
        {
            Vector3 windVector = new Vector3(0f, 0f, wind);
            Vector3 start = new Vector3(0f, 0f, startSpeed);
            Set(_human, typeof(DynamicThing), "_atmosphericVelocity", windVector);
            Set(_human, typeof(DynamicThing), "_atmosVelocityMagnitude", wind);
            FakeVelocity.SetValue(null, start);

            _human.PhysicsUpdate();

            Vector3 actual = (Vector3)FakeVelocity.GetValue(null);
            Vector3 expected = Vector3.Lerp(start, windVector * remaining, StepLerp);
            Check($"{name} (velocity {actual.z:0.0000}, expected {expected.z:0.0000})", (actual - expected).magnitude < 1e-5f);

            var windAfter = (Vector3)AccessTools.Field(typeof(DynamicThing), "_atmosphericVelocity").GetValue(_human);
            Check($"{name}: stored wind is put back", windAfter == windVector);
        }

        /// <summary>Static field that GameRuntimeTests adds behind Rigidbody.velocity.</summary>
        private static System.Reflection.FieldInfo FakeVelocity => typeof(Rigidbody).GetField("FakeVelocity");

        private static void BuildPlayer()
        {
            _brain = New<Brain>();
            _brain.LocalControl = true;
            _jetpack = New<TestJetpack>();
            _jetpack.On = _jetpack.Fuelled = true;
            _jetpack.JetPackPower = 7.5f;
            Output = 0.5f;

            Atmosphere atmosphere = New<Atmosphere>();
            atmosphere.Mode = AtmosphereHelper.AtmosphereMode.Global;

            _human = New<Human>();
            _human.OrganBrain = _brain;
            _human.RigidBody = New<Rigidbody>();
            _human.MovementController = New<MovementController>();
            _human.ThingTransform = New<Transform>();
            Set(_human, typeof(Entity), "characterRotationY", New<Transform>());
            _human.SuitSlot = SlotHolding(null);
            _human.BackpackSlot = SlotHolding(_jetpack);
            _human.WorldAtmosphere = atmosphere;
            _human.AtmosControl = true;
            Set(_human, typeof(DynamicThing), "_pressureVelocityScale", 1f);
            ControlMode = Mode.JetpackGravity;
        }

        private static ConfigFile LoadMod()
        {
            string path = Path.GetTempFileName();
            AccessTools.PropertySetter(typeof(BepInEx.Paths), "BepInExConfigPath").Invoke(null, new object[] { path });
            var config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            New<JetSteadyMod>().OnLoaded(config);
            File.Delete(path);

            Patches patches = Harmony.GetPatchInfo(AccessTools.DeclaredMethod(typeof(Human), "PhysicsUpdate"));
            Check("the mod patches Human.PhysicsUpdate", patches != null && patches.Prefixes.Count == 1 && patches.Postfixes.Count == 1);
            return config;
        }

        /// <summary>PhysicsUpdate also looks up gravity and lakes, which need a loaded world.</summary>
        private static void StubWorldState()
        {
            var harmony = new Harmony("jetsteady.probe");
            harmony.Patch(AccessTools.PropertyGetter(typeof(WorldManager), "WorldGravity"), new HarmonyMethod(typeof(Probe), nameof(NoGravity)));
            harmony.Patch(AccessTools.Method(typeof(GlobalAtmosphereLiquid), "IsUnderGlobalLiquid"), new HarmonyMethod(typeof(Probe), nameof(NoLiquid)));
        }

        private static bool NoGravity(ref float __result)
        {
            __result = 0f;
            return false;
        }

        private static bool NoLiquid(ref bool __result)
        {
            __result = false;
            return false;
        }

        private static Slot SlotHolding(DynamicThing occupant)
        {
            Slot slot = New<Slot>();
            Set(slot, typeof(Slot), "_dynamicThing", occupant);
            return slot;
        }

        /// <summary>Creates an object without its constructor, and marks Unity objects as alive.</summary>
        private static T New<T>() where T : class
        {
            var result = (T)FormatterServices.GetUninitializedObject(typeof(T));
            if (result is UnityEngine.Object)
            {
                Set(result, typeof(UnityEngine.Object), "m_CachedPtr", new IntPtr(1));
            }

            return result;
        }

        private static void Set(object target, Type declaringType, string field, object value) =>
            (AccessTools.DeclaredField(declaringType, field) ?? throw new MissingFieldException(declaringType.Name, field)).SetValue(target, value);

        private static void Check(string name, bool passed) => Report.AppendLine((passed ? "PASS " : "FAIL ") + name);
    }
}
