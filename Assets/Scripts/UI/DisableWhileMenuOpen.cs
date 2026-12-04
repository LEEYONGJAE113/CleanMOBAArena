using UnityEngine;

/// <summary>
/// 메뉴(상점 등)가 열려 있는 동안 지정한 컴포넌트들을 꺼 둔다.
/// 예: CinemachineCamera의 Cinemachine Input Axis Controller를 넣으면 상점에서 마우스를 움직여도 카메라가 돌지 않는다.
/// </summary>
public class DisableWhileMenuOpen : MonoBehaviour
{
    [Tooltip("메뉴가 열려 있는 동안 끌 컴포넌트들")]
    [SerializeField] private Behaviour[] targets;

    private void OnEnable()
    {
        UIState.OnMenuChanged += Apply;
        Apply(UIState.MenuOpen);
    }

    private void OnDisable()
    {
        UIState.OnMenuChanged -= Apply;
        Apply(false);
    }

    private void Apply(bool menuOpen)
    {
        if (targets == null) return;
        foreach (var b in targets)
            if (b != null) b.enabled = !menuOpen;
    }
}
