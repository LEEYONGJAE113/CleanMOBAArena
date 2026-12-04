using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 상점 구역 안에서 E(Player/Interact)를 누르면 상점을 열고, 다시 누르면 닫는다.
/// 구역 안에 있으면 "[E] SHOP" 안내를 보여 준다.
/// </summary>
public class PlayerInteract : MonoBehaviour
{
    [Header("입력 (InputSystem_Actions의 Player/Interact)")]
    [SerializeField] private InputActionReference interactAction;

    [Header("참조")]
    [SerializeField] private ShopUI shopUI;
    [Tooltip("상점 구역 안에 있을 때 켜질 안내 (예: \"[E] SHOP\" 텍스트)")]
    [SerializeField] private GameObject prompt;

    private ShopZone currentZone;

    public bool InShopZone => currentZone != null;

    private void OnEnable() => interactAction?.action.Enable();
    private void OnDisable() => interactAction?.action.Disable();

    internal void EnterShopZone(ShopZone zone) => currentZone = zone;

    internal void ExitShopZone(ShopZone zone)
    {
        if (currentZone == zone) currentZone = null;
    }

    private void Update()
    {
        bool open = shopUI != null && shopUI.IsOpen;
        bool pressed = interactAction != null && interactAction.action.WasPressedThisFrame();

        if (pressed && shopUI != null)
        {
            if (open) shopUI.Close();
            else if (currentZone != null) shopUI.Open();
            open = shopUI.IsOpen;
        }

        // 혹시 구역 밖에서 상점이 열려 있으면 닫음
        if (open && currentZone == null)
        {
            shopUI.Close();
            open = false;
        }

        if (prompt != null)
        {
            bool show = currentZone != null && !open;
            if (prompt.activeSelf != show) prompt.SetActive(show);
        }
    }
}
