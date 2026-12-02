using HarmonyLib;

namespace CoinClipFix
{
    [HarmonyPatch(typeof(Coin), "OnEnable")]
    internal static class CoinEnablePatch
    {
        private static void Postfix(Coin __instance)
        {
            CoinFader.Register(__instance);
        }
    }
}
