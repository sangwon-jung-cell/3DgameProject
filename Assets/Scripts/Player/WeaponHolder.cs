using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 들고 있는 총 모델을 시점에 맞는 자리에 둔다. 보여주기만 하고 판정에는 관여하지 않는다.
    /// - 1인칭: 눈 위치·시선(고개 위아래·반동 포함)을 따라가며 화면 오른쪽 아래에 보인다
    /// - 쿼터뷰: 몸 앞 가슴 높이에서 몸이 보는 방향으로 든다
    /// 예광선은 PlayerGunner가 이 총의 총구(muzzle)에서 그린다. 명중 판정은 그대로 눈(1인칭)·몸(쿼터뷰)에서 한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponHolder : MonoBehaviour
    {
        [Tooltip("시점에 맞춰 옮길 기준점. 총 모델은 이 자식이다")]
        [SerializeField] private Transform pivot;

        [Tooltip("pivot 아래의 총 모델. 시점마다 pivot 기준 위치가 다르다")]
        [SerializeField] private Transform model;

        [Tooltip("[1인칭] 눈 기준 총 위치 (m). x = 오른쪽, y = 위, z = 앞")]
        [SerializeField] private Vector3 firstPersonOffset = new Vector3(0.15f, -0.19f, 0.42f);

        [Tooltip("[쿼터뷰] 몸 기준점(캡슐 중심) 기준 총 위치 (m). 가슴 높이 앞쪽")]
        [SerializeField] private Vector3 topDownOffset = new Vector3(0.2f, 0.3f, 0.2f);

        private PlayerMover mover;
        private PlayerViewMode viewMode;

        private void Awake()
        {
            mover = GetComponent<PlayerMover>();
            viewMode = GetComponent<PlayerViewMode>();

            if (pivot == null || model == null || mover == null)
            {
                Debug.LogWarning($"[{nameof(WeaponHolder)}] {name}: pivot·model·PlayerMover 중 빠진 게 있어 총 모델을 움직이지 않습니다.", this);
                enabled = false;
            }
        }

        /// <summary>몸·고개가 Update에서 돈 뒤에 따라붙는다 (카메라와 같은 이유).</summary>
        private void LateUpdate()
        {
            bool isFirstPerson = viewMode != null && viewMode.IsFirstPerson;

            if (isFirstPerson)
            {
                pivot.SetPositionAndRotation(mover.EyePosition, mover.LookRotation);
                model.localPosition = firstPersonOffset;
            }
            else
            {
                pivot.SetPositionAndRotation(transform.position, transform.rotation);
                model.localPosition = topDownOffset;
            }
        }
    }
}
