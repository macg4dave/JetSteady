using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace JetSteady
{
    /// <summary>
    /// StationeersLaunchPad Default Entrypoint: LaunchPad adds this component and calls OnLoaded.
    /// Deliberately not a BaseUnityPlugin, which LaunchPad would load a second time, and free of
    /// Stationeers types, so a game update cannot stop this class from loading and reporting the problem.
    /// </summary>
    public sealed class JetSteadyMod : MonoBehaviour
    {
        private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource(PluginInfo.Name);

        public void OnLoaded(ConfigFile config)
        {
            try
            {
                PlayerWindPatch.Install(new JetSteadyConfig(config), Log);
                Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
            }
            catch (Exception ex)
            {
                Log.LogError("Could not start; the game is unmodified. A game update may have changed player physics. " + ex);
            }
        }
    }
}
