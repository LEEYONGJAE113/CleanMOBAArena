using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상점의 도구 페이지: 지금 든 도구와 다음 단계 도구를 보여 주고, 다음 단계를 산다.
/// 마지막 단계면 다음 단계 묶음을 숨기고 "최고 단계"를 표시한다.
/// </summary>
public class ToolShopUI : MonoBehaviour
{
    [SerializeField] private PlayerLoadout loadout;
    [SerializeField] private MossCollector collector;

    [Header("지금 도구")]
    [SerializeField] private TMP_Text currentNameText;
    [SerializeField] private TMP_Text currentStatsText;

    [Header("다음 도구")]
    [Tooltip("다음 단계 표시 묶음 (최고 단계면 숨김)")]
    [SerializeField] private GameObject nextGroup;
    [SerializeField] private TMP_Text nextNameText;
    [SerializeField] private TMP_Text nextDescriptionText;
    [SerializeField] private TMP_Text nextStatsText;
    [SerializeField] private Button buyButton;
    [SerializeField] private TMP_Text buyButtonText;

    [Header("최고 단계일 때 (선택)")]
    [Tooltip("최고 단계일 때 켜질 안내 (예: \"최고 단계\" 텍스트)")]
    [SerializeField] private GameObject maxTierGroup;

    [Header("표시 형식")]
    [SerializeField] private string priceFormat = "{0} 이끼";

    private void Awake()
    {
        if (buyButton != null) buyButton.onClick.AddListener(Buy);
    }

    private void OnEnable() => Refresh();
    private void Update() => Refresh();

    private void Buy()
    {
        if (loadout != null && loadout.TryBuyNext()) Refresh();
    }

    private void Refresh()
    {
        if (loadout == null) return;

        ToolItem cur = loadout.Current;
        ToolItem next = loadout.Next;

        SetText(currentNameText, cur != null ? cur.displayName : "-");
        SetText(currentStatsText, StatsOf(cur));

        bool hasNext = next != null;
        if (nextGroup != null && nextGroup.activeSelf != hasNext) nextGroup.SetActive(hasNext);
        if (maxTierGroup != null && maxTierGroup.activeSelf == hasNext) maxTierGroup.SetActive(!hasNext);
        if (!hasNext) return;

        SetText(nextNameText, next.displayName);
        SetText(nextDescriptionText, next.description);
        SetText(nextStatsText, StatsOf(next));
        SetText(buyButtonText, string.Format(priceFormat, next.price));
        if (buyButton != null) buyButton.interactable = loadout.CanBuyNext();
    }

    private static string StatsOf(ToolItem item) =>
        item != null && item.toolPrefab != null ? item.toolPrefab.GetStatsText() : "";

    private static void SetText(TMP_Text t, string s)
    {
        if (t != null && t.text != s) t.text = s;
    }
}
