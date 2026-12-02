using System.IO;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using UnityEngine;

namespace CoinClipFix
{
    internal static class DitherShader
    {
        private const string ResourceName = "coinclipfix.bundle";

        private static Shader shader;
        private static bool loaded;

        internal static Shader Get(ManualLogSource log)
        {
            if (loaded)
            {
                return shader;
            }

            loaded = true;
            Shader candidate = null;
            string assetNames = string.Empty;

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                {
                    log.LogError("The embedded shader bundle " + ResourceName + " is missing, coins will not fade.");
                    return null;
                }

                using (MemoryStream copy = new MemoryStream())
                {
                    stream.CopyTo(copy);

                    AssetBundle bundle = AssetBundle.LoadFromMemory(copy.ToArray());
                    if (bundle == null)
                    {
                        log.LogError("The shader bundle could not be loaded, coins will not fade.");
                        return null;
                    }

                    assetNames = string.Join(", ", bundle.GetAllAssetNames());

                    foreach (Shader found in bundle.LoadAllAssets<Shader>())
                    {
                        candidate = found;
                        break;
                    }
                }
            }

            if (candidate == null)
            {
                log.LogError("The shader bundle contains no shader (assets: " + assetNames + "), coins will not fade.");
                return null;
            }

            if (!candidate.isSupported)
            {
                log.LogError("Shader \"" + candidate.name + "\" is not supported on this graphics setup, coins will not fade. " + Describe(candidate) + ", bundle assets: " + assetNames + ", bundle size " + ResourceSize() + " bytes");
                return null;
            }

            shader = candidate;
            log.LogInfo("Loaded shader \"" + shader.name + "\". " + Describe(shader));
            return shader;
        }

        private static string ResourceSize()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                return stream != null ? stream.Length.ToString() : "unknown";
            }
        }

        private static string Describe(Shader target)
        {
            StringBuilder text = new StringBuilder();
            text.Append("Graphics ").Append(SystemInfo.graphicsDeviceType).Append(", shader level ").Append(SystemInfo.graphicsShaderLevel);

            Material probe = new Material(target);
            text.Append(", passes ").Append(probe.passCount);

            for (int i = 0; i < probe.passCount; i++)
            {
                text.Append(' ').Append(probe.GetPassName(i));
            }

            UnityEngine.Object.Destroy(probe);
            return text.ToString();
        }
    }
}
