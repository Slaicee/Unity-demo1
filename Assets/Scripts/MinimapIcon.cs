using UnityEngine;

/// <summary>
/// 小地图图标标记 —— 挂载到任何需要在小地图上显示的物体上。
///
/// 职责：
///   1. 自动创建一个子物体，该子物体的图层设为"Minimap"
///   2. 该子物体上挂SpriteRenderer，使用指定的图标/颜色/大小
///   3. 小地图摄像机（cullingMask=Minimap）会自动渲染该图标
///
/// 使用方法：
///   在金币/玩家/目标点等物体上挂载此脚本。
///   可选：拖入自定义Sprite图标，否则使用默认白色方块。
/// ============================ 标注结束 ============================
/// </summary>
public class MinimapIcon : MonoBehaviour
{
    [Header("图标外观")]
    [SerializeField] Sprite iconSprite;
    [SerializeField] Color iconColor = Color.yellow;
    [SerializeField] float iconSize = 1f;

    [Header("高级")]
    [SerializeField] string minimapLayerName = "Minimap";
    [SerializeField] float heightOffset = 0f; // 图标离地高度

    private GameObject iconChild;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        CreateIconChild();
    }

    /// <summary>
    /// 创建子物体并设置Minimap图层。
    /// 这样设计是为了不改变物体本身的图层，只让代表小地图标记的子物体
    /// 被小地图摄像机看到。
    /// </summary>
    void CreateIconChild()
    {
        int minimapLayer = LayerMask.NameToLayer(minimapLayerName);
        if (minimapLayer < 0)
        {
            Debug.LogWarning($"图层 '{minimapLayerName}' 不存在，请在Unity中创建该图层");
            return;
        }

        // 创建子物体。先设好世界空间的位置和朝向（面朝上），
        // 再用 SetParent(parent, true) 挂到父级，保持世界状态不变。
        iconChild = new GameObject("MinimapIcon");
        iconChild.transform.position = transform.position + Vector3.up * heightOffset;
        iconChild.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        iconChild.transform.localScale = Vector3.one * iconSize;
        iconChild.layer = minimapLayer;
        iconChild.transform.SetParent(transform, true);

        // 添加SpriteRenderer
        spriteRenderer = iconChild.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = iconSprite;
        spriteRenderer.color = iconColor;
        spriteRenderer.sortingOrder = 10; // 确保在小地图上可见

        // 如果没指定sprite，创建一个简单的圆形纹理
        if (iconSprite == null)
        {
            spriteRenderer.sprite = CreateCircleSprite(32);
        }
    }

    /// <summary>
    /// 程序化生成一个圆形Sprite作为默认小地图标记。
    /// 这样即使不拖入图标素材也能有可见的标记点。
    /// </summary>
    Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        float center = size / 2f;
        float radius = center - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 1f - Mathf.Clamp01(dist / radius);
                // 柔化边缘
                alpha = Mathf.SmoothStep(0f, 1f, alpha);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void OnDestroy()
    {
        if (iconChild != null)
            Destroy(iconChild);
    }
}
