using UnityEngine;

/// <summary>
/// 도구 모델(예: 낫의 Model)에 붙인다.
/// 도구가 사용 중(Tool.IsBusy, 낫이면 휘두르는 중)이면 "베기 자세", 아니면 "평소 자세"로 위치·회전을 부드럽게 바꾼다.
/// 자세는 컴포넌트 ⋮ 메뉴의 "현재 값을 … 자세로 저장" 버튼으로 기록한다.
/// </summary>
public class ToolSwingPose : MonoBehaviour
{
    [Header("평소 자세 (들고 있을 때)")]
    [SerializeField] private Vector3 idlePosition;
    [SerializeField] private Vector3 idleRotation;

    [Header("베기 자세 (휘두르는 동안)")]
    [SerializeField] private Vector3 swingPosition;
    [SerializeField] private Vector3 swingRotation;

    [Header("전환")]
    [Tooltip("평소 → 베기 자세로 바뀌는 시간 (초). 0이면 즉시")]
    [SerializeField] private float blendInTime = 0.05f;
    [Tooltip("베기 → 평소 자세로 돌아오는 시간 (초). 0이면 즉시")]
    [SerializeField] private float blendOutTime = 0.1f;

    private Tool tool;
    private float weight; // 0 = 평소, 1 = 베기
    private bool warned;

    // 컴포넌트를 처음 붙일 때 지금 값을 두 자세 모두에 넣어 둔다
    private void Reset()
    {
        idlePosition = swingPosition = transform.localPosition;
        idleRotation = swingRotation = transform.localEulerAngles;
    }

    private void OnEnable()
    {
        // 부모(도구 프리팹 루트)에서 자기 도구를 찾는다
        tool = GetComponentInParent<Tool>();
        weight = 0f;
        Apply(0f);
    }

    private void LateUpdate()
    {
        // 못 찾았으면 매 프레임 다시 찾음
        if (tool == null) tool = GetComponentInParent<Tool>();
        if (tool == null)
        {
            if (!warned)
            {
                warned = true;
                Debug.LogWarning($"[ToolSwingPose] '{name}'의 부모에서 Tool(예: ScytheTool)을 찾지 못했습니다.", this);
            }
            return;
        }

        bool swinging = tool.IsBusy;
        float time = swinging ? blendInTime : blendOutTime;
        float target = swinging ? 1f : 0f;
        weight = time <= 0f ? target : Mathf.MoveTowards(weight, target, Time.deltaTime / time);
        Apply(weight);
    }

    private void Apply(float w)
    {
        transform.localPosition = Vector3.Lerp(idlePosition, swingPosition, w);
        transform.localRotation = Quaternion.Slerp(Quaternion.Euler(idleRotation), Quaternion.Euler(swingRotation), w);
    }

#if UNITY_EDITOR
    [ContextMenu("현재 값을 평소 자세로 저장")]
    private void SaveIdle()
    {
        UnityEditor.Undo.RecordObject(this, "평소 자세 저장");
        idlePosition = transform.localPosition;
        idleRotation = transform.localEulerAngles;
    }

    [ContextMenu("현재 값을 베기 자세로 저장")]
    private void SaveSwing()
    {
        UnityEditor.Undo.RecordObject(this, "베기 자세 저장");
        swingPosition = transform.localPosition;
        swingRotation = transform.localEulerAngles;
    }

    [ContextMenu("평소 자세 보기")]
    private void PreviewIdle()
    {
        UnityEditor.Undo.RecordObject(transform, "평소 자세 보기");
        Apply(0f);
    }

    [ContextMenu("베기 자세 보기")]
    private void PreviewSwing()
    {
        UnityEditor.Undo.RecordObject(transform, "베기 자세 보기");
        Apply(1f);
    }
#endif
}
