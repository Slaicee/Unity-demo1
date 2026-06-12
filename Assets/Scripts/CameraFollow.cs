using UnityEngine;

/// <summary>
/// 手动模式的摄像机跟随（原版逻辑，不做任何NavMode判断）
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 firstPersonOffset = new Vector3(0, 1.7f, 0);
    public Vector3 thirdPersonOffset = new Vector3(0, 2f, -4f);
    public float followSpeed = 10f;
    public float mouseSensitivity = 2f;
    public float minVerticalAngle = -60f, maxVerticalAngle = 80f;
    bool isFirstPerson = true;
    float pitch;
    Rigidbody targetRb;

    void Start()
    {
        pitch = transform.eulerAngles.x;
        if (target != null)
            targetRb = target.GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
            isFirstPerson = !isFirstPerson;

        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);
    }

    void LateUpdate()
    {
        Vector3 targetPos = targetRb != null ? targetRb.position : target.position;
        Quaternion targetRot = targetRb != null ? targetRb.rotation : target.rotation;

        Vector3 offset = isFirstPerson ? firstPersonOffset : thirdPersonOffset;
        Vector3 desiredPos = targetPos + targetRot * offset;
        Quaternion camRot = Quaternion.Euler(pitch, targetRot.eulerAngles.y, 0);

        float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = isFirstPerson ? desiredPos : Vector3.Lerp(transform.position, desiredPos, t);
        transform.rotation = camRot;
    }
}
