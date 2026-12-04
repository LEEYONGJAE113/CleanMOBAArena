using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 귀환 중에만 진행 바와 남은 시간을 보여 준다.
/// 이 스크립트는 항상 켜져 있는 오브젝트(예: Canvas)에 붙이고, 바 묶음은 root로 지정한다.
/// </summary>
public class RecallHUD : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private PlayerRecall recall;
    [Tooltip("귀환 중에만 켜질 묶음 (바 배경 + 채움 + 글자)")]
    [SerializeField] private GameObject root;
    [Tooltip("Image Type = Filled 인 채움 이미지")]
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text label;

    [Header("표시 형식")]
    [SerializeField] private string labelFormat = "RECALL {0:0.0}s";

    private void Start()
    {
        if (root != null) root.SetActive(false);
    }

    private void Update()
    {
        bool show = recall != null && recall.IsRecalling;
        if (root != null && root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        if (fill != null) fill.fillAmount = recall.Progress;
        if (label != null) label.text = string.Format(labelFormat, recall.Remaining);
    }
}
