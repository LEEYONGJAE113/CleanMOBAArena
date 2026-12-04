using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어의 능력치 업그레이드 레벨을 보관하고, 능력치별 최종 배율을 계산한다. Player에 붙인다.
/// 다른 스크립트는 GetMultiplier(StatType.X)로 배율을 읽어 간다 (1 = 기본).
/// </summary>
[RequireComponent(typeof(MossCollector))]
public class PlayerStats : MonoBehaviour
{
    /// <summary>업그레이드를 사서 능력치가 바뀌었을 때 호출</summary>
    public event Action OnStatsChanged;

    [Tooltip("상점에 나올 능력치 업그레이드 목록 (이 순서대로 표시)")]
    [SerializeField] private StatUpgrade[] upgrades;

    public IReadOnlyList<StatUpgrade> Upgrades => upgrades;

    private readonly Dictionary<StatUpgrade, int> levels = new();
    private readonly float[] cachedMultipliers = CreateDefaultMultipliers();
    private MossCollector collectorCache;
    // 다른 스크립트가 이 컴포넌트의 Awake보다 먼저 불러도 괜찮게 필요할 때 찾음
    private MossCollector collector => collectorCache != null ? collectorCache : collectorCache = GetComponent<MossCollector>();

    private void Awake() => Recalculate();

    public int GetLevel(StatUpgrade upgrade) =>
        upgrade != null && levels.TryGetValue(upgrade, out int lv) ? lv : 0;

    public bool IsMaxed(StatUpgrade upgrade) => GetLevel(upgrade) >= upgrade.maxLevel;

    /// <summary>다음 레벨 비용 (최대 레벨이면 0)</summary>
    public int GetNextCost(StatUpgrade upgrade) =>
        IsMaxed(upgrade) ? 0 : upgrade.GetCost(GetLevel(upgrade));

    public bool CanBuy(StatUpgrade upgrade) =>
        upgrade != null && !IsMaxed(upgrade) && collector.CurrentMoss >= GetNextCost(upgrade);

    /// <summary>이끼를 내고 한 레벨 올린다. 성공하면 true</summary>
    public bool TryBuy(StatUpgrade upgrade)
    {
        if (upgrade == null || IsMaxed(upgrade)) return false;
        if (!collector.TrySpend(GetNextCost(upgrade))) return false;

        levels[upgrade] = GetLevel(upgrade) + 1;
        Recalculate();
        OnStatsChanged?.Invoke();
        return true;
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
        if (upgrades == null) return;

        // 같은 능력치의 업그레이드는 더해서 적용 (+10% 두 개 = +20%)
        foreach (var up in upgrades)
            if (up != null)
                cachedMultipliers[(int)up.stat] += up.valuePerLevel * GetLevel(up);
        // (나중에 특수효과 "모든 능력치 상승" 같은 추가 배율을 여기서 곱한다)
    }
}
