using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 상점 패널 안에서 PlayerStats의 업그레이드 목록만큼 줄(UpgradeRowUI 프리팹)을 만들어 세로로 쌓는다.
/// 상점이 열려 있는 동안 매 프레임 갱신해서, 이끼가 모자라면 구매 버튼이 꺼진다.
/// Content 오브젝트에는 Vertical Layout Group을 붙여 두면 줄이 자동 정렬된다.
/// </summary>
public class ShopUpgradeList : MonoBehaviour
{
    [SerializeField] private PlayerStats stats;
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

    private void Build()
    {
        built = true;
        if (stats == null || rowPrefab == null)
        {
            Debug.LogWarning("[ShopUpgradeList] Stats 또는 Row Prefab이 비어 있습니다.", this);
            return;
        }

        Transform parent = content != null ? content : transform;
        foreach (var up in stats.Upgrades)
        {
            if (up == null) continue;
            UpgradeRowUI row = Instantiate(rowPrefab, parent, false);
            row.Setup(stats, up);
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
