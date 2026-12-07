using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어의 능력치 업그레이드 레벨을 보관하고, 능력치별 최종 배율을 계산한다. Player에 붙인다.
/// 다른 스크립트는 GetMultiplier(StatType.X)로 배율을 읽어 간다 (1 = 기본).
/// 특수효과 등은 SetBonus로 추가 배율을 넣을 수 있다.
/// </summary>
[RequireComponent(typeof(MossCollector))]
public class PlayerStats : MonoBehaviour, IUpgradeShop
{
    /// <summary>업그레이드를 사거나 보너스가 바뀌어 능력치가 바뀌었을 때 호출</summary>
    public event Action OnStatsChanged;

    [Tooltip("상점에 나올 능력치 업그레이드 목록 (이 순서대로 표시)")]
    [SerializeField] private StatUpgrade[] upgrades;

    public IReadOnlyList<StatUpgrade> Upgrades => upgrades;
    IReadOnlyList<LeveledUpgrade> IUpgradeShop.Items => upgrades;

    private readonly Dictionary<LeveledUpgrade, int> levels = new();
    private readonly float[] cachedMultipliers = CreateDefaultMultipliers();
    // 특수효과 등에서 넣는 추가 배율: (출처, 능력치) → 배율. 같은 출처가 다시 넣으면 덮어씀
    private readonly Dictionary<(object source, StatType stat), float> bonuses = new();

    private MossCollector collectorCache;
    // 다른 스크립트가 이 컴포넌트의 Awake보다 먼저 불러도 괜찮게 필요할 때 찾음
    private MossCollector collector => collectorCache != null ? collectorCache : collectorCache = GetComponent<MossCollector>();

    private void Awake() => Recalculate();

    public int GetLevel(LeveledUpgrade upgrade) =>
        upgrade != null && levels.TryGetValue(upgrade, out int lv) ? lv : 0;

    public bool IsMaxed(LeveledUpgrade upgrade) => GetLevel(upgrade) >= upgrade.maxLevel;

    public int GetNextCost(LeveledUpgrade upgrade) =>
        IsMaxed(upgrade) ? 0 : upgrade.GetCost(GetLevel(upgrade));

    public bool CanBuy(LeveledUpgrade upgrade) =>
        upgrade != null && !IsMaxed(upgrade) && collector.CurrentMoss >= GetNextCost(upgrade);

    public bool TryBuy(LeveledUpgrade upgrade)
    {
        if (upgrade == null || IsMaxed(upgrade)) return false;
        if (!collector.TrySpend(GetNextCost(upgrade))) return false;

        levels[upgrade] = GetLevel(upgrade) + 1;
        Recalculate();
        OnStatsChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 추가 배율을 넣는다 (예: 특수효과 "모든 능력치 상승" 1.1). 1이면 제거.
    /// 업그레이드 배율에 곱해진다.
    /// </summary>
    public void SetBonus(object source, StatType stat, float multiplier)
    {
        if (Mathf.Approximately(multiplier, 1f)) bonuses.Remove((source, stat));
        else bonuses[(source, stat)] = multiplier;
        Recalculate();
        OnStatsChanged?.Invoke();
    }

    /// <summary>능력치 최종 배율. 1 = 기본, 1.2 = +20%</summary>
    public float GetMultiplier(StatType stat) => cachedMultipliers[(int)stat];

    private static float[] CreateDefaultMultipliers()
    {
        var arr = new float[Enum.GetValues(typeof(StatType)).Length];
        for (int i = 0; i < arr.Length; i++) arr[i] = 1f;
        return arr;
    }

    private void Recalculate()
    {
        for (int i = 0; i < cachedMultipliers.Length; i++) cachedMultipliers[i] = 1f;

        // 같은 능력치의 업그레이드는 더해서 적용 (+10% 두 개 = +20%)
        if (upgrades != null)
            foreach (var up in upgrades)
                if (up != null)
                    cachedMultipliers[(int)up.stat] += up.valuePerLevel * GetLevel(up);

        // 특수효과 등의 추가 배율은 곱해서 적용
        foreach (var kv in bonuses)
            cachedMultipliers[(int)kv.Key.stat] *= kv.Value;
    }
}
