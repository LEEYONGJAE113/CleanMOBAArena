using UnityEngine;

/// <summary>
/// 미니맵용 카메라. 맵 위에서 수직으로 내려다보며 맵 전체를 텍스처(RenderTexture) 한 장에 찍는다.
/// 시작할 때 한 번만 찍는다 (refreshInterval을 0보다 크게 하면 그 간격(초)마다 다시 찍음).
/// 찍는 영역은 씬의 모든 이끼 바닥(MossSurface)을 감싸는 정사각형으로 자동으로 맞춘다.
/// 월드 위치 ↔ 미니맵 위치(0~1) 변환도 여기서 한다 (MinimapUI, 나중에 미니맵 스캔이 사용).
/// Camera 컴포넌트가 있는 오브젝트에 붙인다.
/// </summary>
[RequireComponent(typeof(Camera))]
public class MinimapCamera : MonoBehaviour
{
    public static MinimapCamera Instance { get; private set; }

    [Header("찍는 영역")]
    [Tooltip("비워두면 씬의 모든 이끼 바닥(MossSurface)을 감싸도록 자동으로 맞춤. 넣으면 이 Renderer들을 감싸도록 맞춤")]
    [SerializeField] private Renderer[] fitTo;
    [Tooltip("영역 가장자리에 더할 여백 (m)")]
    [SerializeField] private float padding = 2f;
    [Tooltip("카메라 높이 (영역 가운데에서 이만큼 위, m)")]
    [SerializeField] private float height = 50f;

    [Header("텍스처")]
    [Tooltip("미니맵 텍스처 해상도 (정사각형)")]
    [SerializeField] private int resolution = 512;
    [Tooltip("다시 찍는 간격 (초). 0이면 시작할 때 한 번만")]
    [SerializeField] private float refreshInterval = 0f;

    private Camera cam;
    private RenderTexture texture;
    private Vector2 areaMin;   // 월드 X, Z 최소
    private float areaSize;    // 정사각형 한 변 (m)
    private int framesToRender;
    private float refreshTimer;

    public RenderTexture Texture => texture;
    /// <summary>미니맵이 보여주는 정사각형 영역의 한 변 길이 (m)</summary>
    public float AreaSize => areaSize;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[MinimapCamera] 씬에 MinimapCamera가 둘 이상 있습니다.", this);
            return;
        }
        Instance = this;

        cam = GetComponent<Camera>();
        texture = new RenderTexture(resolution, resolution, 24) { name = "MinimapTexture" };
        texture.Create();
        cam.targetTexture = texture;
        cam.orthographic = true;
        cam.aspect = 1f;
        cam.enabled = false;
    }

    private void Start()
    {
        FitArea();
        RequestRender();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (cam != null) cam.targetTexture = null;
        if (texture != null) { texture.Release(); Destroy(texture); }
    }

    /// <summary>찍을 영역을 계산하고 카메라를 그 위로 옮긴다.</summary>
    private void FitArea()
    {
        bool has = false;
        Bounds b = default;

        void Add(Renderer r)
        {
            if (r == null) return;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }

        if (fitTo != null && fitTo.Length > 0)
            foreach (var r in fitTo) Add(r);
        else
            foreach (var s in MossSurface.All) Add(s.GetComponent<Renderer>());

        if (!has)
        {
            Debug.LogWarning("[MinimapCamera] 찍을 영역을 찾지 못했습니다. Fit To에 바닥 Renderer를 넣어 주세요.", this);
            b = new Bounds(Vector3.zero, new Vector3(40f, 0f, 40f));
        }

        areaSize = Mathf.Max(b.size.x, b.size.z) + padding * 2f;
        areaMin = new Vector2(b.center.x - areaSize * 0.5f, b.center.z - areaSize * 0.5f);

        transform.SetPositionAndRotation(
            new Vector3(b.center.x, b.max.y + height, b.center.z),
            Quaternion.Euler(90f, 0f, 0f)); // 위에서 수직으로, 화면 위쪽 = 월드 +Z
        cam.orthographicSize = areaSize * 0.5f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = height + Mathf.Max(b.size.y, 1f) + 50f;
    }

    /// <summary>다음 프레임에 한 번 다시 찍는다.</summary>
    public void RequestRender() => framesToRender = 2;

    private void LateUpdate()
    {
        if (refreshInterval > 0f)
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = refreshInterval;
                RequestRender();
            }
        }

        // 카메라를 잠깐 켜서 찍고 다시 끈다 (계속 켜 두면 매 프레임 비용이 듦)
        if (framesToRender > 0)
        {
            cam.enabled = true;
            framesToRender--;
        }
        else if (cam.enabled)
        {
            cam.enabled = false;
        }
    }

    /// <summary>월드 위치 → 미니맵 위치 (0~1, 왼쪽 아래가 0,0)</summary>
    public Vector2 WorldToMap(Vector3 world)
        => new((world.x - areaMin.x) / areaSize, (world.z - areaMin.y) / areaSize);

    /// <summary>미니맵 위치 (0~1) → 월드 위치 (y = 0)</summary>
    public Vector3 MapToWorld(Vector2 map)
        => new(areaMin.x + map.x * areaSize, 0f, areaMin.y + map.y * areaSize);
}
