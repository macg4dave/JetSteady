using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace JetSteady
{
    /// <summary>Settings. All are read live, so changes apply without a restart.</summary>
    /// <remarks>The KeyValuePair tags are StationeersLaunchPad settings-panel hints; BepInEx ignores them.</remarks>
    internal sealed class JetSteadyConfig
    {
        internal const string Section = "JetSteady";

        public JetSteadyConfig(ConfigFile file)
        {
            Enabled = file.Bind(Section, "Enabled", true, new ConfigDescription(
                "Turns the mod on or off. Off means normal game behaviour.",
                null, Hints(0, "Enabled")));

            Strength = file.Bind(Section, "Strength", StabilisationStrength.Strong, new ConfigDescription(
                "How much of the jetpack's thrust is used to hold you steady against moving air. " +
                "Raising the thrust on the jetpack itself also makes it steadier.",
                null, Hints(1, "Stabilisation Strength")));

            DebugLogging = file.Bind(Section, "DebugLogging", false, new ConfigDescription(
                "Writes the wind and the correction to the log once a second while flying in moving air.",
                null, Hints(2, "Debug Logging")));
        }

        public ConfigEntry<bool> Enabled { get; }

        public ConfigEntry<StabilisationStrength> Strength { get; }

        /// <summary>0 to 1. A number typed into the .cfg by hand (such as 60) is accepted and limited to 0-100.</summary>
        public float StrengthFraction => Mathf.Clamp((int)Strength.Value, 0, 100) / 100f;

        public ConfigEntry<bool> DebugLogging { get; }

        private static object[] Hints(int order, string displayName) => new object[]
        {
            new KeyValuePair<string, int>("Order", order),
            new KeyValuePair<string, string>("DisplayName", displayName),
        };
    }
}
