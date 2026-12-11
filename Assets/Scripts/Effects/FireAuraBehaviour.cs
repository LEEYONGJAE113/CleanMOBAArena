using UnityEngine;

/// <summary>
/// 불꽃 오라 동작. 효과(FireAuraEffect)를 사면 Player에 자동으로 붙는다 (직접 붙이지 않음).
/// 휘두를 때마다(MossCollector.OnCleanArc) 타이머를 duration으로 채우고,
/// 타이머가 남아 있는 동안 igniteInterval마다 플레이어 주변 이끼 위에 불을 놓는다.
/// </summary>
public class FireAuraBehaviour : MonoBehaviour
{
    private const int TriesPerFire = 8;

    private FireAuraEffect data;
    private int level;
    private MossCollector collector;
    private float activeTimer;  // 남은 불 지르기 시간
    private float igniteTimer;  // 다음 불까지 남은 시간

    public void Setup(FireAuraEffect effect, int lv)
    {
        data = effect;
        level = lv;
    }

    private void OnEnable()
    {
        if (collector == null) collector = GetComponent<MossCollector>();
        if (collector != null) collector.OnCleanArc += HandleCleanArc;
    }

    private void OnDisable()
    {
        if (collector != null) collector.OnCleanArc -= HandleCleanArc;
    }

    private void HandleCleanArc(Vector3 center, Vector3 forward, float inner, float outer, float angle)
    {
        if (data == null) return;
        if (activeTimer <= 0f) igniteTimer = data.igniteInterval; // 새로 시작하면 1초 뒤 첫 불
        activeTimer = data.duration;
    }

    private void Update()
    {
        if (data == null || activeTimer <= 0f) return;
        float dt = Time.deltaTime;

        igniteTimer -= dt;
        if (igniteTimer <= 0f)
        {
            igniteTimer += data.igniteInterval;
            IgniteAround(transform.position);
        }
        activeTimer -= dt;
    }

    private void IgniteAround(Vector3 center)
    {
        FireSystem fire = FireSystem.Instance;
        if (fire == null) return;

        float intensity = data.IntensityAt(level);
        for (int i = 0; i < data.fireCount; i++)
        {
            for (int t = 0; t < TriesPerFire; t++)
            {
                // 원 안에 고르게 뽑기 (몸 바로 옆 빈 구간 제외)
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float r = Mathf.Sqrt(Random.Range(data.innerRadius * data.innerRadius, data.radius * data.radius));
                Vector3 p = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * r;
                if (MossSurface.SampleMossAll(p) < data.mossThreshold) continue;
                if (fire.Ignite(p, intensity, collector, canHop: false)) break; // 망토 불은 옮겨가지 않음
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null) return;
        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, data.radius);
    }
}
