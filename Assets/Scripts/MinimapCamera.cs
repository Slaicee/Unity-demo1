using UnityEngine;

/// <summary>
/// 小地图摄像机 —— 在玩家正上方俯视跟随，渲染到RenderTexture。
///
/// ============================ 小地图渲染原理 ============================
/// 1. 本摄像机使用正交投影（orthographic），从正上方垂直向下看（俯视视角）
/// 2. 摄像机的cullingMask只包含"Minimap"图层，只渲染该层的物体
/// 3. 渲染结果输出到一张RenderTexture（256x256等分辨率）
/// 4. UI上用一个RawImage组件显示该RenderTexture
/// 5. 这样一来，任何在"Minimap"图层上的物体都会自动出现在小地图上
///
/// 优势：
///   - 不需要手动计算坐标转换，Unity自动完成透视
///   - 金币生成/销毁时自动在小地图上出现/消失
///   - 地形、道路也会自然显示（如果标记为Minimap图层）
///   - 性能友好 —— 256x256分辨率下开销很小
///
/// 为什么用LateUpdate：
///   摄像机应该在所有Update执行完毕后再更新位置，确保跟随的物体
///   已经在当前帧完成了自己的移动。LateUpdate在Update之后、渲染之前执行。
/// ============================ 原理说明结束 ============================
/// </summary>
public class MinimapCamera : MonoBehaviour
{
    [Header("跟随目标")]
    [SerializeField] Transform playerTransform;

    [Header("摄像机设置")]
    [SerializeField] float followHeight = 60f;
    [SerializeField] bool enableZoom = true;
    [SerializeField] float zoomSpeed = 5f;
    [SerializeField] float minZoom = 10f;
    [SerializeField] float maxZoom = 50f;

    [Header("性能优化")]
    [SerializeField] bool reduceFrameRate = true;
    [SerializeField] int updateEveryNFrames = 4; // 每4帧更新一次位置

    private Camera minimapCamera;
    private int frameCounter;

    void Start()
    {
        minimapCamera = GetComponent<Camera>();
        if (minimapCamera == null)
        {
            Debug.LogError("MinimapCamera 需要挂载Camera组件");
            return;
        }

        // 确保摄像机配置正确
        minimapCamera.orthographic = true;
        minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void LateUpdate()
    {
        if (playerTransform == null || minimapCamera == null) return;

        // ===== 性能优化：降低小地图刷新率 =====
        // 小地图不需要每帧更新，每隔几帧更新一次可节省性能
        // 对于256x256的RenderTexture来说，4帧一次的刷新完全看不出差别
        if (reduceFrameRate)
        {
            frameCounter++;
            if (frameCounter < updateEveryNFrames) return;
            frameCounter = 0;
        }

        // ===== 跟随玩家XZ位置 =====
        // Y轴保持固定高度（俯视视角），只跟随水平位置
        Vector3 targetPos = new Vector3(
            playerTransform.position.x,
            playerTransform.position.y + followHeight,
            playerTransform.position.z
        );
        transform.position = targetPos;

        // ===== 缩放 =====
        // orthographicSize 决定正交摄像机的视野范围
        // 值越大 = 看到范围越广 = "缩得越小"
        if (enableZoom)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                minimapCamera.orthographicSize -= scroll * zoomSpeed;
                minimapCamera.orthographicSize = Mathf.Clamp(
                    minimapCamera.orthographicSize, minZoom, maxZoom);
            }
        }
    }
}
