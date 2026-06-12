using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 在场景中用LineRenderer绘制NavMesh寻路路径。
/// 两种模式：
///   - 预览路径（鼠标悬停时）—— 浅蓝色
///   - 活跃路径（正在行走时）—— 金色
/// </summary>
public class NavPathRenderer : MonoBehaviour
{
    [Header("路径外观")]
    [SerializeField] float pathYOffset = 0.15f;
    [SerializeField] float lineWidth = 0.2f;

    [Header("颜色")]
    [SerializeField] Color previewColor = new Color(0.3f, 0.6f, 1f, 0.7f);
    [SerializeField] Color activeColor = new Color(1f, 0.85f, 0f, 0.8f);

    NavMeshAgent agent;
    LineRenderer lineRenderer;
    Material lineMaterial;

    Vector3[] previewCorners;
    bool hasPreview;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        // 确保有LineRenderer
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
            lineRenderer = gameObject.AddComponent<LineRenderer>();

        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 0;
        lineRenderer.enabled = false;
        lineRenderer.useWorldSpace = true;
        lineRenderer.textureMode = LineTextureMode.Tile;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        // 使用默认Sprite材质
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.material = lineMaterial;
    }

    void LateUpdate()
    {
        // 活跃路径：跟随agent当前路径
        if (agent != null && agent.hasPath && !agent.pathPending)
        {
            hasPreview = false;
            DrawPath(agent.path.corners, activeColor);
        }
        else if (hasPreview)
        {
            DrawPath(previewCorners, previewColor);
        }
        else
        {
            lineRenderer.enabled = false;
        }
    }

    /// <summary>
    /// 显示从当前位置到目标点的预览路径（鼠标悬停时调用）
    /// </summary>
    public void ShowPreview(Vector3 destination)
    {
        if (agent == null) return;

        NavMeshPath path = new NavMeshPath();
        if (NavMesh.CalculatePath(agent.transform.position, destination, NavMesh.AllAreas, path)
            && path.corners.Length > 1)
        {
            previewCorners = path.corners;
            hasPreview = true;
        }
        else
        {
            ClearPreview();
        }
    }

    /// <summary>
    /// 清除预览路径
    /// </summary>
    public void ClearPreview()
    {
        hasPreview = false;
        previewCorners = null;
    }

    /// <summary>
    /// 清除所有路径显示
    /// </summary>
    public void ClearAll()
    {
        ClearPreview();
        lineRenderer.enabled = false;
    }

    void DrawPath(Vector3[] corners, Color color)
    {
        if (corners == null || corners.Length < 2)
        {
            lineRenderer.enabled = false;
            return;
        }

        // 微抬Y轴避免z-fighting
        Vector3 offset = Vector3.up * pathYOffset;

        lineRenderer.positionCount = corners.Length;
        for (int i = 0; i < corners.Length; i++)
            lineRenderer.SetPosition(i, corners[i] + offset);

        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
        lineRenderer.enabled = true;
    }
}
