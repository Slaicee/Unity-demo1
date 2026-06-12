using System.Collections.Generic;
using UnityEngine;

public class CoinSpawner : MonoBehaviour
{
    [SerializeField] GameObject coinPrefab;
    [SerializeField] int maxCoinsInWorld = 50;
    [SerializeField] float spawnHeightRayOrigin = 100f;
    [SerializeField] LayerMask terrainLayer;
    [SerializeField] float coinYOffset = 0.5f;
    [SerializeField] float maxHeightAbovePlayer = 3f;
    [SerializeField] float respawnInterval = 5f;
    [SerializeField] Transform playerTransform;
    [SerializeField] float cullDistance = 80f;
    [SerializeField] List<Transform> spawnZones;

    private List<GameObject> activeCoins = new List<GameObject>();
    private float respawnTimer;
    private CoinCollector coinCollector;

    void Start()
    {
        if (coinCollector == null && playerTransform != null)
            coinCollector = playerTransform.GetComponent<CoinCollector>();

        // 初始生成一波金币
        for (int i = 0; i < maxCoinsInWorld; i++)
            SpawnCoin();

        respawnTimer = respawnInterval;
    }

    void Update()
    {
        // 清理超出范围的金币并补充
        CullDistantCoins();

        // 定期补充金币，保持世界中金币数量
        respawnTimer -= Time.deltaTime;
        if (respawnTimer <= 0f)
        {
            respawnTimer = respawnInterval;
            while (activeCoins.Count < maxCoinsInWorld)
                SpawnCoin();
        }
    }

    /// <summary>
    /// 在随机生成区域内生成一枚金币。
    /// 通过射线检测从高处向下投射，找到地形表面来放置金币，
    /// 以此正确处理地形高低差、桥梁、岩石等不同高度表面。
    /// </summary>
    void SpawnCoin()
    {
        if (spawnZones == null || spawnZones.Count == 0)
        {
            Debug.LogWarning("CoinSpawner: 没有配置生成区域(spawnZones)");
            return;
        }

        // 尝试多次找有效生成位置（处理射线未命中的情况，如水面上方）
        for (int attempt = 0; attempt < 5; attempt++)
        {
            // 随机选择一个生成区域
            Transform zone = spawnZones[Random.Range(0, spawnZones.Count)];
            if (zone == null) continue;

            // 在区域范围内随机选点
            // 如果区域有Collider，使用其bounds；否则使用zone的position作为点
            Vector3 randomPoint = GetRandomPointInZone(zone);
            if (randomPoint == Vector3.zero) continue;

            // 从高处向下射线检测地形表面
            Vector3 rayOrigin = randomPoint + Vector3.up * spawnHeightRayOrigin;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, spawnHeightRayOrigin * 2f, terrainLayer))
            {
                // 拒绝比玩家高出太多的生成位置（如建筑顶部、高台等）
                if (playerTransform != null && hit.point.y - playerTransform.position.y > maxHeightAbovePlayer)
                    continue;

                Vector3 spawnPos = hit.point + Vector3.up * coinYOffset;
                GameObject coin = Instantiate(coinPrefab, spawnPos, Quaternion.identity, transform);
                activeCoins.Add(coin);

                // 将拾取事件绑定到CoinCollector
                Coin coinScript = coin.GetComponent<Coin>();
                if (coinScript != null && coinCollector != null)
                    coinScript.OnCollected.AddListener(coinCollector.Collect);

                // 监听金币被销毁（拾取或手动删除），从活跃列表中移除
                // 使用一个辅助脚本或直接在此处理
                StartCoroutine(TrackCoinLife(coin));
                return;
            }
        }
    }

    /// <summary>
    /// 从生成区域中获取随机XZ点。
    /// 优先使用Collider的bounds；如果区域没有Collider，则以zone.position为中心、5米半径内随机选点。
    /// </summary>
    Vector3 GetRandomPointInZone(Transform zone)
    {
        Collider col = zone.GetComponent<Collider>();
        if (col != null)
        {
            Bounds bounds = col.bounds;
            float x = Random.Range(bounds.min.x, bounds.max.x);
            float z = Random.Range(bounds.min.z, bounds.max.z);
            return new Vector3(x, bounds.center.y, z);
        }

        // 回退：以zone位置为中心，半径5米范围内随机
        Vector2 circle = Random.insideUnitCircle * 5f;
        return zone.position + new Vector3(circle.x, 0, circle.y);
    }

    /// <summary>
    /// 移除距离玩家过远的金币，并在新位置生成替代金币。
    /// 这保证了金币始终分布在玩家周围可到达的范围内。
    /// </summary>
    void CullDistantCoins()
    {
        if (playerTransform == null) return;

        for (int i = activeCoins.Count - 1; i >= 0; i--)
        {
            if (activeCoins[i] == null)
            {
                activeCoins.RemoveAt(i);
                continue;
            }

            float dist = Vector3.Distance(
                playerTransform.position,
                activeCoins[i].transform.position
            );

            if (dist > cullDistance)
            {
                Destroy(activeCoins[i]);
                activeCoins.RemoveAt(i);
                SpawnCoin(); // 立即补充
            }
        }
    }

    /// <summary>
    /// 持续追踪金币生命周期。当金币被销毁时从活跃列表移除。
    /// </summary>
    System.Collections.IEnumerator TrackCoinLife(GameObject coin)
    {
        while (coin != null)
            yield return null;
        activeCoins.Remove(coin);
    }

    void OnDrawGizmos()
    {
        // 在编辑器中可视化生成区域
        if (spawnZones == null) return;
        Gizmos.color = new Color(1f, 0.85f, 0f, 0.3f);
        foreach (Transform zone in spawnZones)
        {
            if (zone == null) continue;
            Collider col = zone.GetComponent<Collider>();
            if (col != null)
            {
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawCube(col.bounds.center, col.bounds.size);
            }
            else
            {
                Gizmos.DrawWireSphere(zone.position, 5f);
            }
        }
    }
}
