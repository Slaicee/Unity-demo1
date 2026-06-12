using System.Collections;
using UnityEngine;

/// <summary>
/// 运行时 AssetBundle 加载验证脚本。
/// 按 T 键从 StreamingAssets 加载 coin AssetBundle 并生成一枚金币。
/// </summary>
public class ABTestLoader : MonoBehaviour
{
    [SerializeField] Transform spawnParent;
    [SerializeField] Vector3 spawnPosition = new Vector3(0, 2, 0);

    AssetBundle coinBundle;
    bool loading;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T) && !loading)
            StartCoroutine(LoadAndSpawn());
    }

    IEnumerator LoadAndSpawn()
    {
        loading = true;

        string bundlePath = System.IO.Path.Combine(Application.streamingAssetsPath, "coin");
        Debug.Log($"加载 AssetBundle: {bundlePath}");

        // 如果已有缓存，先卸载
        if (coinBundle != null)
            coinBundle.Unload(false);

        AssetBundleCreateRequest request = AssetBundle.LoadFromFileAsync(bundlePath);
        yield return request;

        coinBundle = request.assetBundle;
        if (coinBundle == null)
        {
            Debug.LogError("AssetBundle 加载失败！请先执行 Tools > Build AssetBundles");
            loading = false;
            yield break;
        }

        Debug.Log($"AssetBundle 加载成功！包含资源: {string.Join(", ", coinBundle.GetAllAssetNames())}");

        // 加载并实例化 Coin prefab
        AssetBundleRequest assetRequest = coinBundle.LoadAssetAsync<GameObject>("Assets/Prefabs/Coin.prefab");
        yield return assetRequest;

        GameObject prefab = assetRequest.asset as GameObject;
        if (prefab != null)
        {
            Transform parent = spawnParent != null ? spawnParent : transform;
            Instantiate(prefab, spawnPosition, Quaternion.identity, parent);
            Debug.Log("AB包验证成功：已从 AssetBundle 生成 Coin！");
        }
        else
        {
            Debug.LogError("无法从 AssetBundle 加载 Coin prefab");
        }

        loading = false;
    }

    void OnDestroy()
    {
        if (coinBundle != null)
            coinBundle.Unload(true);
    }
}
