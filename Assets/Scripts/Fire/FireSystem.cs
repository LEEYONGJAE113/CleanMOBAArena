using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 불 시스템 (씬에 하나). 바닥 위를 옮겨 다니는 "불"들을 관리한다.
///  - 모든 불은 똑같이 lifetime(3초) 동안 타고, tickInterval(1초)마다 한 번씩 "틱"한다.
///  - 첫 틱은 놓인 자리를, 다음 틱부터는 근처 이끼가 있는 곳으로 옮겨가서
///    원 범위 안 이끼를 한 번에 전부 태운다. (3초 = 3틱 = 3군데)
///  - 원 크기와 옮겨가는 거리는 화력(intensity)에 비례한다. 화력 1 = 기본 크기.
///  - 옮겨갈 이끼가 근처에 없으면 일찍 꺼진다.
///  - 태운 양은 불을 놓은 주인(MossCollector)에게 들어간다.
/// 보이는 불은 firePrefab(파티클)을 재사용한다.
/// </summary>
public class FireSystem : MonoBehaviour
{
    public static FireSystem Instance { get; private set; }

    [Header("틱 / 수명 (모든 불 공통)")]
    [Tooltip("불 하나가 타는 시간 (초)")]
    [SerializeField] private float lifetime = 3f;
    [Tooltip("틱 간격 (초). 틱마다 한 군데를 태움")]
    [SerializeField] private float tickInterval = 1f;

    [Header("태우기 (화력 1 기준, 화력에 비례해서 커짐)")]
    [Tooltip("한 틱에 이끼를 전부 태우는 원의 반경 (m)")]
    [SerializeField] private float burnRadius = 0.45f;
    [Tooltip("다음 틱에 옮겨가는 거리 (최소~최대, m)")]
    [SerializeField] private Vector2 hopDistance = new(0.35f, 0.55f);
    [Tooltip("옮겨갈 자리를 찾는 시도 횟수")]
    [SerializeField] private int hopTries = 8;
    [Tooltip("이끼가 이만큼(0~1) 이상 남은 곳으로만 옮겨감")]
    [Range(0f, 1f)]
    [SerializeField] private float hopMossThreshold = 0.2f;

    [Header("제한")]
    [Tooltip("불끼리 이 거리보다 가까우면 새로 생기지 않음 (m)")]
    [SerializeField] private float minSpacing = 0.35f;
    [Tooltip("동시에 존재할 수 있는 불 최대 수")]
    [SerializeField] private int maxFires = 150;

    [Header("보상")]
    [Tooltip("태운 이끼를 주인에게 넘기는 간격 (초). 너무 짧으면 +n 팝업이 많아짐")]
    [SerializeField] private float creditInterval = 0.5f;

    [Header("연출")]
    [Tooltip("불 파티클 프리팹 (Looping, Play On Awake 끔 권장)")]
    [SerializeField] private ParticleSystem firePrefab;
    [Tooltip("불이 꺼진 뒤 파티클을 재사용하기까지 기다리는 시간 (남은 불꽃이 사라질 시간)")]
    [SerializeField] private float fxReuseDelay = 1f;
    [Tooltip("화력에 따라 파티클 크기를 키우거나 줄임")]
    [SerializeField] private bool scaleFxByIntensity = true;

    private class Fire
    {
        public Vector3 position;
        public float intensity;
        public float age;
        public float tickTimer;
        public MossCollector owner;
        public bool canHop; // false면 놓인 자리를 한 번 태우고 다음 틱에 꺼짐
        public ParticleSystem fx;
    }

    private class PooledFx
    {
        public ParticleSystem fx;
        public float freeAt; // 이 시간 이후 재사용 가능 (사용 중이면 무한대)
    }

    private struct PendingCredit
    {
        public float amount;
        public Vector3 point;
    }

    private readonly List<Fire> fires = new();
    private readonly Stack<Fire> fireCache = new();
    private readonly List<PooledFx> fxPool = new();
    private readonly Dictionary<MossCollector, PendingCredit> pending = new();
    private float creditTimer;

