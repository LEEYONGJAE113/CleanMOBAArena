using System;
using UnityEngine;

/// <summary>
/// 이끼 지우기 공용 창구이자 이끼 지갑. 플레이어에 붙는다.
/// 모든 도구(그리고 나중에 소환할 유닛)는 여기를 통해 이끼를 지우고,
/// 지운 양(이끼 획득량 배율 적용)이 지갑에 쌓여 HUD·팝업·파티클로 이어진다.
/// 상점에서는 TrySpend로 이끼를 쓴다.
/// </summary>
public class MossCollector : MonoBehaviour
{
    /// <summary>이끼를 모았을 때 호출: (이번에 모은 양, 지금 가진 양, 지운 자리 월드 위치, 직접 벤 것인지(불 등은 false))</summary>
    public event Action<float, float, Vector3, bool> OnMossCollected;
    /// <summary>가진 이끼가 바뀔 때마다 호출 (모으기·쓰기 모두): 지금 가진 양</summary>
    public event Action<float> OnMossChanged;
    /// <summary>
    /// CleanArc로 영역을 벨 때마다 호출 (지운 게 없어도): (중심, 앞 방향, 안쪽 반경, 바깥 반경, 각도).
    /// 특수효과 '불타는 베기' 등이 쓴다.
    /// </summary>
    public event Action<Vector3, Vector3, float, float, float> OnCleanArc;

    [Header("이펙트 (선택)")]
    [Tooltip("잘린 이끼 파티클. 비워두면 이펙트 없음")]
    [SerializeField] private ParticleSystem cutEffect;
    [Tooltip("이끼 1당 뿜어낼 파티클 수")]
    [SerializeField] private float particlesPerMoss = 15f;
    [SerializeField] private int maxParticlesPerHit = 60;

    /// <summary>지금 가진(쓸 수 있는) 이끼</summary>
    public float CurrentMoss { get; private set; }
    /// <summary>지금까지 모은 이끼 총량 (쓴 것 포함)</summary>
    public float TotalCollected { get; private set; }

    private PlayerStats stats;

    private void Awake() => stats = GetComponent<PlayerStats>();

    /// <summary>
    /// 호 모양(부채꼴에서 안쪽 원을 뺀 모양) 영역의 이끼를 지우고 모은 양(배율 적용)을 돌려준다.
    /// innerRadius 0이면 부채꼴, arcAngle 360이면 원.
    /// </summary>
    public float CleanArc(Vector3 center, Vector3 forward, float innerRadius, float outerRadius, float arcAngle)
    {
        Vector3 fwd = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        float removed = MossSurface.EraseArcAll(center, fwd, innerRadius, outerRadius, arcAngle);
        OnCleanArc?.Invoke(center, fwd, innerRadius, outerRadius, arcAngle);
        if (removed <= 0f) return 0f;

        // 지운 자리: 원이면 중심, 호면 호의 가운데쯤
        Vector3 point = arcAngle >= 360f
            ? center
            : center + fwd * (innerRadius + outerRadius) * 0.5f;
        return Collect(removed, point + Vector3.up * 0.1f);
    }

    /// <summary>원 영역의 이끼를 지우고 모은 양을 돌려준다.</summary>
    public float CleanCircle(Vector3 center, float radius)
        => CleanArc(center, Vector3.forward, 0f, radius, 360f);

    /// <summary>
    /// 이미 지운 이끼 양을 지갑에 더한다 (이끼 획득량 배율 적용). 실제로 더한 양을 돌려준다.
    /// showCutEffect가 false면 잘린 이끼 파티클을 뿜지 않는다 (불에 탄 이끼 등).
    /// </summary>
    public float Collect(float removedAmount, Vector3 point, bool showCutEffect = true)
    {
        if (removedAmount <= 0f) return 0f;

        float gain = stats != null ? stats.GetMultiplier(StatType.MossGain) : 1f;
        float amount = removedAmount * gain;

        CurrentMoss += amount;
        TotalCollected += amount;
        OnMossCollected?.Invoke(amount, CurrentMoss, point, showCutEffect);
        OnMossChanged?.Invoke(CurrentMoss);

        if (showCutEffect && cutEffect != null)
        {
            // 파티클은 실제로 지운 양 기준 (배율로 이펙트가 과해지지 않게)
            cutEffect.transform.position = point;
            int count = Mathf.Clamp(Mathf.CeilToInt(removedAmount * particlesPerMoss), 1, maxParticlesPerHit);
            cutEffect.Emit(count);
        }
        return amount;
    }

    /// <summary>이끼가 충분하면 빼고 true, 모자라면 아무것도 안 하고 false</summary>
    public bool TrySpend(float cost)
    {
        if (cost < 0f || CurrentMoss < cost) return false;
        CurrentMoss -= cost;
        OnMossChanged?.Invoke(CurrentMoss);
        return true;
    }

    /// <summary>테스트용: 이끼를 바로 더한다 (배율·팝업·파티클 없음)</summary>
    public void DebugAddMoss(float amount)
    {
        if (amount <= 0f) return;
        CurrentMoss += amount;
        TotalCollected += amount;
        OnMossChanged?.Invoke(CurrentMoss);
    }

#if UNITY_EDITOR
    [ContextMenu("테스트: 이끼 +1000")]
    private void DebugAddMoss1000()
    {
        if (Application.isPlaying) DebugAddMoss(1000f);
    }
#endif
}
