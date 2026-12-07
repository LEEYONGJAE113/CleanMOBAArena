using UnityEngine;

/// <summary>
/// 상점에서 파는 도구 한 단계의 데이터 (에셋 파일).
/// Project 창 우클릭 → Create → CleanMOBA → Tool Item 으로 만든다.
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Tool Item", fileName = "ToolItem")]
public class ToolItem : ScriptableObject
{
    public string displayName = "도구";
    [TextArea] public string description;
    [Tooltip("구매 가격 (이끼). 첫 단계(기본 지급)는 무시됨")]
    [Min(0)] public int price = 100;
    [Tooltip("손에 들 도구 프리팹 (루트에 ScytheTool 등 Tool이 붙은 것)")]
    public Tool toolPrefab;
}
