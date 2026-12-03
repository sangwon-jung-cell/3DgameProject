using Allike.Player;
using UnityEngine;

namespace Allike.CameraSystem
{
    /// <summary>
    /// 카메라를 PlayerMover의 눈 위치·시선(좌우 + 고개 위아래 + 반동)에 붙인다.
    /// 사격도 같은 눈 위치·시선으로 나가므로 화면 중앙 = 실제 탄 방향이다.
    /// 시야각·근평면·cullingMask(Weapon 레이어 제외)는 MainCamera 프리팹의 Camera에 직접 들어 있고,
    /// 손에 든 총은 자식 무기 카메라(URP Overlay)가 맨 위에 덧그린다 → 벽에 붙어도 총이 파묻히지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCameraFollow : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("비워두면 Awake에서 Player 태그 오브젝트의 PlayerMover를 찾는다. 프리팹에는 씬 참조를 저장할 수 없어 보통 비워둔다")]
        [SerializeField] private PlayerMover mover;

        private void Awake()
        {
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

            SnapToEye();
        }

        private void LateUpdate()
        {
            // 플레이어가 Update에서 돈 뒤에 따라붙어야 한 프레임 늦는 흔들림이 없다.
            SnapToEye();
        }

        private void SnapToEye()
        {
            transform.SetPositionAndRotation(mover.EyePosition, mover.LookRotation);
        }
    }
}
