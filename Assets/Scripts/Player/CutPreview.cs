using UnityEngine;

/// <summary>
/// 다음에 벨 호 모양 범위를 바닥(MossGround 셰이더)에 그린다.
/// 방향은 카메라 정면(= 실제로 벨 방향), 크기는 PlayerAttack의 범위 값을 따른다.
/// 낫을 휘두르는 동안에는 숨긴다.
/// </summary>
[RequireComponent(typeof(PlayerAttack), typeof(PlayerMovement))]
public class CutPreview : MonoBehaviour
{
    [Tooltip("보이기/숨기기 전환 속도 (클수록 빠름)")]
    [SerializeField] private float fadeSpeed = 12f;

    private static readonly int CenterId = Shader.PropertyToID("_CutPreviewCenter");
    private static readonly int ShapeId = Shader.PropertyToID("_CutPreviewShape");
    private static readonly int HalfAngleId = Shader.PropertyToID("_CutPreviewHalfAngle");

    private PlayerAttack attack;
    private PlayerMovement movement;
    private float visible;

    private void Awake()
    {
        attack = GetComponent<PlayerAttack>();
        movement = GetComponent<PlayerMovement>();
    }

    private void LateUpdate()
    {
        float target = attack.IsSwinging ? 0f : 1f;
        visible = Mathf.MoveTowards(visible, target, fadeSpeed * Time.deltaTime);

        Vector3 pos = transform.position;
        Vector3 fwd = movement.CameraForward;
        Shader.SetGlobalVector(CenterId, new Vector4(pos.x, pos.y, pos.z, visible));
        Shader.SetGlobalVector(ShapeId, new Vector4(fwd.x, fwd.z, attack.InnerReach, attack.Reach));
        Shader.SetGlobalFloat(HalfAngleId, attack.ArcAngle * 0.5f * Mathf.Deg2Rad);
    }

    private void OnDisable()
    {
        // 꺼지면 미리보기도 숨김
        Shader.SetGlobalVector(CenterId, Vector4.zero);
    }
}
