using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// TPS 플레이어 이동: 카메라가 보는 방향 기준으로 WASD 이동, Shift 달리기.
/// 캐릭터는 이동 방향으로 회전하고, Animator의 "Speed" 값을 갱신한다.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("입력 (InputSystem_Actions의 Player/Move, Player/Sprint)")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference sprintAction;

    [Header("이동")]
    [Tooltip("걷기 속도 (m/s)")]
    [SerializeField] private float walkSpeed = 3f;
    [Tooltip("달리기 속도 (m/s)")]
    [SerializeField] private float runSpeed = 6.6f;
    [Tooltip("속도가 목표치까지 붙는 빠르기")]
    [SerializeField] private float acceleration = 10f;
    [Tooltip("이동 방향으로 몸을 돌리는 시간 (작을수록 빠름)")]
    [SerializeField] private float turnSmoothTime = 0.1f;
    [SerializeField] private float gravity = -20f;

    [Header("참조 (비워두면 자동)")]
    [Tooltip("이동 기준 카메라. 비워두면 Main Camera")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator animator;

    [Header("애니메이션")]
    [Tooltip("Speed 값 변화를 부드럽게 하는 시간")]
    [SerializeField] private float animatorDampTime = 0.1f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    /// <summary>이동 속도 배율 (예: 낫 휘두르는 중 0.35)</summary>
    public float SpeedMultiplier { get; set; } = 1f;
    /// <summary>true면 이동 방향으로 몸을 돌리지 않음 (휘두르는 방향 유지)</summary>
    public bool LockRotation { get; set; }
    /// <summary>true면 Shift를 눌러도 걷기 속도 (낫 휘두르는 중)</summary>
    public bool SprintBlocked { get; set; }
    /// <summary>
    /// 도구 사용 중(휘두르기 등) 감속을 줄여 주는 보너스. 도구의 감속 배율에 더해진다
    /// (예: 0.35 + 0.2 = 0.55). 특수효과 '휘두르며 이동'에서 설정
    /// </summary>
    public float BusySpeedBonus { get; set; }

    private CharacterController controller;
    private PlayerStats stats;
    private float currentSpeed;
    private float turnSmoothVelocity;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>(); // 없으면 업그레이드 없이 기본 속도
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false; // 이동은 코드가 담당
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    private void OnEnable()
    {
        moveAction?.action.Enable();
        sprintAction?.action.Enable();
    }

    private void OnDisable()
    {
        moveAction?.action.Disable();
        sprintAction?.action.Disable();
    }

    private void Update()
    {
        // 상점 같은 메뉴가 열려 있으면 이동 입력을 무시 (중력은 계속 적용)
        Vector2 input = moveAction != null && !UIState.MenuOpen ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
        bool sprinting = !SprintBlocked && sprintAction != null && sprintAction.action.IsPressed();
        input = Vector2.ClampMagnitude(input, 1f);

        // 카메라 기준 방향 (수평면)
        Vector3 forward = Vector3.forward, right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }
        Vector3 moveDir = forward * input.y + right * input.x;

        // 목표 속도로 가속/감속 (이동속도 업그레이드 배율 적용)
        float statMultiplier = stats != null ? stats.GetMultiplier(StatType.MoveSpeed) : 1f;
        float targetSpeed = input.sqrMagnitude > 0.01f
            ? (sprinting ? runSpeed : walkSpeed) * input.magnitude * SpeedMultiplier * statMultiplier
            : 0f;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * runSpeed * statMultiplier * Time.deltaTime);

        // 이동 방향으로 회전
        if (!LockRotation && moveDir.sqrMagnitude > 0.0001f)
        {
            float targetAngle = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);
        }

        // 중력
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 horizontal = moveDir.sqrMagnitude > 0.0001f ? moveDir.normalized * currentSpeed : transform.forward * currentSpeed;
        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (animator != null) animator.SetFloat(SpeedHash, currentSpeed, animatorDampTime, Time.deltaTime);
    }

    /// <summary>즉시 해당 방향(수평)을 바라보게 한다.</summary>
    public void FaceDirection(Vector3 direction)
    {
        direction = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (direction.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        turnSmoothVelocity = 0f;
    }

    /// <summary>이동 기준 카메라의 수평 정면 방향</summary>
    public Vector3 CameraForward =>
        cameraTransform != null ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : transform.forward;
}
