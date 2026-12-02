using Allike.Player;
using UnityEngine;

namespace Allike.CameraSystem
{
    /// <summary>
    /// [1인칭 시험판] 플레이어가 1인칭을 고르면 카메라를 눈높이에 붙이고 몸과 같은 방향을 보게 한다.
    /// 쿼터뷰로 돌아가면 TopDownCameraFollow를 다시 켜서 넘겨준다 (둘이 동시에 카메라를 움직이지 않는다).
    /// 고개 위아래(피치)는 없다. 사격이 수평 히트스캔이라 화면 중앙 = 실제 탄 방향이 되도록 수평으로만 본다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCameraFollow : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("비워두면 같은 오브젝트의 TopDownCameraFollow")]
        [SerializeField] private TopDownCameraFollow topDownFollow;

        [Tooltip("플레이어 기준점(캡슐 중심)에서 눈까지의 높이 (m). 캡슐 꼭대기가 +1m")]
        [SerializeField] private float eyeHeightOffset = 0.6f;

        [Tooltip("1인칭 시야각 (도). 쿼터뷰로 돌아가면 원래 값으로 되돌린다")]
        [Range(40f, 110f)]
        [SerializeField] private float fieldOfView = 75f;

        private Camera viewCamera;
        private Transform target;
        private PlayerViewMode viewMode;
        private float topDownFieldOfView;
        private bool isActive;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            topDownFieldOfView = viewCamera.fieldOfView;

            if (topDownFollow == null) { topDownFollow = GetComponent<TopDownCameraFollow>(); }

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            if (player != null)
            {
                target = player.transform;
                viewMode = player.GetComponent<PlayerViewMode>();
            }

            if (viewMode == null)
            {
                Debug.LogWarning($"[{nameof(FirstPersonCameraFollow)}] {name}: 플레이어의 PlayerViewMode가 없어 1인칭 전환을 쓰지 않습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (viewMode == null) { return; }

            viewMode.OnViewModeChanged += Apply;
            Apply(viewMode.Current);
        }

        private void OnDisable()
        {
            if (viewMode != null) { viewMode.OnViewModeChanged -= Apply; }
        }

        private void LateUpdate()
        {
            // 플레이어가 Update에서 돈 뒤에 따라붙어야 한 프레임 늦는 흔들림이 없다.
            if (isActive) { SnapToEye(); }
        }

        private void Apply(ViewMode mode)
        {
            isActive = mode == ViewMode.FirstPerson;

            if (topDownFollow != null) { topDownFollow.enabled = !isActive; }
            viewCamera.fieldOfView = isActive ? fieldOfView : topDownFieldOfView;

            if (isActive) { SnapToEye(); }
        }

        private void SnapToEye()
        {
            if (target == null) { return; }

            transform.SetPositionAndRotation(
                target.position + Vector3.up * eyeHeightOffset,
                Quaternion.Euler(0f, target.eulerAngles.y, 0f));
        }
    }
}
