using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 바닥 이끼 마스크. 위에서 내려다본 월드 XZ 영역을 텍스처 한 장으로 덮는다.
/// 마스크 값 1 = 이끼 있음, 0 = 깨끗함. 셰이더(CleanMOBA/MossGround)가 이 마스크를 읽어 그린다.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class MossSurface : MonoBehaviour
{
    /// <summary>씬에 있는 모든 이끼 표면</summary>
    public static readonly List<MossSurface> All = new();

    /// <summary>이끼가 지워질 때 호출: (청소율 0~1, 이번에 지운 양)</summary>
    public event Action<float, float> OnMossChanged;

    [Tooltip("마스크 해상도. 512면 40m 바닥 기준 칸 하나가 약 8cm")]
    [SerializeField] private int resolution = 512;
    // 경계의 뭉툭함은 이제 머티리얼(MossGround)의 Edge Blur에서 조절한다.
    // 여기서는 범위 안의 이끼를 항상 확실히 지운다.
    [Tooltip("이끼 1칸(텍스처 1픽셀, 꽉 찬 상태)당 얻는 이끼 양")]
    [SerializeField] private float mossPerPixel = 0.01f;

    private static readonly int MaskId = Shader.PropertyToID("_MossMask");
    private static readonly int BoundsId = Shader.PropertyToID("_MossBounds");

    private Texture2D mask;
    private byte[] data;
    private Vector2 boundsMin;   // 월드 X, Z 최소값
    private Vector2 boundsSize;  // 월드 X, Z 크기
    private long initialTotal;
    private long currentTotal;
    private bool dirty; // 이번 프레임에 마스크가 바뀌었으면 LateUpdate에서 한 번만 GPU로 올림

    /// <summary>청소율 0~1</summary>
    public float CleanRatio => initialTotal > 0 ? 1f - (float)currentTotal / initialTotal : 1f;

    /// <summary>씬 전체 이끼 표면의 청소율 0~1 (면적 비율로 합산)</summary>
    public static float TotalCleanRatio
    {
        get
        {
            long initial = 0, current = 0;
            foreach (var s in All) { initial += s.initialTotal; current += s.currentTotal; }
            return initial > 0 ? 1f - (float)current / initial : 1f;
        }
    }

    private void Awake()
    {
        Bounds b = GetComponent<Renderer>().bounds;
        boundsMin = new Vector2(b.min.x, b.min.z);
        boundsSize = new Vector2(Mathf.Max(b.size.x, 0.01f), Mathf.Max(b.size.z, 0.01f));

        mask = new Texture2D(resolution, resolution, TextureFormat.R8, false, true)
        {
            name = "MossMask",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        data = new byte[resolution * resolution];
        for (int i = 0; i < data.Length; i++) data[i] = 255;
        initialTotal = currentTotal = (long)data.Length * 255;
        Upload();

        // 이 표면의 머티리얼에 마스크와 영역을 넘김 (머티리얼 인스턴스가 생기지 않도록 PropertyBlock 사용)
        var block = new MaterialPropertyBlock();
        var rend = GetComponent<Renderer>();
        rend.GetPropertyBlock(block);
        block.SetTexture(MaskId, mask);
        block.SetVector(BoundsId, new Vector4(boundsMin.x, boundsMin.y, boundsSize.x, boundsSize.y));
        rend.SetPropertyBlock(block);
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void OnDestroy()
    {
        if (mask != null) Destroy(mask);
    }

    /// <summary>
    /// 호(부채꼴에서 안쪽 원을 뺀 모양) 영역의 이끼를 지운다. 지운 이끼 양을 돌려준다.
    /// innerRadius가 0이면 일반 부채꼴.
    /// </summary>
    public float EraseArc(Vector3 center, Vector3 forward, float innerRadius, float outerRadius, float arcAngleDeg)
    {
        forward = Vector3.ProjectOnPlane(forward, Vector3.up);
        innerRadius = Mathf.Max(0f, innerRadius);
        if (forward.sqrMagnitude < 0.0001f || outerRadius <= innerRadius) return 0f;

        Vector2 fwd = new Vector2(forward.x, forward.z).normalized;
        Vector2 c = new Vector2(center.x, center.z);
        float halfAngleRad = arcAngleDeg * 0.5f * Mathf.Deg2Rad;
        bool fullCircle = arcAngleDeg >= 360f;

        // 바깥 원을 감싸는 사각형만 검사
        float cellX = boundsSize.x / resolution, cellZ = boundsSize.y / resolution;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((c.x - outerRadius - boundsMin.x) / cellX), 0, resolution - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt((c.x + outerRadius - boundsMin.x) / cellX), 0, resolution - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((c.y - outerRadius - boundsMin.y) / cellZ), 0, resolution - 1);
        int z1 = Mathf.Clamp(Mathf.CeilToInt((c.y + outerRadius - boundsMin.y) / cellZ), 0, resolution - 1);

        long removed = 0;
        for (int z = z0; z <= z1; z++)
        {
            float wz = boundsMin.y + (z + 0.5f) * cellZ;
            int row = z * resolution;
            for (int x = x0; x <= x1; x++)
            {
                int idx = row + x;
                byte old = data[idx];
                if (old == 0) continue;

                float wx = boundsMin.x + (x + 0.5f) * cellX;
                Vector2 d = new Vector2(wx - c.x, wz - c.y);
                float dist = d.magnitude;
                if (dist >= outerRadius || dist <= innerRadius) continue;

                // 부채꼴 각도 밖이면 건너뜀
                if (!fullCircle && dist > 0.0001f)
                {
                    float angle = Mathf.Acos(Mathf.Clamp(Vector2.Dot(d / dist, fwd), -1f, 1f));
                    if (angle >= halfAngleRad) continue;
                }

                // 범위 안은 완전히 지움
                removed += old;
                data[idx] = 0;
            }
        }

        return Commit(removed);
    }

    /// <summary>
    /// 원 영역의 이끼를 조금씩 태운다 (불). 각 칸에서 amount(0~1)만큼 이끼를 줄인다.
    /// 태운 이끼 양을 돌려준다.
    /// </summary>
    public float BurnCircle(Vector3 center, float radius, float amount)
    {
        int dec = Mathf.Clamp(Mathf.RoundToInt(amount * 255f), 0, 255);
        if (dec == 0 || radius <= 0f) return 0f;

        Vector2 c = new Vector2(center.x, center.z);
        float cellX = boundsSize.x / resolution, cellZ = boundsSize.y / resolution;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((c.x - radius - boundsMin.x) / cellX), 0, resolution - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt((c.x + radius - boundsMin.x) / cellX), 0, resolution - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((c.y - radius - boundsMin.y) / cellZ), 0, resolution - 1);
        int z1 = Mathf.Clamp(Mathf.CeilToInt((c.y + radius - boundsMin.y) / cellZ), 0, resolution - 1);
        float r2 = radius * radius;

        long removed = 0;
        for (int z = z0; z <= z1; z++)
        {
            float dz = boundsMin.y + (z + 0.5f) * cellZ - c.y;
            int row = z * resolution;
            for (int x = x0; x <= x1; x++)
            {
                int idx = row + x;
                byte old = data[idx];
                if (old == 0) continue;
                float dx = boundsMin.x + (x + 0.5f) * cellX - c.x;
                if (dx * dx + dz * dz >= r2) continue;

                int take = Mathf.Min(old, dec);
                data[idx] = (byte)(old - take);
                removed += take;
            }
        }
        return Commit(removed);
    }

    /// <summary>해당 월드 위치의 이끼 양 0~1. 이 표면 밖이면 -1</summary>
    public float SampleMoss(Vector3 position)
    {
        float u = (position.x - boundsMin.x) / boundsSize.x;
        float v = (position.z - boundsMin.y) / boundsSize.y;
        if (u < 0f || u >= 1f || v < 0f || v >= 1f) return -1f;
        int x = Mathf.Min((int)(u * resolution), resolution - 1);
        int z = Mathf.Min((int)(v * resolution), resolution - 1);
        return data[z * resolution + x] / 255f;
    }

    private float Commit(long removed)
    {
        if (removed == 0) return 0f;
        currentTotal -= removed;
        dirty = true;

        float mossAmount = removed / 255f * mossPerPixel;
        OnMossChanged?.Invoke(CleanRatio, mossAmount);
        return mossAmount;
    }

    private void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        Upload();
    }

    /// <summary>모든 표면에서 호 영역을 지우고 합계를 돌려준다.</summary>
    public static float EraseArcAll(Vector3 center, Vector3 forward, float innerRadius, float outerRadius, float arcAngleDeg)
    {
        float total = 0f;
        foreach (var s in All) total += s.EraseArc(center, forward, innerRadius, outerRadius, arcAngleDeg);
        return total;
    }

    /// <summary>모든 표면에서 원 영역을 태우고 합계를 돌려준다.</summary>
    public static float BurnCircleAll(Vector3 center, float radius, float amount)
    {
        float total = 0f;
        foreach (var s in All) total += s.BurnCircle(center, radius, amount);
        return total;
    }

    /// <summary>해당 위치의 이끼 양 0~1 (어느 표면에도 없으면 0)</summary>
    public static float SampleMossAll(Vector3 position)
    {
        float best = 0f;
        foreach (var s in All) best = Mathf.Max(best, s.SampleMoss(position));
        return best;
    }

    private void Upload()
    {
        mask.SetPixelData(data, 0);
        mask.Apply(false);
    }
}
