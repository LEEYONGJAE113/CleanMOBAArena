/// <summary>
/// 상점에서 사는 특수효과의 공통 부모 (에셋). 효과 종류마다 이걸 상속한 클래스를 만든다.
/// 레벨이 바뀔 때마다 Apply가 불리고, 그 레벨에 맞게 플레이어에 효과를 건다.
/// (최대 레벨 1 = 한 번 사면 끝)
/// </summary>
public abstract class SpecialEffect : LeveledUpgrade
{
    /// <summary>레벨이 바뀌었을 때 호출. level 0이면 효과 제거</summary>
    public abstract void Apply(PlayerEffects owner, int level);
}
