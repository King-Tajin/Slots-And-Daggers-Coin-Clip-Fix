using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace CoinClipFix
{
    internal static class CoinRenderFix
    {
        private const string ZWriteProperty = "_ZWrite";
        private const int CoinRenderQueue = 2999;

        private static readonly HashSet<int> Processed = new HashSet<int>();

        private static ManualLogSource log;

        internal static void Initialize(ManualLogSource logger)
        {
            log = logger;
        }

        internal static void Apply(Coin coin)
        {
            foreach (Renderer coinRenderer in coin.GetComponentsInChildren<Renderer>(true))
            {
                if (!(coinRenderer is MeshRenderer))
                {
                    continue;
                }

                foreach (Material material in coinRenderer.sharedMaterials)
                {
                    if (material == null || !Processed.Add(material.GetInstanceID()))
                    {
                        continue;
                    }

                    Configure(material);
                }
            }
        }

        private static void Configure(Material material)
        {
            if (!material.HasProperty(ZWriteProperty))
            {
                log.LogWarning("Coin material \"" + material.name + "\" uses shader \"" + material.shader.name + "\" which has no " + ZWriteProperty + " property, coins may still clip into the UI.");
                return;
            }

            material.SetInt(ZWriteProperty, 0);
            material.renderQueue = CoinRenderQueue;
            log.LogInfo("Coin material \"" + material.name + "\" (" + material.shader.name + ") now draws without writing depth.");
        }
    }
}
