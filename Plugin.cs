using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace CoinClipFix
{
    [BepInPlugin("com.king_tajin.coinclipfix", "Coin Clip Fix", "0.9.0")]
    [BepInProcess("Slots and Daggers.exe")]
    public class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            ConfigEntry<bool> enabledEntry = Config.Bind("General", "Enabled", true, "Fade coins that overlap the UI so they do not clip into it");
            ConfigEntry<float> lightOverlap = Config.Bind("Opacity", "LightOverlap", 0.75f, new ConfigDescription("Opacity of a coin that only slightly overlaps the UI. 1 is fully visible, 0 is invisible", new AcceptableValueRange<float>(0f, 1f)));
            ConfigEntry<float> fullOverlap = Config.Bind("Opacity", "FullOverlap", 0.2f, new ConfigDescription("Opacity of a coin that is completely covered by the UI. Coins in between blend between the two values", new AcceptableValueRange<float>(0f, 1f)));
            ConfigEntry<float> fadeSpeed = Config.Bind("Opacity", "FadeSpeed", 3f, new ConfigDescription("How quickly coins fade in and out, in opacity per second", new AcceptableValueRange<float>(0.5f, 30f)));
            ConfigEntry<bool> ditherShadows = Config.Bind("Opacity", "DitherShadows", true, "Dither the shadows of faded coins to match the coin. When off, faded coins cast no shadow");

            CoinFader.Initialize(Logger, enabledEntry, lightOverlap, fullOverlap, fadeSpeed, ditherShadows);
            DitherShader.Get(Logger);

            Harmony harmony = new Harmony("com.king_tajin.coinclipfix");
            foreach (Type patch in new[] { typeof(CoinEnablePatch) })
            {
                try
                {
                    harmony.PatchAll(patch);
                }
                catch (Exception e)
                {
                    Logger.LogError(e);
                }
            }

            Logger.LogInfo("Coin Clip Fix loaded");
        }
    }
}
