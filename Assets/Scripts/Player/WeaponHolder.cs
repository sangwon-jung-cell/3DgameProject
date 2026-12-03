using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 들고 있는 총 모델을 시점에 맞는 자리에 둔다. 보여주기만 하고 판정에는 관여하지 않는다.
    /// - 1인칭: 눈 위치·시선(고개 위아래·반동 포함)을 따라가며 화면 오른쪽 아래에 보인다
    /// - 쿼터뷰: 몸 앞 가슴 높이에서 몸이 보는 방향으로 든다
    /// 쏠 때마다 총이 뒤로 밀리고 총구가 들리는 모션(킥)을 더한다. 연사하면 킥이 쌓였다가 놓으면 제자리로 돌아온다.
    /// 킥은 모델만 움직이며 탄 방향·화면 반동(PlayerMover)과는 따로다.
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

        [Header("쏠 때 총이 튀는 모션 (한 발마다)")]
        [Tooltip("뒤로 밀리는 거리 (m)")]
        [SerializeField] private float kickBack = 0.035f;

        [Tooltip("위로 들리는 거리 (m)")]
        [SerializeField] private float kickUp = 0.006f;

        [Tooltip("총구가 들리는 각도 (도)")]
        [SerializeField] private float kickPitch = 2.5f;

        [Tooltip("좌우로 틀어지는 최대 각도 (도). 매 발 ± 안에서 무작위")]
        [SerializeField] private float kickYawRange = 0.8f;

        [Tooltip("옆으로 기우는 최대 각도 (도). 매 발 ± 안에서 무작위")]
        [SerializeField] private float kickRollRange = 2f;

        [Tooltip("연사로 쌓여도 넘지 않는 뒤로 밀림 (m)")]
        [SerializeField] private float maxKickBack = 0.08f;

        [Tooltip("연사로 쌓여도 넘지 않는 총구 들림 (도)")]
        [SerializeField] private float maxKickPitch = 8f;

        [Tooltip("킥이 목표 자세로 튀는 빠르기 (클수록 순간적으로 튐)")]
        [SerializeField] private float kickSnappiness = 30f;

        [Tooltip("킥이 제자리로 돌아오는 빠르기 (클수록 빨리 돌아옴)")]
        [SerializeField] private float kickReturnSpeed = 12f;

        private PlayerMover mover;
        private PlayerViewMode viewMode;
        private PlayerGunner gunner;
        private Quaternion modelBaseRotation;

        /// <summary>쏠 때마다 쌓이고 서서히 0으로 줄어드는 목표 킥. 현재 킥은 이걸 빠르게 따라간다.</summary>
        private Vector3 targetKickPosition;
        private Vector3 targetKickEuler;
        private Vector3 kickPosition;
        private Vector3 kickEuler;

        private void Awake()
        {
            mover = GetComponent<PlayerMover>();
            viewMode = GetComponent<PlayerViewMode>();
            gunner = GetComponent<PlayerGunner>();

            if (pivot == null || model == null || mover == null)
            {
                Debug.LogWarning($"[{nameof(WeaponHolder)}] {name}: pivot·model·PlayerMover 중 빠진 게 있어 총 모델을 움직이지 않습니다.", this);
                enabled = false;
                return;
            }

            modelBaseRotation = model.localRotation;
        }

        private void OnEnable()
        {
            if (gunner != null) { gunner.OnFired += HandleFired; }
        }

        private void OnDisable()
        {
            if (gunner != null) { gunner.OnFired -= HandleFired; }
        }

        /// <summary>몸·고개가 Update에서 돈 뒤에 따라붙는다 (카메라와 같은 이유).</summary>
        private void LateUpdate()
        {
            bool isFirstPerson = viewMode != null && viewMode.IsFirstPerson;

            if (isFirstPerson)
            {
                pivot.SetPositionAndRotation(mover.EyePosition, mover.LookRotation);
            }
            else
            {
                pivot.SetPositionAndRotation(transform.position, transform.rotation);
            }

            TickKick(Time.deltaTime);

            Vector3 offset = isFirstPerson ? firstPersonOffset : topDownOffset;
            model.localPosition = offset + kickPosition;
            model.localRotation = modelBaseRotation * Quaternion.Euler(kickEuler);
        }

        /// <summary>한 발마다 목표 킥을 더한다. 좌우·기울기는 매번 조금씩 달라 기계적으로 보이지 않게 한다.</summary>
        private void HandleFired()
        {
            targetKickPosition += new Vector3(0f, kickUp, -kickBack);
            targetKickPosition.z = Mathf.Max(targetKickPosition.z, -maxKickBack);

            // 로컬 x축 음수 회전 = 총구가 위로 들린다.
            targetKickEuler += new Vector3(
                -kickPitch,
                Random.Range(-kickYawRange, kickYawRange),
                Random.Range(-kickRollRange, kickRollRange));
            targetKickEuler.x = Mathf.Max(targetKickEuler.x, -maxKickPitch);
        }

        /// <summary>목표 킥은 제자리로 돌아가고, 현재 킥은 목표를 빠르게 따라간다 → 탁 튀었다가 스르르 돌아온다.</summary>
        private void TickKick(float deltaTime)
        {
            float returnT = 1f - Mathf.Exp(-kickReturnSpeed * deltaTime);
            float snapT = 1f - Mathf.Exp(-kickSnappiness * deltaTime);

            targetKickPosition = Vector3.Lerp(targetKickPosition, Vector3.zero, returnT);
            targetKickEuler = Vector3.Lerp(targetKickEuler, Vector3.zero, returnT);

            kickPosition = Vector3.Lerp(kickPosition, targetKickPosition, snapT);
            kickEuler = Vector3.Lerp(kickEuler, targetKickEuler, snapT);
        }
    }
}
