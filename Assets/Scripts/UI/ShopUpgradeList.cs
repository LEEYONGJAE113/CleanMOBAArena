using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 상점 페이지 안에서 레벨제 항목 목록만큼 줄(UpgradeRowUI 프리팹)을 만들어 세로로 쌓는다.
/// Source에는 Player를 넣고 Source Type으로 무엇을 보여 줄지 고른다 (능력치 / 특수효과).
/// 페이지가 보이는 동안 매 프레임 갱신해서, 이끼가 모자라면 구매 버튼이 꺼진다.
/// Content 오브젝트에는 Vertical Layout Group을 붙여 두면 줄이 자동 정렬된다.
/// </summary>
public class ShopUpgradeList : MonoBehaviour
{
    public enum SourceType { Stats, Effects }

    [Tooltip("Player (PlayerStats / PlayerEffects가 붙은 오브젝트)")]
    [FormerlySerializedAs("stats")]
    [SerializeField] private Component source;
    [Tooltip("이 목록에 보여 줄 것")]
    [SerializeField] private SourceType sourceType = SourceType.Stats;
    [Tooltip("한 줄 프리팹 (UpgradeRowUI가 붙은 것)")]
    [SerializeField] private UpgradeRowUI rowPrefab;
    [Tooltip("줄들이 들어갈 부모 (Vertical Layout Group). 비워두면 이 오브젝트")]
    [SerializeField] private Transform content;

    private readonly List<UpgradeRowUI> rows = new();
    private bool built;

    // 씬 시작 시 다른 오브젝트 초기화가 끝난 뒤에 만들도록 Start에서 처음 생성
    private void Start()
    {
        if (!built) Build();
        RefreshAll();
    }

    private void OnEnable()
    {
        if (built) RefreshAll();
    }

    private IUpgradeShop FindShop()
    {
        if (source == null) return null;
        return sourceType == SourceType.Stats
            ? source.GetComponent<PlayerStats>()
            : source.GetComponent<PlayerEffects>();
    }

    private void Build()
    {
        built = true;
        IUpgradeShop shop = FindShop();
        if (shop == null || rowPrefab == null)
        {
            Debug.LogWarning($"[ShopUpgradeList] Source({sourceType})를 찾지 못했거나 Row Prefab이 비어 있습니다.", this);
            return;
        }

        Transform parent = content != null ? content : transform;
        foreach (var item in shop.Items)
        {
            if (item == null) continue;
            UpgradeRowUI row = Instantiate(rowPrefab, parent, false);
            row.Setup(shop, item);
            rows.Add(row);
        }
    }

    private void Update() => RefreshAll();

    private void RefreshAll()
    {
        foreach (var row in rows)
            if (row != null) row.Refresh();
    }
}
