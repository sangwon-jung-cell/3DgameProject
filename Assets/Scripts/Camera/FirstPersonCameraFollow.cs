using Allike.Player;
using UnityEngine;

namespace Allike.CameraSystem
{
    /// <summary>
    /// 카메라를 PlayerMover의 눈 위치·시선(좌우 + 고개 위아래 + 반동)에 붙인다.
    /// 사격도 같은 눈 위치·시선으로 나가므로 화면 중앙 = 실제 탄 방향이다.
    /// 시야각·근평면·cullingMask(Weapon 레이어 제외)는 MainCamera 프리팹의 Camera에 직접 들어 있고,
    /// 손에 든 총은 자식 무기 카메라(URP Overlay)가 맨 위에 덧그린다 → 벽에 붙어도 총이 파묻히지 않는다.
    /// 저격총을 조준하면(PlayerGunner.IsZoomed) 시야각을 그 총의 조준 시야각으로 빠르게 좁힌다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCameraFollow : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        /// <summary>죽을 때 쓰러지는 시간(초)·눈이 내려가는 높이(m)·기울어지는 각도(°).</summary>
        private const float DeathFallDuration = 0.8f;
        private const float DeathDrop = 1.4f;
        private const float DeathRoll = 72f;

        [Tooltip("비워두면 Awake에서 Player 태그 오브젝트의 PlayerMover를 찾는다. 프리팹에는 씬 참조를 저장할 수 없어 보통 비워둔다")]
        [SerializeField] private PlayerMover mover;

        [Tooltip("조준할 때·풀 때 시야각이 바뀌는 빠르기 (클수록 빠름). 12면 약 0.1초에 70%")]
        [Min(1f)]
        [SerializeField] private float zoomSharpness = 12f;

        private Camera viewCamera;
        private PlayerGunner gunner;

        /// <summary>프리팹에 들어 있는 평소 시야각 (75).</summary>
        private float baseFieldOfView;
        private float deathTime;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
            baseFieldOfView = viewCamera.fieldOfView;

            if (mover == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
                if (player != null) { mover = player.GetComponent<PlayerMover>(); }
            }

            if (mover == null)
            {
                Debug.LogError($"[{nameof(FirstPersonCameraFollow)}] {name}: '{PlayerTag}' 태그의 PlayerMover가 없어 카메라가 따라가지 않습니다.", this);
                enabled = false;
                return;
            }

            gunner = mover.GetComponent<PlayerGunner>();
            SnapToEye();
        }

        private void LateUpdate()
        {
            // 플레이어가 Update에서 돈 뒤에 따라붙어야 한 프레임 늦는 흔들림이 없다.
            SnapToEye();
            TickZoom(Time.deltaTime);
        }

        private void SnapToEye()
        {
            // 죽으면 옆으로 쓰러지며 시선이 바닥으로 내려간다.
            deathTime = mover.IsAlive ? 0f : deathTime + Time.deltaTime;
            float fall = Mathf.Pow(Mathf.Clamp01(deathTime / DeathFallDuration), 2f);
            transform.SetPositionAndRotation(
                mover.EyePosition + Vector3.down * (DeathDrop * fall),
                mover.LookRotation * Quaternion.Euler(0f, 0f, DeathRoll * fall));
        }

        private void TickZoom(float deltaTime)
        {
            float target = baseFieldOfView;
            if (gunner != null && gunner.IsZoomed && gunner.CurrentGun != null) { target = gunner.CurrentGun.ZoomFieldOfView; }

            if (Mathf.Abs(viewCamera.fieldOfView - target) < 0.01f) { return; }

            float t = 1f - Mathf.Exp(-zoomSharpness * deltaTime);
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, target, t);
        }
    }
}
