using System.Collections.Generic;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 지금 든 총의 모델을 눈 위치·시선(고개 위아래·반동 포함)에 맞춰 화면 오른쪽 아래에 둔다. 보여주기만 하고 판정에는 관여하지 않는다.
    /// - 총 모델은 GunData.ViewModelPrefab을 처음 들 때 받침(mount) 아래에 만들어 두고, 바꿔 들면 켜고 끈다
    /// - 바꿔 들면 총이 아래로 숙인 자세에서 올라온다 (꺼내는 시간 GunData.EquipDuration의 일부 동안)
    /// - 쏠 때마다 총이 뒤로 밀리고 총구가 들리는 모션(킥)을 더한다. 연사하면 킥이 쌓였다가 놓으면 제자리로 돌아온다
    /// - 재장전 중이면 모델의 ViewModelReloadMotion(있는 총만)에 진행도를 넘겨 재장전 모션을 보여 준다
    /// 킥·꺼내기 모션은 받침만 움직이며 탄 방향·화면 반동(PlayerMover)과는 따로다. 재장전 모션은 받침 아래의 모델만 움직인다.
    /// 예광선은 PlayerGunner가 지금 모델의 총구(Muzzle)에서 그린다. 명중 판정은 그대로 눈에서 한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponHolder : MonoBehaviour
    {
        private const string MuzzleName = "Muzzle";

        [Tooltip("눈 위치·시선을 따라 옮길 기준점")]
        [SerializeField] private Transform pivot;

        [Tooltip("pivot 아래의 총 받침. 총 모델이 여기 붙고, 받침 위치에 자세 오프셋 + 킥 + 꺼내기 모션이 들어간다")]
        [SerializeField] private Transform mount;

        [Tooltip("눈 기준 받침 위치 (m). x = 오른쪽, y = 위, z = 앞. 총마다 다른 자세는 각 모델 프리팹 루트에 둔다")]
        [SerializeField] private Vector3 firstPersonOffset = new Vector3(0.15f, -0.19f, 0.42f);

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

        [Header("바꿔 들 때 올라오는 모션")]
        [Tooltip("시작할 때 아래로 내려가 있는 거리 (m)")]
        [Min(0f)]
        [SerializeField] private float raiseDropDistance = 0.15f;

        [Tooltip("시작할 때 총구가 아래로 숙여진 각도 (도)")]
        [SerializeField] private float raisePitch = 30f;

        [Tooltip("꺼내는 시간 중 올라오는 데 쓰는 비율. 나머지 시간은 든 자세로 기다린다 (아직 못 쏨)")]
        [Range(0.1f, 1f)]
        [SerializeField] private float raiseTimeFraction = 0.6f;

        [Header("근접으로 내지르는 모션")]
        [Tooltip("내지르고 돌아오는 시간 (초)")]
        [Min(0.05f)]
        [SerializeField] private float jabDuration = 0.34f;

        [Tooltip("내지르는 거리 (m)")]
        [SerializeField] private Vector3 jabOffset = new Vector3(-0.11f, 0.03f, 0.2f);

        [Tooltip("내지를 때 총이 도는 각도 (°)")]
        [SerializeField] private Vector3 jabEuler = new Vector3(8f, -52f, 24f);

        private PlayerMover mover;
        private PlayerSkillCaster melee;
        private Health health;
        private float jabElapsed = float.PositiveInfinity;
        private PlayerGunner gunner;
        private readonly Dictionary<GunData, GameObject> models = new Dictionary<GunData, GameObject>();
        private GameObject currentModel;
        private ViewModelReloadMotion currentReloadMotion;

        /// <summary>쏠 때마다 쌓이고 서서히 0으로 줄어드는 목표 킥. 현재 킥은 이걸 빠르게 따라간다.</summary>
        private Vector3 targetKickPosition;
        private Vector3 targetKickEuler;
        private Vector3 kickPosition;
        private Vector3 kickEuler;

        private float raiseDuration;
        private float raiseRemaining;

        /// <summary>지금 든 총 모델의 총구. 모델에 Muzzle이 없으면 null.</summary>
        public Transform Muzzle { get; private set; }

        private void Awake()
        {
            mover = GetComponent<PlayerMover>();
            gunner = GetComponent<PlayerGunner>();
            melee = GetComponent<PlayerSkillCaster>();
            health = GetComponent<Health>();

            if (pivot == null || mount == null || mover == null)
            {
                Debug.LogWarning($"[{nameof(WeaponHolder)}] {name}: pivot·mount·PlayerMover 중 빠진 게 있어 총 모델을 움직이지 않습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (melee != null) { melee.OnCast += HandleMelee; }
            if (health != null) { health.OnDied += HandleDied; }
            if (gunner == null) { return; }

            gunner.OnFired += HandleFired;
            gunner.OnWeaponChanged += HandleWeaponChanged;
            gunner.OnZoomChanged += HandleZoomChanged;
        }

        private void OnDisable()
        {
            if (melee != null) { melee.OnCast -= HandleMelee; }
            if (health != null) { health.OnDied -= HandleDied; }
            if (gunner == null) { return; }

            gunner.OnFired -= HandleFired;
            gunner.OnWeaponChanged -= HandleWeaponChanged;
            gunner.OnZoomChanged -= HandleZoomChanged;
        }

        /// <summary>조준경으로 볼 때는 손에 든 총을 숨긴다 (화면을 가리지 않게).</summary>
        private void HandleMelee() => jabElapsed = 0f;

        /// <summary>죽으면 총을 놓친 것처럼 화면에서 치운다.</summary>
        private void HandleDied() => mount.gameObject.SetActive(false);

        private void HandleZoomChanged(bool zoomed)
        {
            mount.gameObject.SetActive(!zoomed);
        }

        /// <summary>처음 든 총은 꺼내는 모션 없이 바로 보여준다 (스테이지 시작부터 들고 있던 것으로).</summary>
        private void Start()
        {
            if (gunner != null) { ShowModel(gunner.CurrentGun); }
        }

        /// <summary>몸·고개가 Update에서 돈 뒤에 따라붙는다 (카메라와 같은 이유).</summary>
        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            pivot.SetPositionAndRotation(mover.EyePosition, mover.LookRotation);

            TickKick(deltaTime);

            // 꺼내기: 숙인 자세(1) → 든 자세(0). 처음엔 빠르고 끝에서 부드럽게 멈춘다.
            raiseRemaining = Mathf.Max(0f, raiseRemaining - deltaTime);
            float lowered = raiseDuration > 0f ? Mathf.Pow(raiseRemaining / raiseDuration, 3f) : 0f;

            // 빠르게 내지르고 천천히 거둔다.
            jabElapsed += deltaTime;
            float jabTime = Mathf.Clamp01(jabElapsed / jabDuration), jab = Mathf.Sin(Mathf.Pow(jabTime, 0.55f) * Mathf.PI);
            mount.localPosition = firstPersonOffset + kickPosition + Vector3.down * (raiseDropDistance * lowered) + jabOffset * jab;
            mount.localRotation = Quaternion.Euler(kickEuler) * Quaternion.Euler(raisePitch * lowered, 0f, 0f) * Quaternion.Euler(jabEuler * jab);
            TickReloadMotion();
        }

        /// <summary>재장전 중이면 진행도대로 모델을 움직이고, 아니면 쉬는 자세로 둔다 (장전을 끊고 쏘면 짧게 이어서 돌아온다).</summary>
        private void TickReloadMotion()
        {
            if (currentReloadMotion == null) { return; }

            if (gunner != null && gunner.IsReloading) { currentReloadMotion.Apply(gunner.ReloadProgress, gunner.HasInsertedRound); }
            else if (gunner != null) { currentReloadMotion.ApplyShotCycle(gunner.ShotCycleProgress); }
        }

        private void HandleWeaponChanged(GunData gun)
        {
            ShowModel(gun);

            // 새 총은 숙인 자세에서 올라온다. 쌓인 킥은 이전 총 것이니 버린다.
            raiseDuration = gun != null ? gun.EquipDuration * raiseTimeFraction : 0f;
            raiseRemaining = raiseDuration;
            targetKickPosition = targetKickEuler = kickPosition = kickEuler = Vector3.zero;
        }

        /// <summary>그 총의 모델만 켠다. 처음 드는 총이면 받침 아래에 만든다 (프리팹 루트의 위치·회전 = 그 총의 자세).</summary>
        private void ShowModel(GunData gun)
        {
            if (currentModel != null) { currentModel.SetActive(false); }
            currentModel = null;
            currentReloadMotion = null;
            Muzzle = null;

            if (gun == null || gun.ViewModelPrefab == null)
            {
                if (gun != null) { Debug.LogWarning($"[{nameof(WeaponHolder)}] {gun.DisplayName}에 1인칭 모델이 없어 빈손으로 보입니다.", this); }
                return;
            }

            if (!models.TryGetValue(gun, out GameObject model) || model == null)
            {
                model = Instantiate(gun.ViewModelPrefab, mount, false);
                model.name = gun.ViewModelPrefab.name;
                models[gun] = model;
            }

            model.SetActive(true);
            currentModel = model;
            currentReloadMotion = model.GetComponent<ViewModelReloadMotion>();
            Muzzle = FindDeep(model.transform, MuzzleName);
        }

        private static Transform FindDeep(Transform root, string childName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName) { return child; }
            }

            return null;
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
