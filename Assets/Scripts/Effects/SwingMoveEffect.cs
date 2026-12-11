using UnityEngine;

/// <summary>
/// 특수효과: 휘두르며 이동. 도구를 휘두르는 동안 느려지는 정도가 줄어든다.
/// 레벨당 bonusPerLevel만큼 휘두르는 중 이동속도 배율에 더해진다 (낫 기본 0.35 → 1레벨 0.45 …, 최대 1).
/// Project 창 우클릭 → Create → CleanMOBA → Effects → Swing Move 로 만든다.
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Effects/Swing Move", fileName = "Effect_SwingMove")]
public class SwingMoveEffect : SpecialEffect
{
    [Header("효과")]
    [Tooltip("레벨당 휘두르는 중 이동속도 증가 (0.1 = 원래 속도의 10%만큼 더 빠르게)")]
    public float bonusPerLevel = 0.1f;

    private void Reset()
    {
        displayName = "휘두르며 이동";
        maxLevel = 4;
        baseCost = 250f;
        costMultiplier = 1.5f;
    }

    public override void Apply(PlayerEffects owner, int level)
    {
        if (owner.Movement != null) owner.Movement.BusySpeedBonus = bonusPerLevel * level;
    }

    public override string GetValueText(int level) => $"+{bonusPerLevel * level * 100f:0.#}%";
}
