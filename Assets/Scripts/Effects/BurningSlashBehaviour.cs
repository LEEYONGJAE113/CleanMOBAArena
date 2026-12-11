using UnityEngine;

/// <summary>
/// 레드 버프(불타는 베기) 동작. 효과(BurningSlashEffect)를 사면 Player에 자동으로 붙는다 (직접 붙이지 않음).
/// 벨 때마다(MossCollector.OnCleanArc) 벤 범위의 테두리 전체(바깥 호·안쪽 호·양옆) 중
/// 아무 곳의 바로 바깥에 불을 놓는다. 테두리 길이에 비례해서 고르게 뽑는다.
/// </summary>
public class BurningSlashBehaviour : MonoBehaviour
{
    private const int TriesPerFire = 4; // 다른 불과 너무 가까워 실패하면 다른 자리로 다시 시도

    private BurningSlashEffect data;
    private int level;
    private MossCollector collector;

    public void Setup(BurningSlashEffect effect, int lv)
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
        FireSystem fire = FireSystem.Instance;
        if (fire == null || data == null || level <= 0) return;

        float intensity = data.IntensityAt(level);
        for (int i = 0; i < data.fireCount; i++)
        {
            for (int t = 0; t < TriesPerFire; t++)
            {
                Vector3 p = RandomPointOnOutline(center, forward, inner, outer, angle, data.edgeBand);
                if (fire.Ignite(p, intensity, collector)) break;
            }
        }
    }

    /// <summary>호 모양 영역의 테두리(바깥 호, 안쪽 호, 양옆 직선) 중 한 점을 길이 비례로 뽑아, 바깥쪽으로 0~band 만큼 밀어서 돌려준다.</summary>
    private static Vector3 RandomPointOnOutline(Vector3 center, Vector3 forward, float inner, float outer, float angle, float band)
    {
        bool full = angle >= 360f;
        float arcRad = Mathf.Min(angle, 360f) * Mathf.Deg2Rad;
        float half = Mathf.Min(angle, 360f) * 0.5f;

        float outerLen = outer * arcRad;
        float innerLen = inner * arcRad;
        float sideLen = full ? 0f : Mathf.Max(0f, outer - inner);
        float total = outerLen + innerLen + sideLen * 2f;
        float push = Random.Range(0f, band);

        float pick = Random.Range(0f, total);
        if (pick < outerLen)
        {
            // 바깥 호 → 더 바깥으로
            Vector3 dir = Quaternion.Euler(0f, Random.Range(-half, half), 0f) * forward;
            return center + dir * (outer + push);
        }
        pick -= outerLen;
        if (pick < innerLen)
        {
            // 안쪽 호 → 몸 쪽으로
            Vector3 dir = Quaternion.Euler(0f, Random.Range(-half, half), 0f) * forward;
            return center + dir * Mathf.Max(0f, inner - push);
        }

        // 양옆 직선 → 호 각도 바깥 방향으로
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 edgeDir = Quaternion.Euler(0f, half * side, 0f) * forward;
        Vector3 outward = Quaternion.Euler(0f, 90f * side, 0f) * edgeDir;
        float r = Random.Range(inner, outer);
        return center + edgeDir * r + outward * push;
    }
}
