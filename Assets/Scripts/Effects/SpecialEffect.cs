using UnityEngine;

/// <summary>
/// 상점에서 사는 특수효과의 공통 부모 (에셋). 효과 종류마다 이걸 상속한 클래스를 만든다.
/// 레벨이 바뀔 때마다 Apply가 불리고, 그 레벨에 맞게 플레이어에 효과를 건다.
/// (최대 레벨 1 = 한 번 사면 끝)
/// </summary>
public abstract class SpecialEffect : LeveledUpgrade
{
    /// <summary>레벨이 바뀌었을 때 호출. level 0이면 효과 제거</summary>
    public abstract void Apply(PlayerEffects owner, int level);

    /// <summary>
    /// 매 프레임 동작이 필요한 효과용: Player에 동작 컴포넌트를 붙이거나(레벨 1 이상) 떼어 낸다(레벨 0).
    /// 붙어 있는 컴포넌트를 돌려준다 (레벨 0이면 null).
    /// </summary>
    protected static T AttachBehaviour<T>(PlayerEffects owner, int level) where T : Component
    {
        T b = owner.GetComponent<T>();
        if (level <= 0)
        {
            if (b != null) Object.Destroy(b);
            return null;
        }
        return b != null ? b : owner.gameObject.AddComponent<T>();
    }
}
