using UnityEngine;

namespace Allike.CameraSystem
{
    /// <summary>
    /// 디아블로식 쿼터뷰 카메라. 대상을 일정한 높이·거리에서 내려다보며 따라간다.
    /// 회전은 height/distance에서 한 번 계산해 고정하고, 위치만 부드럽게 보간한다.
    /// (회전까지 보간하면 플레이어가 멈출 때 화면이 미세하게 흔들려 멀미를 유발한다)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class TopDownCameraFollow : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float MinHeight = 1f;
        private const float MinDistance = 0.1f;

        [Header("추적 대상")]
        [Tooltip("비워두면 Awake에서 Player 태그를 가진 오브젝트를 찾는다.")]
        [SerializeField] private Transform target;

        [Header("배치")]
        [Tooltip("대상보다 얼마나 위에 있을지 (m)")]
        [SerializeField] private float height = 18f;

        [Tooltip("대상보다 얼마나 뒤(-Z)에 있을지 (m). 작을수록 더 수직에 가까운 시점")]
        [SerializeField] private float distance = 15f;

        [Tooltip("대상의 어느 높이를 화면 중앙에 둘지 (m). 발밑이 아니라 몸통을 겨냥한다")]
        [SerializeField] private float lookAtHeight = 1f;

        [Header("추적")]
        [Tooltip("목표 위치까지 따라붙는 데 걸리는 대략적인 시간 (초). 0이면 즉시 따라간다")]
        [Min(0f)]
        [SerializeField] private float followSmoothTime = 0.15f;

        private Vector3 followVelocity;

        /// <summary>대상 기준 카메라 위치 오프셋.</summary>
        private Vector3 PositionOffset => new Vector3(0f, height, -distance);

        private void Awake()
        {
            if (target == null) { TryResolveTargetByTag(); }
        }

        /// <summary>
        /// 켜질 때마다 각도와 위치를 다시 잡는다.
        /// 1인칭 시험판에서 이 컴포넌트를 껐다 켜면 카메라가 1인칭 자세로 남아 있기 때문이다.
        /// </summary>
        private void OnEnable()
        {
            transform.rotation = CalculateLookRotation();
            SnapToTarget();
        }

        private void LateUpdate()
        {
            // 플레이어 이동이 끝난 뒤 따라가야 한 프레임 밀리는 떨림이 없다.
            if (target == null) { return; }

            Vector3 desiredPosition = target.position + PositionOffset;
            transform.position = followSmoothTime > 0f
                ? Vector3.SmoothDamp(transform.position, desiredPosition, ref followVelocity, followSmoothTime)
                : desiredPosition;
        }

        /// <summary>보간 없이 대상 위치로 즉시 이동한다. 씬 시작이나 순간이동 직후에 사용한다.</summary>
        public void SnapToTarget()
        {
            if (target == null) { return; }

            transform.position = target.position + PositionOffset;
            followVelocity = Vector3.zero;
        }

        /// <summary>추적 대상을 교체한다. 기존 보간 속도는 초기화된다.</summary>
        public void SetTarget(Transform newTarget, bool snap = true)
        {
            target = newTarget;
            followVelocity = Vector3.zero;

            if (snap) { SnapToTarget(); }
        }

        private void TryResolveTargetByTag()
        {
            GameObject tagged = GameObject.FindGameObjectWithTag(PlayerTag);
            if (tagged != null)
            {
                target = tagged.transform;
                return;
            }

            Debug.LogError($"[{nameof(TopDownCameraFollow)}] {name}: 추적 대상이 비어 있고 '{PlayerTag}' 태그를 가진 오브젝트도 없습니다. 카메라가 따라가지 않습니다.", this);
        }

        /// <summary>오프셋 위치에서 대상의 lookAtHeight 지점을 바라보는 회전값.</summary>
        private Quaternion CalculateLookRotation()
        {
            Vector3 toTarget = new Vector3(0f, lookAtHeight, 0f) - PositionOffset;
            return Quaternion.LookRotation(toTarget, Vector3.up);
        }

        private void OnValidate()
        {
            height = Mathf.Max(height, MinHeight);
            distance = Mathf.Max(distance, MinDistance);

#if UNITY_EDITOR
            if (Application.isPlaying) { return; }

            // OnValidate 안에서 Transform을 바꾸면 Unity가 조용히 무시하는 경우가 있다.
            // 한 프레임 뒤로 미뤄서 적용한다.
            UnityEditor.EditorApplication.delayCall += ApplyEditorPreview;
#endif
        }

#if UNITY_EDITOR
        /// <summary>에디터에서 height/distance를 만지면 씬 뷰에 바로 반영해 주는 미리보기.</summary>
        private void ApplyEditorPreview()
        {
            UnityEditor.EditorApplication.delayCall -= ApplyEditorPreview;

            if (this == null || Application.isPlaying) { return; }

            transform.rotation = CalculateLookRotation();
            if (target != null) { transform.position = target.position + PositionOffset; }
        }
#endif
    }
}
