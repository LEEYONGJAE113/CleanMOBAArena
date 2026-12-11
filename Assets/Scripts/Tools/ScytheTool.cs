using System;
using UnityEngine;

/// <summary>
/// 낫: 버튼을 누르면 카메라 방향으로 몸을 돌려 휘두르고, 타격 순간 호 모양으로 이끼를 지운다.
/// 꾹 누르고 있으면 휘두르기가 끝나는 대로 계속 벤다. 휘두르는 동안 느리게 이동하고 달릴 수 없다.
/// (예전 PlayerAttack의 기능을 도구로 옮긴 것)
/// </summary>
public class ScytheTool : Tool
{
    [Header("애니메이션")]
    [Tooltip("PlayerAnimator 안의 베기 상태 이름")]
    [SerializeField] private string slashStateName = "Slash";
    [SerializeField] private float crossFadeTime = 0.1f;
    [Tooltip("Slash 상태의 Speed Multiplier로 연결한 Animator float 파라미터 이름 (속도 증가 업그레이드용). 없으면 무시")]
    [SerializeField] private string slashSpeedParameter = "SlashSpeed";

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

    // 낫 자체의 기본 수치 (업그레이드 배율 적용 전)
    public float InnerReach { get => innerReach; set => innerReach = value; }
    public float Reach { get => reach; set => reach = value; }
    public float ArcAngle { get => arcAngle; set => arcAngle = value; }
    public override bool IsBusy => swingTimer > 0f;

    [Header("상점 표시")]
    [Tooltip("{0} = 안쪽 거리, {1} = 바깥 거리, {2} = 각도")]
    [SerializeField] private string statsFormat = "범위 {0:0.0}~{1:0.0}m / 각도 {2:0}°";

    public override string GetStatsText() => string.Format(statsFormat, innerReach, reach, arcAngle);

    // 실제로 쓰이는 수치 (범위 증가 업그레이드 배율 적용)
    // 호의 가운데 거리는 그대로 두고, 두께만 앞뒤로 늘린다 (안쪽은 0 아래로 안 내려감)
    private float MidReach => (innerReach + reach) * 0.5f;
    private float EffectiveHalfWidth => (reach - innerReach) * 0.5f * StatMultiplier(StatType.Range);
    private float EffectiveInnerReach => Mathf.Max(0f, MidReach - EffectiveHalfWidth);
    private float EffectiveReach => MidReach + EffectiveHalfWidth;

    private int slashStateHash;
    private int slashSpeedHash;
    private bool hasSlashSpeedParam;
    private bool paramChecked;
    private float swingTimer;
    private float currentSwingDuration; // 이번 휘두르기의 길이 (속도 증가 배율 적용)
    private float currentHitDelay;
    private bool hitPending;

    private void Awake()
    {
        slashStateHash = Animator.StringToHash(slashStateName);
        slashSpeedHash = Animator.StringToHash(slashSpeedParameter);
    }

    protected override void OnUnequip()
    {
        // 휘두르는 도중에 내려놓아도 이동 제한이 남지 않게
        if (IsBusy) EndSwing();
    }

    public override void OnUseHold()
    {
        if (!IsBusy) StartSwing();
    }

    public override void Tick()
    {
        if (swingTimer <= 0f) return;

        float elapsedBefore = currentSwingDuration - swingTimer;
        swingTimer -= Time.deltaTime;
        float elapsed = currentSwingDuration - swingTimer;

        if (hitPending && elapsedBefore < currentHitDelay && elapsed >= currentHitDelay)
        {
            hitPending = false;
            Transform body = Holder.transform;
            Holder.Collector.CleanArc(body.position, body.forward, EffectiveInnerReach, EffectiveReach, arcAngle);
        }

        if (swingTimer <= 0f) EndSwing();
    }

    public override bool TryGetPreview(out ToolPreview preview)
    {
        preview = new ToolPreview
        {
            center = Holder.transform.position,
            forward = Holder.Movement.CameraForward, // 다음에 벨 방향 = 카메라 정면
            innerRadius = EffectiveInnerReach,
            outerRadius = EffectiveReach,
            arcAngle = arcAngle,
            show = !IsBusy // 휘두르는 중에는 숨김
        };
        return true;
    }

    private void StartSwing()
    {
        PlayerMovement movement = Holder.Movement;
        movement.FaceDirection(movement.CameraForward);
        movement.LockRotation = true;
        movement.SpeedMultiplier = Mathf.Min(1f, moveSpeedWhileSwinging + movement.BusySpeedBonus);
        movement.SprintBlocked = true;

        // 속도 증가 업그레이드: 휘두르는 시간·타격 타이밍은 짧게, 애니메이션은 빠르게
        float speed = Mathf.Max(0.1f, StatMultiplier(StatType.UseSpeed));
        currentSwingDuration = swingDuration / speed;
        currentHitDelay = hitDelay / speed;

        Animator animator = Holder.Animator;
        if (animator != null)
        {
            if (!paramChecked)
            {
                paramChecked = true;
                foreach (var p in animator.parameters)
                    if (p.nameHash == slashSpeedHash && p.type == AnimatorControllerParameterType.Float)
                        hasSlashSpeedParam = true;
                if (!hasSlashSpeedParam)
                    Debug.LogWarning($"[ScytheTool] Animator에 float 파라미터 '{slashSpeedParameter}'가 없어 베기 애니메이션 속도는 그대로입니다.", this);
            }
            if (hasSlashSpeedParam) animator.SetFloat(slashSpeedHash, speed);

            // 연속 베기: 이미 Slash 상태(또는 Slash로 넘어가는 중)면 처음부터 다시 재생
            bool inSlash = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == slashStateHash
                           || animator.GetNextAnimatorStateInfo(0).shortNameHash == slashStateHash;
            if (inSlash) animator.Play(slashStateHash, 0, 0f);
            else animator.CrossFadeInFixedTime(slashStateHash, crossFadeTime);
        }

        swingTimer = currentSwingDuration;
        hitPending = true;
    }

    private void EndSwing()
    {
        swingTimer = 0f;
        PlayerMovement movement = Holder.Movement;
        movement.LockRotation = false;
        movement.SpeedMultiplier = 1f;
        movement.SprintBlocked = false;
    }

    private void OnDrawGizmosSelected()
    {
        // Scene 뷰에서 베는 범위(호 모양) 표시. 플레이어 손에 있으면 플레이어 기준
        var holder = Holder != null ? Holder : GetComponentInParent<PlayerToolHolder>();
        Transform body = holder != null ? holder.transform : transform;

        Gizmos.color = new Color(0.4f, 1f, 0.3f, 0.8f);
        Vector3 center = body.position + Vector3.up * 0.05f;
        Vector3 fwd = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
        float half = arcAngle * 0.5f;
        float inner = Mathf.Clamp(innerReach, 0f, reach);
        Vector3 Point(float angle, float r) => center + Quaternion.Euler(0f, angle, 0f) * fwd * r;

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
