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
/// (이름·레벨·비용 칸은 공통 부모 LeveledUpgrade에 있음)
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Stat Upgrade", fileName = "StatUpgrade")]
public class StatUpgrade : LeveledUpgrade
{
    [Header("효과")]
    public StatType stat;
    [Tooltip("레벨당 증가량. 0.1 = +10%")]
    public float valuePerLevel = 0.1f;

    public override string GetValueText(int level) => $"+{valuePerLevel * level * 100f:0.#}%";
}
