using UnityEngine;

/// <summary>바닥에 그릴 도구 범위 (호/부채꼴/원). 원은 innerRadius 0, arcAngle 360.</summary>
public struct ToolPreview
{
    public Vector3 center;
    public Vector3 forward;
    public float innerRadius;
    public float outerRadius;
    public float arcAngle;
    /// <summary>false면 지금은 숨김 (예: 휘두르는 중)</summary>
    public bool show;
}

/// <summary>
/// 모든 도구의 공통 뼈대. 도구 프리팹의 루트에 붙는다 (원점 = 손잡이).
/// PlayerToolHolder가 장착하고, 공격 버튼 입력과 매 프레임 업데이트를 넘겨준다.
///  - 버튼 방식 도구(낫): OnUseStart / OnUseHold / OnUseEnd
///  - 자동 도구(조준 제거 등): Tick만 사용
/// </summary>
public abstract class Tool : MonoBehaviour
{
    /// <summary>이 도구를 든 플레이어. 장착 전에는 null</summary>
    public PlayerToolHolder Holder { get; private set; }

    /// <summary>지금 사용 중인지 (낫이면 휘두르는 중). 모델 자세 전환 등에 쓰임</summary>
    public virtual bool IsBusy => false;

    internal void Equip(PlayerToolHolder holder)
    {
        Holder = holder;
        OnEquip();
    }

    internal void Unequip()
    {
        OnUnequip();
        Holder = null;
    }

    /// <summary>플레이어 능력치 배율 (업그레이드). 장착 전이거나 PlayerStats가 없으면 1</summary>
    protected float StatMultiplier(StatType stat) =>
        Holder != null && Holder.Stats != null ? Holder.Stats.GetMultiplier(stat) : 1f;

    protected virtual void OnEquip() { }
    protected virtual void OnUnequip() { }

    /// <summary>버튼을 누른 순간 (같은 프레임에 OnUseHold도 이어서 불림)</summary>
    public virtual void OnUseStart() { }
    /// <summary>버튼을 누르고 있는 동안 매 프레임</summary>
    public virtual void OnUseHold() { }
    /// <summary>버튼을 뗐을 때 (또는 커서가 풀려 사용이 끊겼을 때)</summary>
    public virtual void OnUseEnd() { }
    /// <summary>입력과 관계없이 매 프레임 (입력 처리보다 먼저 불림)</summary>
    public virtual void Tick() { }

    /// <summary>상점에 보여 줄 기본 수치 설명 (예: "범위 1.4~2.3m / 각도 75°"). 업그레이드 배율 적용 전 값</summary>
    public virtual string GetStatsText() => "";

    /// <summary>바닥에 범위를 그리고 싶으면 true와 모양을 돌려준다</summary>
    public virtual bool TryGetPreview(out ToolPreview preview)
    {
        preview = default;
        return false;
    }
}
