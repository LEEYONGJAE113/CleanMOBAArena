using UnityEngine;

/// <summary>
/// 상점 지점. 트리거 콜라이더 안에 플레이어가 들어오면 E로 상점을 열 수 있다.
/// 귀환(B) 도착 지점도 여기서 정한다.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ShopZone : MonoBehaviour
{
    [Tooltip("귀환하면 도착할 위치와 바라볼 방향 (빈 오브젝트). 비워두면 이 오브젝트 위치")]
    [SerializeField] private Transform recallPoint;

    public Vector3 RecallPosition => recallPoint != null ? recallPoint.position : transform.position;
    public Quaternion RecallRotation =>
        Quaternion.Euler(0f, (recallPoint != null ? recallPoint : transform).eulerAngles.y, 0f);

    private void Reset()
    {
        // 컴포넌트를 처음 붙이면 콜라이더를 트리거로 바꿔 둠
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
            Debug.LogWarning($"[ShopZone] '{name}'의 콜라이더에 Is Trigger가 꺼져 있습니다. 구역 감지가 안 됩니다.", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerInteract>();
        if (player != null) player.EnterShopZone(this);
    }

    private void OnTriggerExit(Collider other)
    {
        var player = other.GetComponentInParent<PlayerInteract>();
        if (player != null) player.ExitShopZone(this);
    }

    private void OnDrawGizmos()
    {
        if (recallPoint == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(recallPoint.position, 0.4f);
        Gizmos.DrawLine(recallPoint.position, recallPoint.position + recallPoint.forward * 1.2f);
    }
}
