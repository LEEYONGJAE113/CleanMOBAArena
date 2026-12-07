using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// B(Player/Recall)를 누르면 일정 시간(기본 8초) 동안 귀환을 시전하고, 끝나면 상점 지점으로 순간이동한다.
/// 움직이거나, 도구를 휘두르거나, 메뉴를 열거나, B를 다시 누르면 취소된다.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerRecall : MonoBehaviour
{
    public event Action OnRecallStarted;
    public event Action OnRecallCancelled;
    public event Action OnRecallCompleted;

    [Header("입력 (InputSystem_Actions의 Player/Recall, Player/Move)")]
    [SerializeField] private InputActionReference recallAction;
    [Tooltip("움직이면 귀환을 취소하기 위해 이동 입력을 확인")]
    [SerializeField] private InputActionReference moveAction;

    [Header("귀환")]
    [Tooltip("돌아갈 상점 지점")]
    [SerializeField] private ShopZone home;
    [Tooltip("귀환에 걸리는 시간 (초)")]
    [SerializeField] private float recallTime = 8f;

    [Header("카메라 (비워두면 자동)")]
    [Tooltip("Cinemachine이 따라가는 대상 (CameraTarget). 순간이동 시 카메라가 쓸려 오지 않게 함")]
    [SerializeField] private Transform cameraTarget;

    /// <summary>귀환 시간 배율 (특수효과 '빠른 귀환' 등에서 1보다 작게)</summary>
    public float RecallTimeMultiplier { get; set; } = 1f;
    /// <summary>귀환 시간에서 빼는 초 (특수효과 '빠른 귀환')</summary>
    public float RecallTimeReduction { get; set; }

    public bool IsRecalling { get; private set; }
    /// <summary>실제 귀환 시간. 최소 1초</summary>
    public float Duration => Mathf.Max(1f, recallTime * RecallTimeMultiplier - RecallTimeReduction);
    /// <summary>0 → 1</summary>
    public float Progress => IsRecalling ? Mathf.Clamp01(timer / Duration) : 0f;
    public float Remaining => IsRecalling ? Mathf.Max(0f, Duration - timer) : 0f;

    private CharacterController controller;
    private PlayerToolHolder holder;
    private float timer;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        holder = GetComponent<PlayerToolHolder>();
        if (cameraTarget == null) cameraTarget = transform;
    }

    private void OnEnable()
    {
        recallAction?.action.Enable();
        moveAction?.action.Enable();
    }

    private void OnDisable()
    {
        recallAction?.action.Disable();
        if (IsRecalling) Cancel();
    }

    private void Update()
    {
        bool pressed = recallAction != null && recallAction.action.WasPressedThisFrame();

        if (!IsRecalling)
        {
            if (pressed && CanStart()) Begin();
            return;
        }

        // 취소 조건: B를 다시 누름 / 움직임 / 도구 사용 / 메뉴 열림
        if (pressed || IsMoving() || IsToolBusy() || UIState.MenuOpen)
        {
            Cancel();
            return;
        }

        timer += Time.deltaTime;
        if (timer >= Duration) Complete();
    }

    private bool CanStart()
    {
        if (home == null)
        {
            Debug.LogWarning("[PlayerRecall] 돌아갈 상점 지점(home)이 비어 있습니다.", this);
            return false;
        }
        return !UIState.MenuOpen && !IsMoving() && !IsToolBusy();
    }

    private bool IsMoving() =>
        moveAction != null && moveAction.action.ReadValue<Vector2>().sqrMagnitude > 0.01f;

    private bool IsToolBusy() =>
        holder != null && holder.CurrentTool != null && holder.CurrentTool.IsBusy;

    private void Begin()
    {
        IsRecalling = true;
        timer = 0f;
        OnRecallStarted?.Invoke();
    }

    public void Cancel()
    {
        if (!IsRecalling) return;
        IsRecalling = false;
        timer = 0f;
        OnRecallCancelled?.Invoke();
    }

    private void Complete()
    {
        IsRecalling = false;
        timer = 0f;

        Vector3 oldTargetPos = cameraTarget.position;

        // CharacterController가 켜져 있으면 위치를 직접 바꿀 수 없어서 잠깐 끔
        controller.enabled = false;
        transform.SetPositionAndRotation(home.RecallPosition, home.RecallRotation);
        controller.enabled = true;

        // 카메라가 맵을 가로질러 쓸려 오지 않고 바로 따라붙게 알림
        CinemachineCore.OnTargetObjectWarped(cameraTarget, cameraTarget.position - oldTargetPos);

        OnRecallCompleted?.Invoke();
    }
}
