using System;
using UnityEngine;

/// <summary>
/// 낫 타격(PlayerAttack.OnSwingHit)을 받아 모든 이끼 표면에서 부채꼴 영역을 지우고,
/// 모은 이끼 양을 누적한다. 이끼가 실제로 베어졌을 때만 이펙트를 낸다.
/// </summary>
[RequireComponent(typeof(PlayerAttack))]
public class MossCutter : MonoBehaviour
{
    /// <summary>이끼를 모았을 때 호출: (이번에 모은 양, 누적 양, 벤 자리 월드 위치)</summary>
    public event Action<float, float, Vector3> OnMossCollected;

    [Header("이펙트 (선택)")]
    [Tooltip("잘린 이끼 파티클. 비워두면 이펙트 없음")]
    [SerializeField] private ParticleSystem cutEffect;
    [Tooltip("이끼 1당 뿜어낼 파티클 수")]
    [SerializeField] private float particlesPerMoss = 15f;
    [SerializeField] private int maxParticlesPerHit = 60;

    /// <summary>지금까지 모은 이끼 양</summary>
    public float MossCollected { get; private set; }

    private PlayerAttack attack;

    private void Awake() => attack = GetComponent<PlayerAttack>();
    private void OnEnable() => attack.OnSwingHit += HandleSwingHit;
    private void OnDisable() => attack.OnSwingHit -= HandleSwingHit;

    private void HandleSwingHit(Vector3 center, Vector3 forward, float innerRadius, float radius, float arcAngle)
    {
        float amount = MossSurface.EraseArcAll(center, forward, innerRadius, radius, arcAngle);
        if (amount <= 0f) return;

        // 호의 가운데쯤 = 벤 자리
        Vector3 cutPoint = center + forward.normalized * (innerRadius + radius) * 0.5f + Vector3.up * 0.1f;

        MossCollected += amount;
        OnMossCollected?.Invoke(amount, MossCollected, cutPoint);

        if (cutEffect != null)
        {
            cutEffect.transform.position = cutPoint;
            int count = Mathf.Clamp(Mathf.CeilToInt(amount * particlesPerMoss), 1, maxParticlesPerHit);
            cutEffect.Emit(count);
        }
    }
}