    public int ActiveFireCount => fires.Count;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[FireSystem] 씬에 FireSystem이 둘 이상 있습니다. 하나만 남겨 주세요.", this);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// 해당 위치에 불을 놓는다. 너무 많거나, 근처에 이미 불이 있으면 false.
    /// 놓자마자 첫 틱(그 자리 태우기)이 일어난다.
    /// owner에게 태운 이끼가 들어간다 (null이면 아무에게도 안 들어감).
    /// </summary>
    public bool Ignite(Vector3 position, float intensity, MossCollector owner, bool canHop = true)
    {
        if (intensity <= 0f) return false;
        if (fires.Count >= maxFires) return false;
        if (IsNearFire(position, null)) return false;

        Fire f = fireCache.Count > 0 ? fireCache.Pop() : new Fire();
        f.position = position;
        f.intensity = intensity;
        f.age = 0f;
        f.tickTimer = tickInterval;
        f.owner = owner;
        f.canHop = canHop;
        f.fx = TakeFx(position, intensity);
        fires.Add(f);

        Burn(f); // 첫 틱
        return true;
    }

    private bool IsNearFire(Vector3 p, Fire ignore)
    {
        float s2 = minSpacing * minSpacing;
        foreach (var f in fires)
            if (f != ignore && HorizontalSqr(f.position, p) < s2) return true;
        return false;
    }

    private static float HorizontalSqr(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        for (int i = fires.Count - 1; i >= 0; i--)
        {
            Fire f = fires[i];
            f.age += dt;
            if (f.age >= lifetime)
            {
                Extinguish(i);
                continue;
            }

            f.tickTimer -= dt;
            if (f.tickTimer > 0f) continue;
            f.tickTimer += tickInterval;

            // 다음 틱: 근처 이끼로 옮겨가서 태움. 옮겨가지 않는 불이거나 옮겨갈 곳이 없으면 꺼짐
            if (f.canHop && TryHop(f)) Burn(f);
            else Extinguish(i);
        }

        // 태운 이끼를 주인에게 넘기기
        creditTimer -= dt;
        if (creditTimer <= 0f)
        {
            creditTimer = creditInterval;
            FlushCredits();
        }
    }

    private float RadiusOf(Fire f) => burnRadius * f.intensity;

    private void Burn(Fire f)
    {
        float burned = MossSurface.BurnCircleAll(f.position, RadiusOf(f), 1f);
        if (burned > 0f && f.owner != null) AddCredit(f.owner, burned, f.position);
    }

    private bool TryHop(Fire f)
    {
        for (int t = 0; t < hopTries; t++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(hopDistance.x, hopDistance.y) * f.intensity;
            Vector3 p = f.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;
            if (MossSurface.SampleMossAll(p) < hopMossThreshold) continue;
            if (IsNearFire(p, f)) continue;

            f.position = p;
            if (f.fx != null) f.fx.transform.position = p;
            return true;
        }
        return false;
    }

    private void Extinguish(int index)
    {
        Fire f = fires[index];
        ReleaseFx(f.fx);
        f.fx = null;
        f.owner = null;
        fires.RemoveAt(index);
        fireCache.Push(f);
    }

    private void AddCredit(MossCollector owner, float amount, Vector3 point)
    {
        pending.TryGetValue(owner, out PendingCredit c);
        c.amount += amount;
        c.point = point;
        pending[owner] = c;
    }

    private void FlushCredits()
    {
        if (pending.Count == 0) return;
        foreach (var kv in pending)
            if (kv.Key != null) kv.Key.Collect(kv.Value.amount, kv.Value.point + Vector3.up * 0.1f, showCutEffect: false);
        pending.Clear();
    }

    // ── 파티클 재사용 ──

    private ParticleSystem TakeFx(Vector3 position, float intensity)
    {
        if (firePrefab == null) return null;

        PooledFx slot = null;
        float now = Time.time;
        foreach (var p in fxPool)
            if (p.fx != null && p.freeAt <= now) { slot = p; break; }

        if (slot == null)
        {
            var fx = Instantiate(firePrefab, transform);
            fx.name = firePrefab.name;
            slot = new PooledFx { fx = fx };
            fxPool.Add(slot);
        }

        slot.freeAt = float.PositiveInfinity;
        slot.fx.transform.position = position;
        slot.fx.transform.localScale = Vector3.one * (scaleFxByIntensity ? Mathf.Clamp(intensity, 0.5f, 2f) : 1f);
        slot.fx.Clear(true);
        slot.fx.Play(true);
        return slot.fx;
    }

    private void ReleaseFx(ParticleSystem fx)
    {
        if (fx == null) return;
        fx.Stop(true, ParticleSystemStopBehavior.StopEmitting); // 남은 불꽃은 자연스럽게 사라짐
        foreach (var p in fxPool)
            if (p.fx == fx) { p.freeAt = Time.time + fxReuseDelay; break; }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.8f);
        foreach (var f in fires) Gizmos.DrawWireSphere(f.position, RadiusOf(f));
    }
}
