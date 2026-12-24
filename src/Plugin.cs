using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using SoD_UIExpansionLibrary;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NoHappyIdle
{
    [BepInPlugin("vision009crash.nohappyidle", "No Happy Idle", "1.0.1")]
    [BepInDependency("com.H8PPY.SoDUIExpansionLibrary", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ConfigEntry<bool> DisableHappy;
        internal static ConfigEntry<bool> DisableSad;
        internal static ConfigEntry<bool> DisableSleep;

        void Awake()
        {
            DisableHappy = Config.Bind("General", "DisableHappyIdle", true, "Stops your dragon from playing the happy animation when its happiness is full");
            DisableSad = Config.Bind("General", "DisableSadIdle", false, "Stops your dragon from playing the sad animation when its happiness is low");
            DisableSleep = Config.Bind("General", "DisableIdleSleep", false, "Stops your dragon from falling asleep when you stand still. You can still put it to bed");

            new Harmony("vision009crash.nohappyidle").PatchAll();
            if (Chainloader.PluginInfos.ContainsKey("com.H8PPY.SoDUIExpansionLibrary"))
                AddOptionsMenu();
        }

        // picks up edits to the config file when you switch back to the game
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                return;
            try
            {
                Config.Reload();
            }
            catch (IOException e)
            {
                Logger.LogWarning("Couldn't read the config, keeping the current settings: " + e.Message);
            }
        }

        // separate method, otherwise Awake breaks when the library isn't installed
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void AddOptionsMenu() => UiAPI.OptionsLoaded += OnOptionsLoaded;

        static void OnOptionsLoaded(UiOptions options)
        {
            var menu = new SoD_UIExpansionLibrary.Elements.Menu("No Happy Idle", ExpanderColor: Color.blue);
            menu.AddToggle("Disable happy animation", x => DisableHappy.Value = x, DisableHappy.Value);
            menu.AddToggle("Disable sad animation", x => DisableSad.Value = x, DisableSad.Value);
            menu.AddToggle("Disable falling asleep", x => DisableSleep.Value = x, DisableSleep.Value);
        }
    }

    [HarmonyPatch(typeof(AIBehavior_Idle), "PlayNextAnimation")]
    static class MoodAnimationPatch
    {
        static void Prefix(AIBehavior_Idle __instance, out (string[] happy, string[] sad) __state)
        {
            __state = (__instance._FiredUpIdleAnims, __instance._SadIdleAnims);
            if (Plugin.DisableHappy.Value)
                __instance._FiredUpIdleAnims = __instance._StandIdleAnims;
            if (Plugin.DisableSad.Value)
                __instance._SadIdleAnims = __instance._StandIdleAnims;
        }

        static void Finalizer(AIBehavior_Idle __instance, (string[] happy, string[] sad) __state)
        {
            // empty when another mod's patch failed before ours ran
            if (__state.happy == null)
                return;
            __instance._FiredUpIdleAnims = __state.happy;
            __instance._SadIdleAnims = __state.sad;
        }
    }

    [HarmonyPatch(typeof(AIBehavior_PetIdle), "GotoNextIdleState")]
    static class SleepPatch
    {
        static void Prefix(AIBehavior_PetIdle __instance, out bool? __state)
        {
            __state = __instance._AllowGoToSleep;
            if (Plugin.DisableSleep.Value)
                __instance._AllowGoToSleep = false;
        }

        static void Finalizer(AIBehavior_PetIdle __instance, bool? __state)
        {
            if (__state.HasValue)
                __instance._AllowGoToSleep = __state.Value;
        }
    }
}
