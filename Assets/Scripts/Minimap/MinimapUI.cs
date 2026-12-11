using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 오른쪽 아래 미니맵 UI. MinimapCamera가 찍은 맵 텍스처를 보여주고,
/// 그 위에 내 위치(바라보는 방향으로 회전)와 상점 위치 아이콘을 올린다.
/// 아이콘들은 Map Image의 자식으로 두고, 기준점(Anchor)은 아무거나 상관없다 (코드가 가운데 기준으로 맞춤).
/// </summary>
public class MinimapUI : MonoBehaviour
{
    [Header("참조")]
    [Tooltip("맵 텍스처를 보여줄 RawImage")]
    [SerializeField] private RawImage mapImage;
    [Tooltip("내 위치 아이콘 (Map Image의 자식). 위쪽(↑)을 가리키는 그림이면 바라보는 방향으로 돈다")]
    [SerializeField] private RectTransform playerIcon;
    [Tooltip("상점 위치 아이콘 (Map Image의 자식)")]
    [SerializeField] private RectTransform shopIcon;

    [Header("대상 (비워두면 자동으로 찾음)")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform shop;

    [Header("표시")]
    [Tooltip("내 아이콘을 캐릭터가 바라보는 방향으로 회전")]
    [SerializeField] private bool rotatePlayerIcon = true;

    private MinimapCamera mapCam;

    private void Start()
    {
        mapCam = MinimapCamera.Instance;
        if (mapCam == null)
        {
            Debug.LogWarning("[MinimapUI] 씬에 MinimapCamera가 없습니다.", this);
            enabled = false;
            return;
        }
        if (mapImage != null) mapImage.texture = mapCam.Texture;

        if (player == null)
        {
            var m = FindFirstObjectByType<PlayerMovement>();
            if (m != null) player = m.transform;
        }
        if (shop == null)
        {
            var z = FindFirstObjectByType<ShopZone>();
            if (z != null) shop = z.transform;
        }

        PrepareIcon(playerIcon);
        PrepareIcon(shopIcon);
    }

    /// <summary>아이콘 기준점을 Map Image 가운데로 맞춤 (위치 계산을 단순하게)</summary>
    private static void PrepareIcon(RectTransform icon)
    {
        if (icon == null) return;
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.pivot = new Vector2(0.5f, 0.5f);
    }

    private void LateUpdate()
    {
        if (mapCam == null || mapImage == null) return;

        Place(shopIcon, shop);
        Place(playerIcon, player);

        if (rotatePlayerIcon && playerIcon != null && player != null)
            playerIcon.localEulerAngles = new Vector3(0f, 0f, -player.eulerAngles.y);
    }

    private void Place(RectTransform icon, Transform target)
    {
        if (icon == null) return;
        bool show = target != null;
        if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show);
        if (!show) return;

        icon.anchoredPosition = MapToLocal(mapCam.WorldToMap(target.position));
    }

    /// <summary>미니맵 위치(0~1) → Map Image 안의 위치 (가운데 기준)</summary>
    public Vector2 MapToLocal(Vector2 map)
    {
        Rect r = mapImage.rectTransform.rect;
        return new Vector2((map.x - 0.5f) * r.width, (map.y - 0.5f) * r.height);
    }
}
