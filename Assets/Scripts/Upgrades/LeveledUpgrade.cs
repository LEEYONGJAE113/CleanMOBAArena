using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 레벨제로 사는 상점 항목의 공통 데이터 (능력치 업그레이드, 특수효과).
/// 비용 = 기본 비용 × 비용 배율^(현재 레벨). 최대 레벨 1이면 "한 번 사면 끝".
/// </summary>
public abstract class LeveledUpgrade : ScriptableObject
{
    [Tooltip("상점에 표시될 이름")]
    public string displayName = "Upgrade";
    [TextArea] public string description;

    [Header("레벨 / 비용")]
    [Tooltip("1이면 한 번 사면 끝")]
    [Min(1)] public int maxLevel = 5;
    [Tooltip("Lv0 → Lv1 비용")]
    public float baseCost = 30f;
    [Tooltip("레벨이 오를 때마다 비용에 곱해지는 값")]
    public float costMultiplier = 1.5f;

    /// <summary>지금 레벨에서 다음 레벨로 올리는 비용 (정수로 반올림)</summary>
    public int GetCost(int currentLevel) =>
        Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, currentLevel));

    /// <summary>해당 레벨일 때의 효과를 짧은 글자로 (예: "+20%", "-2초")</summary>
    public abstract string GetValueText(int level);
}

/// <summary>레벨제 항목을 파는 곳 (PlayerStats, PlayerEffects). 상점 줄 UI가 이걸 통해 표시·구매한다.</summary>
public interface IUpgradeShop
{
    IReadOnlyList<LeveledUpgrade> Items { get; }
    int GetLevel(LeveledUpgrade item);
    bool IsMaxed(LeveledUpgrade item);
    /// <summary>다음 레벨 비용 (최대 레벨이면 0)</summary>
    int GetNextCost(LeveledUpgrade item);
    bool CanBuy(LeveledUpgrade item);
    /// <summary>이끼를 내고 한 레벨 올린다. 성공하면 true</summary>
    bool TryBuy(LeveledUpgrade item);
}
