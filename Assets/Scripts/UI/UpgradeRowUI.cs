using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상점의 레벨제 항목 한 줄 (능력치 업그레이드, 특수효과 공용. 프리팹 루트에 붙임).
/// 이름 / 레벨 / 효과 / 비용 / 구매 버튼을 표시한다. ShopUpgradeList가 만들어서 채운다.
/// 최대 레벨 1(한 번 사면 끝)인 항목은 화살표 없이 효과만 보이고, 사면 "보유"로 바뀐다.
/// </summary>
public class UpgradeRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;
    [Tooltip("효과 표시 (예: +20% > +30%)")]
    [SerializeField] private TMP_Text effectText;
    [SerializeField] private Button buyButton;
    [Tooltip("구매 버튼 안의 글자 (비용 또는 최대)")]
    [SerializeField] private TMP_Text buyButtonText;

    [Header("표시 형식")]
    [SerializeField] private string levelFormat = "Lv {0}/{1}";
    [Tooltip("{0} = 지금 효과, {1} = 다음 레벨 효과")]
    [SerializeField] private string effectArrowFormat = "{0} > {1}";
    [SerializeField] private string costFormat = "{0}";
    [SerializeField] private string maxText = "MAX";

    [Header("한 번 사면 끝인 항목 (최대 레벨 1)")]
    [Tooltip("레벨 칸에 표시 (아직 안 삼)")]
    [SerializeField] private string singleNotOwnedText = "";
    [Tooltip("레벨 칸과 구매 버튼에 표시 (샀음)")]
    [SerializeField] private string singleOwnedText = "보유";

    private IUpgradeShop shop;
    private LeveledUpgrade item;

    public void Setup(IUpgradeShop owner, LeveledUpgrade data)
    {
        shop = owner;
        item = data;
        name = $"Row_{data.name}";
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(Buy);
            buyButton.onClick.AddListener(Buy);
        }
        Refresh();
    }

    private void Buy()
    {
        if (shop != null && item != null && shop.TryBuy(item)) Refresh();
    }

    public void Refresh()
    {
        if (shop == null || item == null) return;

        int level = shop.GetLevel(item);
        bool maxed = shop.IsMaxed(item);
        bool single = item.maxLevel == 1;

        if (nameText != null) nameText.text = item.displayName;

        if (levelText != null)
            levelText.text = single
                ? (maxed ? singleOwnedText : singleNotOwnedText)
                : string.Format(levelFormat, level, item.maxLevel);

        if (effectText != null)
        {
            if (single) effectText.text = item.GetValueText(1);
            else if (maxed) effectText.text = item.GetValueText(level);
            else effectText.text = string.Format(effectArrowFormat, item.GetValueText(level), item.GetValueText(level + 1));
        }

        if (buyButtonText != null)
            buyButtonText.text = maxed
                ? (single ? singleOwnedText : maxText)
                : string.Format(costFormat, shop.GetNextCost(item));
        if (buyButton != null)
            buyButton.interactable = shop.CanBuy(item);
    }
}
