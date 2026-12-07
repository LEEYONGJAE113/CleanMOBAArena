using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이어가 손에 든 도구를 관리한다.
///  - 시작할 때 startingTool 프리팹을 ToolSocket에 꽂는다 (나중에 Equip으로 교체 가능)
///  - 공격 버튼 입력을 지금 든 도구에 넘겨준다
///  - 커서를 다시 잠그는 클릭으로는 도구가 사용되지 않게 막는다
/// </summary>
[RequireComponent(typeof(PlayerMovement), typeof(MossCollector))]
public class PlayerToolHolder : MonoBehaviour
{
    /// <summary>도구가 바뀌었을 때 호출 (새 도구, 없으면 null)</summary>
    public event Action<Tool> OnToolChanged;

    [Header("입력 (InputSystem_Actions의 Player/Attack)")]
    [SerializeField] private InputActionReference useAction;

    [Header("도구")]
    [Tooltip("오른손 뼈 밑의 ToolSocket")]
    [SerializeField] private Transform toolSocket;
    [Tooltip("시작할 때 들 도구 프리팹. 비워두면 소켓에 이미 꽂혀 있는 도구를 사용")]
    [SerializeField] private Tool startingTool;

    public Tool CurrentTool { get; private set; }
    public PlayerMovement Movement { get; private set; }
    public MossCollector Collector { get; private set; }
    public Animator Animator { get; private set; }
    /// <summary>능력치 업그레이드 (없으면 null)</summary>
    public PlayerStats Stats { get; private set; }

    private bool wasLockedLastFrame;
    private bool waitForRelease;
    private bool usingTool;

    private void Awake()
    {
        Movement = GetComponent<PlayerMovement>();
        Collector = GetComponent<MossCollector>();
        Animator = GetComponentInChildren<Animator>();
        Stats = GetComponent<PlayerStats>();
    }

    private void OnEnable() => useAction?.action.Enable();
    private void OnDisable() => useAction?.action.Disable();

    private void Start()
    {
        Tool existing = toolSocket != null ? toolSocket.GetComponentInChildren<Tool>() : null;

        // 도구 단계 목록(PlayerLoadout)이 있으면 그 현재 단계를 듦
        var loadout = GetComponent<PlayerLoadout>();
        Tool firstTool = loadout != null && loadout.Current != null && loadout.Current.toolPrefab != null
            ? loadout.Current.toolPrefab
            : startingTool;

        if (firstTool != null)
        {
            // 씬에서 미리 꽂아둔 도구가 있으면 치우고 프리팹으로 새로 꽂음
            if (existing != null) Destroy(existing.gameObject);
            Equip(firstTool);
        }
        else if (existing != null)
        {
            CurrentTool = existing;
            existing.Equip(this);
            OnToolChanged?.Invoke(existing);
        }
    }

    /// <summary>도구 프리팹을 손에 꽂는다. 들고 있던 도구는 제거된다. null이면 맨손.</summary>
    public void Equip(Tool toolPrefab)
    {
        if (CurrentTool != null)
        {
            if (usingTool) CurrentTool.OnUseEnd();
            usingTool = false;
            CurrentTool.Unequip();
            Destroy(CurrentTool.gameObject);
            CurrentTool = null;
        }

        if (toolPrefab != null && toolSocket != null)
        {
            Tool tool = Instantiate(toolPrefab, toolSocket, false);
            tool.name = toolPrefab.name; // "(Clone)" 없이
            CurrentTool = tool;
            tool.Equip(this);
        }

        OnToolChanged?.Invoke(CurrentTool);
    }

    private void Update()
    {
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        bool pressed = useAction != null && useAction.action.IsPressed();

        // 커서가 방금 다시 잠겼다면(그 클릭 포함) 버튼을 한 번 뗄 때까지 사용하지 않음
        if (locked && !wasLockedLastFrame) waitForRelease = true;
        wasLockedLastFrame = locked;
        if (waitForRelease && !pressed) waitForRelease = false;

        Tool tool = CurrentTool;
        if (tool == null) return;

        tool.Tick();

        bool wantUse = locked && pressed && !waitForRelease;
        if (wantUse)
        {
            if (!usingTool)
            {
                usingTool = true;
                tool.OnUseStart();
            }
            tool.OnUseHold();
        }
        else if (usingTool)
        {
            usingTool = false;
            tool.OnUseEnd();
        }
    }
}
