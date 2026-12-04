using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이 시작 시 마우스 커서를 화면 중앙에 잠그고 숨긴다.
/// Esc로 풀고, 게임 화면을 클릭하면 다시 잠근다.
/// 상점 같은 메뉴가 열려 있는 동안은 커서를 풀어 두고, 메뉴가 닫히면 다시 잠근다.
/// </summary>
public class CursorLock : MonoBehaviour
{
    private void OnEnable() => UIState.OnMenuChanged += HandleMenuChanged;
    private void OnDisable() => UIState.OnMenuChanged -= HandleMenuChanged;

    private void Start() => Lock(!UIState.MenuOpen);

    private void HandleMenuChanged(bool open) => Lock(!open);

    private void Update()
    {
        // 메뉴가 열려 있으면 메뉴가 커서를 관리함
        if (UIState.MenuOpen) return;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        // 이번 프레임에 Esc로 메뉴를 닫았으면 그 Esc로 커서까지 풀지 않음
        bool escPressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame
                          && UIState.LastChangeFrame != Time.frameCount;

        if (escPressed)
            Lock(false);
        else if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            Lock(true);
    }

    private static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
