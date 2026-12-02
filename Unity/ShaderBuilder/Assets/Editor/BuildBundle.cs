using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildBundle
{
    private const string OutputFolder = "Output";
    private const string ModResourcesFolder = "../../Resources";
    private const string BundleName = "coinclipfix.bundle";
    private const string ShaderPath = "Assets/CoinClipFix/CoinDither.shader";

    [MenuItem("Coin Clip Fix/Build Bundle")]
    public static void Build()
    {
        Directory.CreateDirectory(OutputFolder);

        AssetBundleBuild build = new AssetBundleBuild
        {
            assetBundleName = BundleName,
            assetNames = new[] { ShaderPath }
        };

        BuildPipeline.BuildAssetBundles(OutputFolder, new[] { build }, BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneWindows64);

        Directory.CreateDirectory(ModResourcesFolder);
        string destination = Path.Combine(ModResourcesFolder, BundleName);
        File.Copy(Path.Combine(OutputFolder, BundleName), destination, true);

        Debug.Log("Bundle written to " + Path.GetFullPath(destination));
    }
}
