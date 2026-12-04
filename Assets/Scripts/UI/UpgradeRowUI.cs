using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상점의 능력치 업그레이드 한 줄 (프리팹 루트에 붙임).
/// 이름 / 레벨 / 효과 / 비용 / 구매 버튼을 표시한다. ShopUpgradeList가 만들어서 채운다.
/// </summary>
public class UpgradeRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;
    [Tooltip("효과 표시 (예: +20% → +30%)")]
    [SerializeField] private TMP_Text effectText;
    [SerializeField] private Button buyButton;
    [Tooltip("구매 버튼 안의 글자 (비용 또는 MAX)")]
    [SerializeField] private TMP_Text buyButtonText;

    [Header("표시 형식")]
    [SerializeField] private string levelFormat = "Lv {0}/{1}";
    [SerializeField] private string effectFormat = "+{0:0.#}% > +{1:0.#}%";
    [SerializeField] private string maxEffectFormat = "+{0:0.#}%";
    [SerializeField] private string costFormat = "{0}";
    [SerializeField] private string maxText = "MAX";

    private PlayerStats stats;
    private StatUpgrade upgrade;

    public void Setup(PlayerStats playerStats, StatUpgrade data)
    {
        stats = playerStats;
        upgrade = data;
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
        if (stats != null && upgrade != null && stats.TryBuy(upgrade)) Refresh();
    }

    public void Refresh()
    {
        if (stats == null || upgrade == null) return;

        int level = stats.GetLevel(upgrade);
        bool maxed = stats.IsMaxed(upgrade);
        float now = upgrade.valuePerLevel * level * 100f;
        float next = upgrade.valuePerLevel * (level + 1) * 100f;

        if (nameText != null) nameText.text = upgrade.displayName;
        if (levelText != null) levelText.text = string.Format(levelFormat, level, upgrade.maxLevel);
        if (effectText != null)
            effectText.text = maxed ? string.Format(maxEffectFormat, now) : string.Format(effectFormat, now, next);

        if (buyButtonText != null)
            buyButtonText.text = maxed ? maxText : string.Format(costFormat, stats.GetNextCost(upgrade));
        if (buyButton != null)
            buyButton.interactable = stats.CanBuy(upgrade);
    }
}
