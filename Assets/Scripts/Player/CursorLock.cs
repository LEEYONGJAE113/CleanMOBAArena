using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이 시작 시 마우스 커서를 화면 중앙에 잠그고 숨긴다.
/// Esc로 풀고, 게임 화면을 클릭하면 다시 잠근다.
/// </summary>
public class CursorLock : MonoBehaviour
{
    private void Start() => Lock(true);

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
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
