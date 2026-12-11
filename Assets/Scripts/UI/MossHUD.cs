using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 화면 HUD: 청소율 %와 모은 이끼 양을 표시한다.
/// 이끼를 모으면 벤 자리(게임 속 위치)에 "+n"이 떠올랐다 사라지고, 이끼 숫자가 튕긴다.
/// </summary>
public class MossHUD : MonoBehaviour
{
    [Header("참조")]
    [Tooltip("이끼를 모으는 플레이어의 MossCollector")]
    [SerializeField] private MossCollector collector;
    [SerializeField] private TMP_Text cleanText;
    [SerializeField] private TMP_Text mossText;
    [Tooltip("+n 팝업의 원본 텍스트. 벨 때마다 복제되어 벤 자리에 뜬다 (선택)")]
    [SerializeField] private TMP_Text gainPopupText;
    [Tooltip("팝업 위치 계산용 카메라. 비워두면 Main Camera")]
    [SerializeField] private Camera worldCamera;

    [Header("표시 형식")]
    // 기본 TMP 폰트에는 한글이 없어서 영어로 둠. 한글 폰트 에셋을 넣으면 "청소율 {0:0.0}%"처럼 바꿔도 됨
    [SerializeField] private string cleanFormat = "CLEAN {0:0.0}%";
    [Tooltip("{0:0.#} = 소수점이 있을 때만 한 자리 표시 (12.5 / 12), {0:0.0} = 항상 한 자리 (12.0)")]
    [SerializeField] private string mossFormat = "MOSS {0:0.#}";
    [SerializeField] private string gainFormat = "+{0:0.#}";
    [Tooltip("이끼 숫자 부분의 글자 폭을 모두 같게 (값이 바뀔 때 글자가 흔들리지 않음)")]
    [SerializeField] private bool monospaceDigits = true;
    [Tooltip("숫자 한 글자 폭. em = 글자 크기 기준 (0.6em이면 글자 크기의 60%)")]
    [SerializeField] private string digitWidth = "0.6em";

    [Header("연출")]
    [Tooltip("이끼 숫자가 실제 값을 따라 올라가는 속도 (클수록 빠름)")]
    [SerializeField] private float countUpSpeed = 10f;
    [SerializeField] private float punchScale = 1.2f;
    [Tooltip("+n 팝업이 보이는 시간 (초)")]
    [SerializeField] private float popupDuration = 0.8f;
    [Tooltip("+n 팝업이 떠오르는 높이 (게임 속 m)")]
    [SerializeField] private float popupRiseMeters = 0.8f;
    [Tooltip("벤 자리에서 얼마나 위에서 시작할지 (m)")]
    [SerializeField] private float popupStartHeight = 0.5f;

    private class Popup
    {
        public TMP_Text text;
        public Vector3 worldPos;
        public float timer;
    }

    /// <summary>{0:0.#} 같은 형식을 그대로 쓰면서, 숫자 부분만 TMP mspace 태그로 감싸 글자 폭을 고정한다.</summary>
    private readonly struct MonoNumber : System.IFormattable
    {
        private readonly float value;
        private readonly string width;
        public MonoNumber(float value, string width) { this.value = value; this.width = width; }
        public string ToString(string format, System.IFormatProvider provider)
            => $"<mspace={width}>{value.ToString(format, provider)}</mspace>";
        public override string ToString() => ToString(null, null);
    }

    private readonly List<Popup> popups = new();
    private RectTransform popupParent;
    private Canvas rootCanvas;
    private float shownMoss;
    private float punchTimer;

    private void Awake()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        if (gainPopupText != null)
        {
            gainPopupText.gameObject.SetActive(false); // 원본은 숨기고 복제본만 사용

            // 팝업 글자의 정중앙이 벤 자리에 오도록 기준점(Pivot)과 정렬을 가운데로 강제
            RectTransform rt = gainPopupText.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            gainPopupText.alignment = TextAlignmentOptions.Center;
            popupParent = gainPopupText.rectTransform.parent as RectTransform;
            rootCanvas = gainPopupText.canvas != null ? gainPopupText.canvas.rootCanvas : GetComponentInParent<Canvas>();
        }
    }

    private void OnEnable()
    {
        if (collector != null) collector.OnMossCollected += HandleMossCollected;
    }

    private void OnDisable()
    {
        if (collector != null) collector.OnMossCollected -= HandleMossCollected;
    }

    private void HandleMossCollected(float amount, float total, Vector3 cutPoint, bool fromCut)
    {
        // 숫자가 튀는 연출은 직접 벨 때만 (불에 탄 이끼는 숫자만 조용히 올라감, +n 팝업은 그대로)
        if (fromCut) punchTimer = 0.15f;
        if (gainPopupText == null) return;

        Popup p = GetFreePopup();
        p.worldPos = cutPoint + Vector3.up * popupStartHeight;
        p.timer = popupDuration;
        p.text.text = string.Format(gainFormat, amount);
        p.text.gameObject.SetActive(true);
    }

    private Popup GetFreePopup()
    {
        foreach (var p in popups)
            if (p.timer <= 0f) return p;

        var clone = Instantiate(gainPopupText, popupParent);
        clone.name = "GainPopup (clone)";
        var created = new Popup { text = clone };
        popups.Add(created);
        return created;
    }

    private void Update()
    {
        // 청소율
        if (cleanText != null)
            cleanText.text = string.Format(cleanFormat, MossSurface.TotalCleanRatio * 100f);

        // 이끼 양 (부드럽게 따라 올라감)
        float realMoss = collector != null ? collector.CurrentMoss : 0f;
        shownMoss = Mathf.Lerp(shownMoss, realMoss, 1f - Mathf.Exp(-countUpSpeed * Time.deltaTime));
        if (Mathf.Abs(realMoss - shownMoss) < 0.01f) shownMoss = realMoss;
        if (mossText != null)
        {
            mossText.text = monospaceDigits
                ? string.Format(mossFormat, new MonoNumber(shownMoss, digitWidth))
                : string.Format(mossFormat, shownMoss);
            punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
            float s = 1f + (punchScale - 1f) * (punchTimer / 0.15f);
            mossText.rectTransform.localScale = Vector3.one * s;
        }

        UpdatePopups();
    }

    private void UpdatePopups()
    {
        if (popups.Count == 0 || worldCamera == null || popupParent == null) return;
        Camera uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera : null;

        foreach (var p in popups)
        {
            if (p.timer <= 0f) continue;
            p.timer -= Time.deltaTime;
            if (p.timer <= 0f)
            {
                p.text.gameObject.SetActive(false);
                continue;
            }

            float t = 1f - p.timer / popupDuration; // 0 → 1
            Vector3 world = p.worldPos + Vector3.up * popupRiseMeters * t;
            Vector3 screen = worldCamera.WorldToScreenPoint(world);

            // 카메라 뒤에 있으면 숨김
            bool behind = screen.z < 0f;
            p.text.alpha = behind ? 0f : 1f - t * t;
            if (behind) continue;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(popupParent, screen, uiCamera, out Vector2 local))
                p.text.rectTransform.localPosition = local;
        }
    }
}
