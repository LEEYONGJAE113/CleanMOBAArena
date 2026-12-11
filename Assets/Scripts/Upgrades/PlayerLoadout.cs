using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 도구 단계(예: 낫 5단계)를 관리한다. Player에 붙인다.
/// 첫 단계는 시작할 때 들고, 상점에서 바로 다음 단계만 순서대로 살 수 있으며 사면 즉시 바꿔 든다.
/// (이게 붙어 있으면 PlayerToolHolder의 Starting Tool 대신 이 목록의 현재 단계를 든다)
/// </summary>
[RequireComponent(typeof(PlayerToolHolder), typeof(MossCollector))]
public class PlayerLoadout : MonoBehaviour
{
    /// <summary>도구 단계가 바뀌었을 때 호출 (새 단계 번호, 0부터)</summary>
    public event Action<int> OnTierChanged;

    [Tooltip("도구 단계 목록 (위에서부터 1단계, 2단계 …)")]
    [SerializeField] private ToolItem[] tiers;
    [Tooltip("시작 단계 (0 = 첫 단계). 테스트용으로 바꿔 볼 수 있음")]
    [SerializeField] private int startTier;

    public IReadOnlyList<ToolItem> Tiers => tiers;
    public int CurrentTier { get; private set; }
    public bool HasTiers => tiers != null && tiers.Length > 0;

    public ToolItem Current => HasTiers ? tiers[CurrentTier] : null;
    public ToolItem Next => HasTiers && CurrentTier + 1 < tiers.Length ? tiers[CurrentTier + 1] : null;
    public bool IsMaxTier => Next == null;

    // 다른 스크립트가 이 컴포넌트의 Awake보다 먼저 불러도 괜찮게 필요할 때 찾음
    private PlayerToolHolder holderCache;
    private MossCollector collectorCache;
    private PlayerToolHolder holder => holderCache != null ? holderCache : holderCache = GetComponent<PlayerToolHolder>();
    private MossCollector collector => collectorCache != null ? collectorCache : collectorCache = GetComponent<MossCollector>();

    private void Awake()
    {
        CurrentTier = HasTiers ? Mathf.Clamp(startTier, 0, tiers.Length - 1) : 0;
    }

    public bool CanBuyNext() => Next != null && collector.CurrentMoss >= Next.price;

    /// <summary>이끼를 내고 다음 단계로 올려 바로 바꿔 든다. 성공하면 true</summary>
    public bool TryBuyNext()
    {
        ToolItem next = Next;
        if (next == null || next.toolPrefab == null) return false;
        if (!collector.TrySpend(next.price)) return false;

        CurrentTier++;
        holder.Equip(next.toolPrefab);
        OnTierChanged?.Invoke(CurrentTier);
        return true;
    }
}
