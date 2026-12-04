using UnityEngine;

/// <summary>업그레이드로 올릴 수 있는 능력치 종류</summary>
public enum StatType
{
    MoveSpeed, // 이동속도
    Range,     // 범위 증가 (도구 범위)
    UseSpeed,  // 속도 증가 (휘두르기 등 도구 사용 속도)
    MossGain   // 이끼 획득량
}

/// <summary>
/// 능력치 업그레이드 한 항목의 데이터 (에셋 파일).
/// Project 창 우클릭 → Create → CleanMOBA → Stat Upgrade 로 만든다.
/// 비용 = 기본 비용 × 비용 배율^(현재 레벨)
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Stat Upgrade", fileName = "StatUpgrade")]
public class StatUpgrade : ScriptableObject
{
    [Tooltip("상점에 표시될 이름 (한글 폰트 넣기 전까지는 영어)")]
    public string displayName = "Upgrade";
    [TextArea] public string description;

    [Header("효과")]
    public StatType stat;
    [Tooltip("레벨당 증가량. 0.1 = +10%")]
    public float valuePerLevel = 0.1f;
    [Min(1)] public int maxLevel = 5;

    [Header("비용")]
    [Tooltip("Lv0 → Lv1 비용")]
    public float baseCost = 30f;
    [Tooltip("레벨이 오를 때마다 비용에 곱해지는 값")]
    public float costMultiplier = 1.5f;

    /// <summary>지금 레벨에서 다음 레벨로 올리는 비용 (정수로 반올림)</summary>
    public int GetCost(int currentLevel) =>
        Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, currentLevel));
}
