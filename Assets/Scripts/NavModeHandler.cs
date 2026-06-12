using UnityEngine;
using UnityEngine.AI;

public class NavModeHandler : MonoBehaviour
{
    [Header("摄像机")]
    [SerializeField] Camera mainCamera;
    [SerializeField] Camera navCamera;

    [Header("寻路摄像机设置")]
    [SerializeField] float navCameraHeight = 40f;
    [SerializeField] Vector3 navCameraRotation = new Vector3(90f, 0f, 0f);

    [Header("点击指示器(可选)")]
    [SerializeField] GameObject clickIndicatorPrefab;

    PlayerMovement playerMovement;
    NavPathRenderer pathRenderer;
    GameObject currentIndicator;
    bool isNavMode;

    void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();
        pathRenderer = GetComponent<NavPathRenderer>();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (navCamera != null)
            navCamera.enabled = false;
    }

    void Update()
    {
        if (playerMovement == null) return;

        // Ctrl 切换模式
        if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl))
        {
            ToggleNavMode();
            return;
        }

        if (!isNavMode) return;

        // 鼠标悬停时预览路径
        UpdatePathPreview();

        // 右键设目标
        if (Input.GetMouseButtonDown(1))
            TrySetDestination();

        // Esc 退出
        if (Input.GetKeyDown(KeyCode.Escape))
            ToggleNavMode();
    }

    void LateUpdate()
    {
        if (isNavMode && navCamera != null)
        {
            Vector3 pos = transform.position;
            navCamera.transform.position = new Vector3(pos.x, pos.y + navCameraHeight, pos.z);
            navCamera.transform.rotation = Quaternion.Euler(navCameraRotation);
        }
    }

    void ToggleNavMode()
    {
        isNavMode = !isNavMode;

        if (isNavMode)
            EnterNavMode();
        else
            ExitNavMode();
    }

    void EnterNavMode()
    {
        if (mainCamera != null) mainCamera.enabled = false;
        if (navCamera != null) navCamera.enabled = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        playerMovement.SetNavModeActive(true);
    }

    void ExitNavMode()
    {
        if (mainCamera != null) mainCamera.enabled = true;
        if (navCamera != null) navCamera.enabled = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        playerMovement.SetNavModeActive(false);
        DestroyCurrentIndicator();
        pathRenderer?.ClearAll();
    }

    void UpdatePathPreview()
    {
        if (pathRenderer == null) return;

        Camera cam = navCamera != null && navCamera.enabled ? navCamera : mainCamera;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
                pathRenderer.ShowPreview(navHit.position);
            else
                pathRenderer.ClearPreview();
        }
        else
        {
            pathRenderer.ClearPreview();
        }
    }

    void TrySetDestination()
    {
        Camera cam = navCamera != null && navCamera.enabled ? navCamera : mainCamera;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
            {
                playerMovement.SetNavDestination(navHit.position);
                SpawnClickIndicator(navHit.position);
                pathRenderer?.ClearPreview();
            }
        }
    }

    void SpawnClickIndicator(Vector3 position)
    {
        DestroyCurrentIndicator();
        if (clickIndicatorPrefab != null)
            currentIndicator = Instantiate(clickIndicatorPrefab, position + Vector3.up * 0.3f, Quaternion.identity);
    }

    void DestroyCurrentIndicator()
    {
        if (currentIndicator != null)
        {
            Destroy(currentIndicator);
            currentIndicator = null;
        }
    }

    void OnDestroy()
    {
        if (mainCamera != null) mainCamera.enabled = true;
        if (navCamera != null) navCamera.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        DestroyCurrentIndicator();
        pathRenderer?.ClearAll();
    }
}
