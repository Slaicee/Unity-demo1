using UnityEditor;
using UnityEngine;

/// <summary>
/// 编辑器工具：构建 AssetBundle。
/// 使用方法：菜单栏 Tools > Build AssetBundles
/// 输出到 Assets/StreamingAssets/ 目录
/// </summary>
public static class AssetBundleBuilder
{
    [MenuItem("Tools/Build AssetBundles")]
    public static void Build()
    {
        // 确保 StreamingAssets 目录存在
        string outputPath = Application.streamingAssetsPath;
        if (!System.IO.Directory.Exists(outputPath))
            System.IO.Directory.CreateDirectory(outputPath);

        // 给 Coin prefab 分配 AssetBundle 标签（如果还没分配）
        string prefabPath = "Assets/Prefabs/Coin.prefab";
        AssetImporter importer = AssetImporter.GetAtPath(prefabPath);
        if (importer != null && string.IsNullOrEmpty(importer.assetBundleName))
        {
            importer.assetBundleName = "coin";
        }

        // 构建
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
            outputPath,
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneWindows64
        );

        if (manifest != null)
        {
            Debug.Log($"AssetBundle 构建完成！输出目录: {outputPath}");
            string[] bundles = manifest.GetAllAssetBundles();
            foreach (string b in bundles)
                Debug.Log($"  - {b}");
        }
        else
        {
            Debug.LogError("AssetBundle 构建失败！");
        }
    }
}
