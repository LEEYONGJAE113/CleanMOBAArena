using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어가 산 특수효과와 레벨을 관리한다. Player에 붙인다.
/// 효과를 사면 이끼를 내고 레벨을 올린 뒤 그 효과의 Apply를 부른다.
/// 효과 쪽에서 쓰라고 플레이어의 주요 컴포넌트를 모아 둔다.
/// </summary>
[RequireComponent(typeof(MossCollector))]
public class PlayerEffects : MonoBehaviour, IUpgradeShop
{
    /// <summary>특수효과를 샀을 때 호출</summary>
    public event Action OnEffectsChanged;

    [Tooltip("상점에 나올 특수효과 목록 (이 순서대로 표시)")]
    [SerializeField] private SpecialEffect[] effects;

    public IReadOnlyList<LeveledUpgrade> Items => effects;

    // 효과에서 쓰는 플레이어 컴포넌트들 (없으면 null)
    public MossCollector Collector => Get(ref collector);
    public PlayerStats Stats => Get(ref stats);
    public PlayerRecall Recall => Get(ref recall);
    public PlayerMovement Movement => Get(ref movement);
    public PlayerToolHolder ToolHolder => Get(ref toolHolder);

    private MossCollector collector;
    private PlayerStats stats;
    private PlayerRecall recall;
    private PlayerMovement movement;
    private PlayerToolHolder toolHolder;

    private readonly Dictionary<LeveledUpgrade, int> levels = new();

    private T Get<T>(ref T cache) where T : Component
    {
        if (cache == null) cache = GetComponent<T>();
        return cache;
    }

    public int GetLevel(LeveledUpgrade effect) =>
        effect != null && levels.TryGetValue(effect, out int lv) ? lv : 0;

    public bool IsMaxed(LeveledUpgrade effect) => GetLevel(effect) >= effect.maxLevel;

    public int GetNextCost(LeveledUpgrade effect) =>
        IsMaxed(effect) ? 0 : effect.GetCost(GetLevel(effect));

    public bool CanBuy(LeveledUpgrade effect) =>
        effect != null && !IsMaxed(effect) && Collector.CurrentMoss >= GetNextCost(effect);

    public bool TryBuy(LeveledUpgrade item)
    {
        if (item is not SpecialEffect effect || IsMaxed(effect)) return false;
        if (!Collector.TrySpend(GetNextCost(effect))) return false;

        int level = GetLevel(effect) + 1;
        levels[effect] = level;
        effect.Apply(this, level);
        OnEffectsChanged?.Invoke();
        return true;
    }
}
