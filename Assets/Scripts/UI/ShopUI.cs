using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 상점 화면. Open/Close로 패널을 켜고 끈다. 열려 있는 동안 Esc로도 닫힌다.
/// 이 스크립트는 항상 켜져 있는 오브젝트에 붙이고, 실제 화면은 panel(자식)로 지정한다.
/// (판매 목록은 다음 단계에서 추가)
/// </summary>
public class ShopUI : MonoBehaviour
{
    /// <summary>상점이 열리거나(true) 닫혔을 때(false) 호출</summary>
    public event Action<bool> OnOpenChanged;

    [Header("참조")]
    [Tooltip("켜고 끌 상점 패널")]
    [SerializeField] private GameObject panel;
    [Tooltip("보유 이끼를 읽을 플레이어의 MossCollector")]
    [SerializeField] private MossCollector collector;
    [Tooltip("보유 이끼 표시 (선택)")]
    [SerializeField] private TMP_Text mossText;

    [Header("표시 형식")]
    [SerializeField] private string mossFormat = "MOSS {0:0.#}";

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (IsOpen) Close();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (panel != null) panel.SetActive(true);
        UIState.PushMenu();
        RefreshMoss();
        OnOpenChanged?.Invoke(true);
    }

    /// <summary>닫기 버튼의 OnClick에도 연결</summary>
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
        UIState.PopMenu();
        OnOpenChanged?.Invoke(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        RefreshMoss();
    }

    private void RefreshMoss()
    {
        if (mossText != null && collector != null)
            mossText.text = string.Format(mossFormat, collector.CurrentMoss);
    }
}
