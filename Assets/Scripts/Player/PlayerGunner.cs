using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 커서 방향으로 히트스캔 사격을 한다.
    /// 총구 높이에서 수평으로 쏘기 때문에 바닥에 박히지 않고, 벽·장애물에는 막힌다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerGunner : MonoBehaviour
    {
        [SerializeField] private GunData gun;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private HitscanTracer tracer;

        [Tooltip("비워두면 Camera.main을 사용한다.")]
        [SerializeField] private Camera viewCamera;

        [Tooltip("커서가 가리키는 조준 지점을 찾을 때 레이가 맞출 레이어. 보통 바닥.")]
        [SerializeField] private LayerMask aimMask = ~0;

        private Health health;
        private float cooldownRemaining;

        /// <summary>남은 재장전 시간 (초). UI 표시용.</summary>
        public float CooldownRemaining => cooldownRemaining;

        public bool IsReady => cooldownRemaining <= 0f;

        private void Awake()
        {
            if (gun == null)
            {
                Debug.LogError($"[{nameof(PlayerGunner)}] {name}: GunData가 비어 있습니다. 사격할 수 없습니다.", this);
                enabled = false;
                return;
            }

            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }

            if (inputReader == null)
            {
                Debug.LogError($"[{nameof(PlayerGunner)}] {name}: PlayerInputReader를 찾을 수 없습니다.", this);
                enabled = false;
                return;
            }

            if (viewCamera == null) { viewCamera = Camera.main; }

            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (health != null) { health.OnDied += HandleDied; }
        }

        private void OnDisable()
        {
            if (health != null) { health.OnDied -= HandleDied; }
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }

            if (!inputReader.WasFireGunPressedThisFrame) { return; }

            if (!IsReady) { return; }

            if (!TryGetAimDirection(out Vector3 direction)) { return; }

            Fire(direction);
        }

        /// <summary>커서가 가리키는 지점을 향한 수평 방향을 구한다.</summary>
        private bool TryGetAimDirection(out Vector3 direction)
        {
            direction = Vector3.zero;

            if (!PointerPicker.TryPickWorldPoint(viewCamera, inputReader.PointerPosition, aimMask, out Vector3 aimPoint))
            {
                return false;
            }

            Vector3 flat = aimPoint - transform.position;
            flat.y = 0f;

            if (flat.sqrMagnitude < Mathf.Epsilon) { return false; }

            direction = flat.normalized;
            return true;
        }

        private void Fire(Vector3 direction)
        {
            cooldownRemaining = gun.Cooldown;

            // 쏜 방향을 바라보게 한다. 판정은 방향으로 하므로 연출용이다.
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            // 몸 중심 높이에서 수평으로 쏜다. 바닥(y=0)을 겨냥해도 지면에 박히지 않는다.
            Vector3 muzzle = MuzzlePosition(direction);

            Vector3 endPoint = muzzle + direction * gun.Range;
            string hitName = "허공";

            if (Physics.Raycast(muzzle, direction, out RaycastHit hit, gun.Range, gun.HitMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                hitName = hit.collider.name;

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(gun.Damage);
                }
            }

            if (tracer != null) { tracer.Show(muzzle, endPoint); }

            Debug.Log($"[{nameof(PlayerGunner)}] {gun.DisplayName} 발사 → {hitName}", this);
        }

        /// <summary>총구 위치. 몸 중심에서 앞·위로 조금 띄워 자기 콜라이더에 막히지 않게 한다.</summary>
        private Vector3 MuzzlePosition(Vector3 direction)
        {
            return transform.position
                   + Vector3.up * gun.MuzzleHeightOffset
                   + direction * gun.MuzzleForward;
        }

        /// <summary>죽은 플레이어는 총을 쏘지 못한다.</summary>
        private void HandleDied()
        {
            enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (gun == null) { return; }

            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
            Vector3 muzzle = MuzzlePosition(transform.forward);
            Gizmos.DrawLine(muzzle, muzzle + transform.forward * gun.Range);
        }
    }
}
