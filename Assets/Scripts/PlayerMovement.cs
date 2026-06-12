using UnityEngine;
using UnityEngine.AI;

public class PlayerMovement : MonoBehaviour
{
    Rigidbody rb;
    PlayerStamina stamina;
    NavMeshAgent agent;

    public float moveSpeed = 5f;
    public float sprintSpeedMultiplier = 1.6f;
    public float jumpForce = 10f;
    public float mouseSensitivity = 2f;

    bool isGrounded;
    bool jumpRequest;
    float yaw;
    Vector3 moveDirection;

    [SerializeField] Transform groundCheckPoint;
    [SerializeField] float groundCheckRadius = 1f;
    [SerializeField] LayerMask groundMask;
    public int maxJumpCount = 2;
    int jumpCount;

    public bool IsNavMode { get; set; }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        stamina = GetComponent<PlayerStamina>();
        agent = GetComponent<NavMeshAgent>();

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        Cursor.lockState = CursorLockMode.Locked;

        if (agent != null)
        {
            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.acceleration = 100f;
            agent.stoppingDistance = 0.3f;
            agent.autoBraking = true;
            agent.enabled = false;
        }
    }

    void Update()
    {
        // 冲刺输入（两种模式通用）
        if (stamina != null)
        {
            if (Input.GetKey(KeyCode.LeftShift) && stamina.CanStartSprint)
                stamina.IsSprinting = true;
            if (Input.GetKeyUp(KeyCode.LeftShift))
                stamina.IsSprinting = false;
        }

        if (!IsNavMode)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;

            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");
            moveDirection = transform.TransformDirection(new Vector3(h, 0, v));

            if (Input.GetKeyDown(KeyCode.Space)) jumpRequest = true;
        }
    }

    void FixedUpdate()
    {
        isGrounded = Physics.CheckSphere(groundCheckPoint.position, groundCheckRadius, groundMask);
        if (isGrounded && rb.velocity.y <= 0.1f) jumpCount = 0;

        if (IsNavMode)
            FixedUpdateNav();
        else
            FixedUpdateManual();

        jumpRequest = false;
    }

    void FixedUpdateManual()
    {
        rb.MoveRotation(Quaternion.Euler(0, yaw, 0));

        float speed = moveSpeed;
        if (stamina != null && stamina.IsSprinting)
            speed *= sprintSpeedMultiplier;

        Vector3 targetVelocity = moveDirection * speed;
        rb.velocity = new Vector3(targetVelocity.x, rb.velocity.y, targetVelocity.z);

        if (jumpCount < maxJumpCount && jumpRequest && (stamina == null || stamina.CanJump))
        {
            rb.velocity = new Vector3(rb.velocity.x, 0, rb.velocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpCount++;
            if (stamina != null) stamina.ConsumeJump();
        }
    }

    void FixedUpdateNav()
    {
        if (agent != null && agent.hasPath && !agent.pathPending)
        {
            agent.nextPosition = rb.position;

            float speed = moveSpeed;
            if (stamina != null && stamina.IsSprinting)
                speed *= sprintSpeedMultiplier;
            agent.speed = speed;

            Vector3 vel = agent.desiredVelocity;
            rb.velocity = new Vector3(vel.x, rb.velocity.y, vel.z);

            if (vel.sqrMagnitude > 0.01f)
            {
                Vector3 dir = new Vector3(vel.x, 0, vel.z).normalized;
                rb.MoveRotation(Quaternion.LookRotation(dir));
            }
        }
        else
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
        }
    }

    public void SetNavDestination(Vector3 point)
    {
        if (agent != null)
            agent.SetDestination(point);
    }

    public void SetNavModeActive(bool active)
    {
        IsNavMode = active;

        if (agent != null)
        {
            if (active)
            {
                agent.enabled = true;
                agent.Warp(transform.position);
            }
            else
            {
                agent.ResetPath();
                agent.enabled = false;
            }
        }
    }

    void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
