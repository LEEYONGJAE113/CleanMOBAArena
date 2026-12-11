using UnityEngine;

/// <summary>
/// 특수효과: 레드 버프 (불타는 베기). 벨 때마다 벤 범위의 테두리(바깥·안쪽·양옆) 아무 데나 불을 놓는다.
/// 레벨이 오르면 화력이 올라 불이 태우는 원과 옮겨가는 거리가 커진다.
/// 씬에 FireSystem이 있어야 동작한다. 실제 동작은 BurningSlashBehaviour.
/// Project 창 우클릭 → Create → CleanMOBA → Effects → Burning Slash 로 만든다.
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Effects/Burning Slash", fileName = "Effect_BurningSlash")]
public class BurningSlashEffect : SpecialEffect
{
    [Header("효과")]
    [Tooltip("벨 때마다 놓는 불 수")]
    [UnityEngine.Serialization.FormerlySerializedAs("firesPerLevel")]
    public int fireCount = 1;
    [Tooltip("벤 범위 테두리에서 바깥으로 이 거리(m) 안 띠 아무 데나 놓음")]
    public float edgeBand = 0.4f;
    [Tooltip("1레벨 화력 (1 = FireSystem 기본 크기)")]
    [UnityEngine.Serialization.FormerlySerializedAs("startIntensity")]
    [UnityEngine.Serialization.FormerlySerializedAs("intensity")]
    public float baseIntensity = 1f;
    [Tooltip("레벨당 오르는 화력 (0.15 = +15%)")]
    public float intensityPerLevel = 0.15f;

    private void Reset()
    {
        displayName = "레드 버프";
        maxLevel = 3;
        baseCost = 400f;
        costMultiplier = 1.6f;
    }

    public float IntensityAt(int level) => level <= 0 ? 0f : baseIntensity + intensityPerLevel * (level - 1);

    public override void Apply(PlayerEffects owner, int level)
    {
        var b = AttachBehaviour<BurningSlashBehaviour>(owner, level);
        if (b != null) b.Setup(this, level);
    }

    public override string GetValueText(int level) => level <= 0 ? "없음" : $"화력 {IntensityAt(level) * 100f:0}%";
}
