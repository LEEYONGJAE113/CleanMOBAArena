using UnityEngine;

/// <summary>
/// 특수효과: 태양불꽃망토 (불꽃 오라). 휘두를 때마다 타이머가 duration(3초)으로 다시 채워지고,
/// 타이머가 남아 있는 동안 igniteInterval(1초)마다 플레이어 주변 이끼 위에 불을 놓는다.
/// (= 마지막으로 휘두른 뒤 3초까지 초당 한 번)
/// 레벨이 오르면 화력이 올라 불이 태우는 원과 옮겨가는 거리가 커진다.
/// 씬에 FireSystem이 있어야 동작한다. 실제 동작은 FireAuraBehaviour.
/// Project 창 우클릭 → Create → CleanMOBA → Effects → Fire Aura 로 만든다.
/// </summary>
[CreateAssetMenu(menuName = "CleanMOBA/Effects/Fire Aura", fileName = "Effect_FireAura")]
public class FireAuraEffect : SpecialEffect
{
    [Header("효과")]
    [Tooltip("마지막으로 휘두른 뒤 불을 지르는 시간 (초)")]
    public float duration = 3f;
    [Tooltip("불을 놓는 간격 (초)")]
    public float igniteInterval = 1f;
    [Tooltip("한 번에 놓는 불 수")]
    [UnityEngine.Serialization.FormerlySerializedAs("firesPerLevel")]
    public int fireCount = 1;
    [Tooltip("불을 놓는 반경 (m)")]
    public float radius = 1.6f;
    [Tooltip("몸 바로 옆은 비워 두는 거리 (m)")]
    public float innerRadius = 0.4f;
    [Tooltip("1레벨 화력 (1 = FireSystem 기본 크기)")]
    [UnityEngine.Serialization.FormerlySerializedAs("intensity")]
    public float baseIntensity = 1f;
    [Tooltip("레벨당 오르는 화력 (0.15 = +15%)")]
    public float intensityPerLevel = 0.15f;
    [Tooltip("이끼가 이만큼(0~1) 이상 있는 곳에만 놓음")]
    [Range(0f, 1f)] public float mossThreshold = 0.2f;

    private void Reset()
    {
        displayName = "태양불꽃망토";
        maxLevel = 2;
        baseCost = 500f;
        costMultiplier = 1.6f;
    }

    public float IntensityAt(int level) => level <= 0 ? 0f : baseIntensity + intensityPerLevel * (level - 1);

    public override void Apply(PlayerEffects owner, int level)
    {
        var b = AttachBehaviour<FireAuraBehaviour>(owner, level);
        if (b != null) b.Setup(this, level);
    }

    public override string GetValueText(int level) => level <= 0 ? "없음" : $"화력 {IntensityAt(level) * 100f:0}%";
}
