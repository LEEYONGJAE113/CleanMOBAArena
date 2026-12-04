using UnityEngine;

/// <summary>
/// 지금 든 도구가 요청한 범위(호/부채꼴/원)를 바닥(MossGround 셰이더)에 그린다.
/// 도구가 숨겨 달라고 하면(예: 낫을 휘두르는 중) 부드럽게 사라진다.
/// </summary>
[RequireComponent(typeof(PlayerToolHolder))]
public class CutPreview : MonoBehaviour
{
    [Tooltip("보이기/숨기기 전환 속도 (클수록 빠름)")]
    [SerializeField] private float fadeSpeed = 12f;

    private static readonly int CenterId = Shader.PropertyToID("_CutPreviewCenter");
    private static readonly int ShapeId = Shader.PropertyToID("_CutPreviewShape");
    private static readonly int HalfAngleId = Shader.PropertyToID("_CutPreviewHalfAngle");

    private PlayerToolHolder holder;
    private ToolPreview last; // 사라지는 동안에는 마지막 모양을 유지
    private float visible;

    private void Awake() => holder = GetComponent<PlayerToolHolder>();

    private void LateUpdate()
    {
        Tool tool = holder.CurrentTool;
        bool show = false;
        if (tool != null && tool.TryGetPreview(out ToolPreview p))
        {
            last = p;
            show = p.show;
        }

        float target = show ? 1f : 0f;
        visible = Mathf.MoveTowards(visible, target, fadeSpeed * Time.deltaTime);

        Vector3 pos = last.center;
        Vector3 fwd = last.forward;
        Shader.SetGlobalVector(CenterId, new Vector4(pos.x, pos.y, pos.z, visible));
        Shader.SetGlobalVector(ShapeId, new Vector4(fwd.x, fwd.z, last.innerRadius, last.outerRadius));
        Shader.SetGlobalFloat(HalfAngleId, last.arcAngle * 0.5f * Mathf.Deg2Rad);
    }

    private void OnDisable()
    {
        // 꺼지면 미리보기도 숨김
        Shader.SetGlobalVector(CenterId, Vector4.zero);
    }
}
