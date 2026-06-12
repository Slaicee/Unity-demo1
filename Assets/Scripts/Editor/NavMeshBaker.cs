using UnityEditor;
using UnityEditor.AI;
using UnityEngine;

/// <summary>
/// 编辑器工具：一键烘焙NavMesh。
/// 在菜单栏 Tools > Bake NavMesh 执行。
///
/// 前提条件：场景中需要有标记为 Navigation Static 的物体（Terrain、道路等）。
/// 在Inspector右上角的Static下拉中勾选 Navigation Static 即可。
/// </summary>
public static class NavMeshBaker
{
    [MenuItem("Tools/Bake NavMesh")]
    public static void Bake()
    {
        // NavMeshBuilder.BuildNavMesh() 使用Navigation窗口中的设置进行烘焙
        // 它会扫描场景中所有标记为 Navigation Static 的物体，生成NavMesh
        NavMeshBuilder.BuildNavMesh();

        Debug.Log("NavMesh 烘焙完成！Scene视图中应出现蓝色可行走区域。");
    }

    /// <summary>
    /// 清除已烘焙的NavMesh数据
    /// </summary>
    [MenuItem("Tools/Clear NavMesh")]
    public static void Clear()
    {
        NavMeshBuilder.ClearAllNavMeshes();
        Debug.Log("NavMesh 已清除。");
    }

    /// <summary>
    /// 验证菜单项是否可用（始终可用）
    /// </summary>
    [MenuItem("Tools/Bake NavMesh", true)]
    static bool ValidateBake() => !Application.isPlaying;

    [MenuItem("Tools/Clear NavMesh", true)]
    static bool ValidateClear() => !Application.isPlaying;
}
