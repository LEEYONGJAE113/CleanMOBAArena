using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 낫 휘두르기: 좌클릭(Player/Attack) → 카메라 방향으로 몸을 돌리고 베기 애니메이션 재생.
/// 휘두르는 동안 느리게 이동하고, 타격 순간에 OnSwingHit 이벤트로 부채꼴 정보를 알린다.
/// (이끼 지우기는 3-B에서 이 이벤트를 받아 처리)
/// </summary>
[RequireComponent(typeof(PlayerMovement))]
public class PlayerAttack : MonoBehaviour
{
    /// <summary>타격 순간 호출: (중심 위치, 정면 방향, 안쪽 반경 m, 바깥 반경 m, 전체 각도 °)</summary>
    public event Action<Vector3, Vector3, float, float, float> OnSwingHit;

    [Header("입력 (InputSystem_Actions의 Player/Attack)")]
    [SerializeField] private InputActionReference attackAction;

    [Header("애니메이션")]
    [Tooltip("PlayerAnimator 안의 베기 상태 이름")]
    [SerializeField] private string slashStateName = "Slash";
    [SerializeField] private float crossFadeTime = 0.1f;

    [Header("타이밍 (초)")]
    [Tooltip("휘두르기 한 번에 걸리는 시간. 이 시간 동안 다음 공격 불가 + 느리게 이동")]
    [SerializeField] private float swingDuration = 1.0f;
    [Tooltip("휘두르기 시작 후 실제로 베어지는 순간")]
    [SerializeField] private float hitDelay = 0.1f;

    [Header("휘두르는 중 이동")]
    [Range(0f, 1f)]
    [SerializeField] private float moveSpeedWhileSwinging = 0.35f;

    [Header("베는 범위 (호 모양)")]
    [Tooltip("이 거리보다 가까운 곳(발밑)은 베지 않음 (m). 0이면 일반 부채꼴")]
    [SerializeField] private float innerReach = 1.5f;
    [Tooltip("캐릭터 중심에서 벨 수 있는 거리 (m)")]
    [SerializeField] private float reach = 2f;
    [Tooltip("부채꼴 전체 각도 (°)")]
    [Range(10f, 360f)]
    [SerializeField] private float arcAngle = 60f;

    public float InnerReach { get => innerReach; set => innerReach = value; }
    public float Reach { get => reach; set => reach = value; }
    public float ArcAngle { get => arcAngle; set => arcAngle = value; }
    public bool IsSwinging => swingTimer > 0f;

    private PlayerMovement movement;
    private Animator animator;
    private int slashStateHash;
    private float swingTimer;
    private bool hitPending;
    private bool wasLockedLastFrame;
    private bool waitForRelease;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        animator = GetComponentInChildren<Animator>();
        slashStateHash = Animator.StringToHash(slashStateName);
    }

    private void OnEnable() => attackAction?.action.Enable();
    private void OnDisable() => attackAction?.action.Disable();

    private void Update()
    {
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        bool pressed = attackAction != null && attackAction.action.IsPressed();

        // 커서가 방금 다시 잠겼다면(그 클릭 포함) 버튼을 한 번 뗄 때까지 공격하지 않음
        if (locked && !wasLockedLastFrame) waitForRelease = true;
        wasLockedLastFrame = locked;
        if (waitForRelease && !pressed) waitForRelease = false;

        if (swingTimer > 0f)
        {
            float elapsedBefore = swingDuration - swingTimer;
            swingTimer -= Time.deltaTime;
            float elapsed = swingDuration - swingTimer;

            if (hitPending && elapsedBefore < hitDelay && elapsed >= hitDelay)
            {
                hitPending = false;
                OnSwingHit?.Invoke(transform.position, transform.forward, innerReach, reach, arcAngle);
            }

            if (swingTimer > 0f) return;
            EndSwing();
        }

        // 꾹 누르고 있으면 휘두르기가 끝나는 대로 계속 벤다
        if (locked && pressed && !waitForRelease) StartSwing();
    }

    private void StartSwing()
    {
        movement.FaceDirection(movement.CameraForward);
        movement.LockRotation = true;
        movement.SpeedMultiplier = moveSpeedWhileSwinging;
        movement.SprintBlocked = true;

        if (animator != null)
        {
            // 연속 베기: 이미 Slash 상태(또는 Slash에서 빠져나가는 중)면 처음부터 다시 재생
            bool inSlash = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == slashStateHash
                           || animator.GetNextAnimatorStateInfo(0).shortNameHash == slashStateHash;
            if (inSlash) animator.Play(slashStateHash, 0, 0f);
            else animator.CrossFadeInFixedTime(slashStateHash, crossFadeTime);
        }

        swingTimer = swingDuration;
        hitPending = true;
    }

    private void EndSwing()
    {
        swingTimer = 0f;
        movement.LockRotation = false;
        movement.SpeedMultiplier = 1f;
        movement.SprintBlocked = false;
    }

    private void OnDrawGizmosSelected()
    {
        // Scene 뷰에서 베는 범위(호 모양) 표시
        Gizmos.color = new Color(0.4f, 1f, 0.3f, 0.8f);
        Vector3 center = transform.position + Vector3.up * 0.05f;
        float half = arcAngle * 0.5f;
        float inner = Mathf.Clamp(innerReach, 0f, reach);
        Vector3 Point(float angle, float r) => center + Quaternion.Euler(0f, angle, 0f) * transform.forward * r;

        DrawArcLine(Point, -half, half, reach);
        if (inner > 0f) DrawArcLine(Point, -half, half, inner);
        Gizmos.DrawLine(Point(-half, inner), Point(-half, reach));
        Gizmos.DrawLine(Point(half, inner), Point(half, reach));
    }

    private static void DrawArcLine(Func<float, float, Vector3> point, float from, float to, float r)
    {
        const int segments = 24;
        Vector3 prev = point(from, r);
        for (int i = 1; i <= segments; i++)
        {
            Vector3 p = point(Mathf.Lerp(from, to, i / (float)segments), r);
            Gizmos.DrawLine(prev, p);
            prev = p;
        }
    }
}
