using System;
using UnityEngine;

/// <summary>
/// 상점 같은 메뉴가 열려 있는지 모든 스크립트가 함께 보는 곳.
/// 메뉴가 열려 있으면 커서가 풀리고, 이동·카메라 회전·도구 사용이 막힌다.
/// </summary>
public static class UIState
{
    /// <summary>메뉴가 하나라도 열리거나(true) 모두 닫혔을 때(false) 호출</summary>
    public static event Action<bool> OnMenuChanged;

    private static int openMenus;

    public static bool MenuOpen => openMenus > 0;

    /// <summary>마지막으로 메뉴가 열리거나 닫힌 프레임 (같은 프레임의 Esc 중복 처리 방지용)</summary>
    public static int LastChangeFrame { get; private set; } = -1;

    public static void PushMenu()
    {
        openMenus++;
        if (openMenus == 1)
        {
            LastChangeFrame = Time.frameCount;
            OnMenuChanged?.Invoke(true);
        }
    }

    public static void PopMenu()
    {
        if (openMenus == 0) return;
        openMenus--;
        if (openMenus == 0)
        {
            LastChangeFrame = Time.frameCount;
            OnMenuChanged?.Invoke(false);
        }
    }

    // 플레이를 다시 시작할 때 이전 값이 남지 않게 초기화 (Domain Reload를 꺼 둔 경우 대비)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        openMenus = 0;
        LastChangeFrame = -1;
        OnMenuChanged = null;
    }
}
