using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상점 탭: 버튼을 누르면 같은 순서의 페이지만 켜고 나머지는 끈다.
/// tabButtons[0] ↔ pages[0], tabButtons[1] ↔ pages[1] … 순서를 맞춰서 넣는다.
/// 선택된 탭 버튼은 색으로 표시한다. 상점을 다시 열면 마지막에 보던 탭이 열린다.
/// </summary>
public class ShopTabs : MonoBehaviour
{
    [SerializeField] private Button[] tabButtons;
    [SerializeField] private GameObject[] pages;
    [Tooltip("처음 열릴 탭 번호 (0부터)")]
    [SerializeField] private int defaultTab;

    [Header("버튼 색")]
    [SerializeField] private Color selectedColor = new(1f, 0.85f, 0.4f, 1f);
    [SerializeField] private Color normalColor = new(1f, 1f, 1f, 0.6f);

    private int current = -1;

    private void Awake()
    {
        if (tabButtons == null) return;
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i; // 람다에서 쓸 복사본
            if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => Select(index));
        }
    }

    private void OnEnable() => Select(current >= 0 ? current : defaultTab);

    public void Select(int index)
    {
        if (pages == null || pages.Length == 0) return;
        index = Mathf.Clamp(index, 0, pages.Length - 1);
        current = index;

        for (int i = 0; i < pages.Length; i++)
            if (pages[i] != null) pages[i].SetActive(i == index);

        if (tabButtons == null) return;
        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] == null || tabButtons[i].targetGraphic == null) continue;
            tabButtons[i].targetGraphic.color = i == index ? selectedColor : normalColor;
        }
    }
}
