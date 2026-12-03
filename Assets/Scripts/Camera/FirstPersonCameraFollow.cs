using Allike.Player;
using UnityEngine;

namespace Allike.CameraSystem
{
    /// <summary>
    /// [1인칭 시험판] 플레이어가 1인칭을 고르면 카메라를 PlayerMover의 눈 위치·시선(좌우 + 고개 위아래)에 붙인다.
    /// 1인칭 사격도 같은 눈 위치·시선으로 나가므로 화면 중앙 = 실제 탄 방향이다.
    /// 쿼터뷰로 돌아가면 TopDownCameraFollow를 다시 켜서 넘겨준다 (둘이 동시에 카메라를 움직이지 않는다).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCameraFollow : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("비워두면 같은 오브젝트의 TopDownCameraFollow")]
        [SerializeField] private TopDownCameraFollow topDownFollow;

        [Tooltip("1인칭 시야각 (도). 쿼터뷰로 돌아가면 원래 값으로 되돌린다")]
        [Range(40f, 110f)]
        [SerializeField] private float fieldOfView = 75f;

        [Tooltip("1인칭 근평면 (m). 눈 바로 앞에 든 총이 잘리지 않을 만큼 작게. 쿼터뷰로 돌아가면 원래 값으로 되돌린다")]
        [Min(0.01f)]
        [SerializeField] private float nearClipPlane = 0.03f;

        private Camera viewCamera;
        private PlayerMover mover;
        private PlayerViewMode viewMode;
        private float topDownFieldOfView;
        private float topDownNearClipPlane;
        private bool isActive;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            topDownFieldOfView = viewCamera.fieldOfView;
            topDownNearClipPlane = viewCamera.nearClipPlane;

            if (topDownFollow == null) { topDownFollow = GetComponent<TopDownCameraFollow>(); }

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            if (player != null)
            {
                mover = player.GetComponent<PlayerMover>();
                viewMode = player.GetComponent<PlayerViewMode>();
            }

            if (viewMode == null || mover == null)
            {
                Debug.LogWarning($"[{nameof(FirstPersonCameraFollow)}] {name}: 플레이어의 PlayerViewMode·PlayerMover가 없어 1인칭 전환을 쓰지 않습니다.", this);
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
            viewCamera.nearClipPlane = isActive ? nearClipPlane : topDownNearClipPlane;

            if (isActive) { SnapToEye(); }
        }

        private void SnapToEye()
        {
            if (mover == null) { return; }

            transform.SetPositionAndRotation(mover.EyePosition, mover.LookRotation);
        }
    }
}
