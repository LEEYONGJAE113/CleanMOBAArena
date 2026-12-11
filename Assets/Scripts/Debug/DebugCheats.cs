using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 테스트용 단축키. 에디터와 Development Build에서만 동작하고, 일반 빌드에서는 아무것도 안 한다.
///  - 이끼 추가 키 (기본 F1): 이끼 +amount
/// Player 또는 아무 오브젝트에 붙인다.
/// </summary>
public class DebugCheats : MonoBehaviour
{
    [Tooltip("이끼를 받을 MossCollector (비워두면 씬에서 자동으로 찾음)")]
    [SerializeField] private MossCollector collector;

    [Header("이끼 추가")]
    [SerializeField] private Key addMossKey = Key.F1;
    [SerializeField] private float addMossAmount = 1000f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Awake()
    {
        if (collector == null) collector = FindAnyObjectByType<MossCollector>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || collector == null) return;

        if (keyboard[addMossKey].wasPressedThisFrame)
        {
            collector.DebugAddMoss(addMossAmount);
            Debug.Log($"[DebugCheats] 이끼 +{addMossAmount} (현재 {collector.CurrentMoss:0.#})");
        }
    }
#endif
}
