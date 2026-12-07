using UnityEngine;

/// <summary>
/// 특수효과: 귀환 시간 단축. 레벨당 secondsPerLevel초씩 빨라진다.
/// Project 창 우클릭 → Create → CleanMOBA → Effects → Recall Time 으로 만든다.
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Effects/Recall Time", fileName = "Effect_RecallTime")]
public class RecallTimeEffect : SpecialEffect
{
    [Header("효과")]
    [Tooltip("레벨당 줄어드는 귀환 시간 (초)")]
    public float secondsPerLevel = 1f;

    private void Reset()
    {
        displayName = "빠른 귀환";
        maxLevel = 4;
        baseCost = 200f;
        costMultiplier = 1.5f;
    }

    public override void Apply(PlayerEffects owner, int level)
    {
        if (owner.Recall != null) owner.Recall.RecallTimeReduction = secondsPerLevel * level;
    }

    public override string GetValueText(int level) => $"-{secondsPerLevel * level:0.#}초";
}
