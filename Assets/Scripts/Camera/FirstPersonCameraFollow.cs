using Allike.Player;
using UnityEngine;

namespace Allike.CameraSystem
{
    /// <summary>
    /// [1인칭 시험판] 플레이어가 1인칭을 고르면 카메라를 PlayerMover의 눈 위치·시선(좌우 + 고개 위아래)에 붙인다.
    /// 1인칭 사격도 같은 눈 위치·시선으로 나가므로 화면 중앙 = 실제 탄 방향이다.
    /// 쿼터뷰로 돌아가면 TopDownCameraFollow를 다시 켜서 넘겨준다 (둘이 동시에 카메라를 움직이지 않는다).
    /// 1인칭에서는 손에 든 총(Weapon 레이어)을 이 카메라에서 빼고 자식 무기 카메라(URP Overlay)가 맨 위에 덧그린다.
    /// 그래서 벽에 바짝 붙어도 총이 벽에 파묻히지 않는다. 쿼터뷰에서는 무기 카메라를 끄고 총을 월드와 같이 그린다.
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

        [Tooltip("1인칭 근평면 (m). 총은 무기 카메라가 따로 그리므로 벽만 잘리지 않으면 된다 (몸 반지름 0.3m보다 작게). 쿼터뷰로 돌아가면 원래 값")]
        [Min(0.01f)]
        [SerializeField] private float nearClipPlane = 0.1f;

        [Tooltip("1인칭에서 총만 덧그리는 Overlay 카메라 (이 카메라의 Camera Stack에 들어 있어야 한다)")]
        [SerializeField] private Camera weaponCamera;

        [Tooltip("손에 든 총이 있는 레이어. 1인칭에서는 이 카메라가 그리지 않고 무기 카메라만 그린다")]
        [SerializeField] private LayerMask weaponLayers;

        private Camera viewCamera;
        private PlayerMover mover;
        private PlayerViewMode viewMode;
        private float topDownFieldOfView;
        private float topDownNearClipPlane;
        private int topDownCullingMask;
        private bool isActive;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            topDownFieldOfView = viewCamera.fieldOfView;
            topDownNearClipPlane = viewCamera.nearClipPlane;
            topDownCullingMask = viewCamera.cullingMask | weaponLayers.value;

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

            // 1인칭: 총은 무기 카메라만 그린다 (월드에 가리지 않게). 쿼터뷰: 총도 월드와 같이 그린다 (벽 너머로 비치지 않게).
            viewCamera.cullingMask = isActive ? topDownCullingMask & ~weaponLayers.value : topDownCullingMask;
            if (weaponCamera != null)
            {
                weaponCamera.enabled = isActive;
                weaponCamera.fieldOfView = fieldOfView;
            }

            if (isActive) { SnapToEye(); }
        }

        private void SnapToEye()
        {
            if (mover == null) { return; }

            transform.SetPositionAndRotation(mover.EyePosition, mover.LookRotation);
        }
    }
}
