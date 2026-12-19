using Allike.Combat;
using UnityEngine;

namespace Allike.Enemy
{
    /// <summary>
    /// 플레이어를 쫓는 중(Chase)이거나 멈춰 선(Attack) 동안 일정 간격으로 히트스캔 사격을 한다.
    /// 판정은 플레이어와 같은 HitscanShooter를 쓰므로 '움직이면 더 튄다' 규칙도 같다.
    /// 근접 공격(EnemyAttacker)과는 독립적으로 돌아서, 가까이 붙으면 둘 다 쓴다.
    /// 탄은 GunData.StartingTotalAmmo만큼만 들고 재장전·보충은 없다. 다 쓰면 EnemyBrain이 근접 거리로 다가간다.
    /// GunData의 탄창 크기·재장전 시간은 읽지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyGunner : MonoBehaviour
    {
        /// <summary>
        /// 교전을 시작한 뒤 첫 발까지 기다리는 시간의 하한 (쿨다운 대비 비율).
        /// 하한~1 사이에서 무작위로 뽑아, 여러 마리가 동시에 발견해도 일제 사격이 되지 않게 한다.
        /// </summary>
        private const float FirstShotDelayMinRatio = 0.5f;

        /// <summary>EnemyStats가 없을 때 쏘기 시작하는 거리 (m).</summary>
        private const float DefaultFireRange = 12f;

        [Tooltip("몬스터 총의 정의. 데미지·발사 간격·퍼짐·총 탄 수(StartingTotalAmmo)가 여기 들어 있다. 쏘기 시작하는 거리는 EnemyStats.FireRange")]
        [SerializeField] private GunData gun;

        [Tooltip("발사 방향을 잠깐 보여주는 선. 비워두면 판정만 하고 그리지 않는다")]
        [SerializeField] private HitscanTracer tracer;

        private EnemyBrain brain;
        private float cooldownRemaining;
        private bool wasEngaged;

        /// <summary>남은 발사 대기시간 (초).</summary>
        public float CooldownRemaining => cooldownRemaining;

        /// <summary>남은 탄 수. 재장전은 없다.</summary>
        public int AmmoRemaining { get; private set; }

        public bool HasAmmo => AmmoRemaining > 0;

        private bool IsEngaged => brain.State == EnemyState.Chase || brain.State == EnemyState.Attack;

        /// <summary>이 거리 안이어야 쏜다. 탄 자체는 사거리 제한이 없다. EnemyStats가 없으면 기본값.</summary>
        private float FireRange
        {
            get
            {
                EnemyBrain owner = brain != null ? brain : GetComponent<EnemyBrain>();
                return owner != null && owner.Stats != null ? owner.Stats.FireRange : DefaultFireRange;
            }
        }

        private void Awake()
        {
            brain = GetComponent<EnemyBrain>();

            if (gun == null)
            {
                Debug.LogError($"[{nameof(EnemyGunner)}] {name}: GunData가 비어 있습니다. 사격하지 않습니다.", this);
                enabled = false;
                return;
            }

            AmmoRemaining = gun.StartingTotalAmmo;
        }

        private void Update()
        {
            if (!HasAmmo) { return; }

            // Patrol·Dead에서는 시계를 멈춘다. 쿨다운이 계속 흐르면 발견하는 순간 모두가 즉시 쏴버린다.
            if (!IsEngaged)
            {
                wasEngaged = false;
                return;
            }

            if (!wasEngaged)
            {
                wasEngaged = true;
                cooldownRemaining = gun.Cooldown * Random.Range(FirstShotDelayMinRatio, 1f);
            }

            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
                return;
            }

            // 사선이 막혔으면 쏘지 않고 기다린다. 쿨다운도 쓰지 않으므로 사선이 열리는 즉시 쏜다.
            if (!TryGetLineOfFire(out Vector3 aimDirection)) { return; }

            Fire(aimDirection);
        }

        /// <summary>
        /// 지금 플레이어를 향해 쏘면 벽에 막히지 않고 닿는지. EnemyBrain이 사격 위치에 멈출지 정할 때 쓴다.
        /// </summary>
        public bool HasLineOfFire()
        {
            return isActiveAndEnabled && TryGetLineOfFire(out _);
        }

        /// <summary>
        /// 플레이어를 향한 수평 방향을 구하고, 그 방향으로 퍼짐 없이 쐈을 때 사격 시작 거리(EnemyStats.FireRange) 안에서 플레이어가 맞는지 확인한다.
        /// 벽 너머에서도 발견·추적은 하므로(시야 검사 없음) 이게 없으면 벽에 대고 탄을 쏟아낸다.
        /// </summary>
        private bool TryGetLineOfFire(out Vector3 aimDirection)
        {
            aimDirection = Vector3.zero;

            Transform target = brain.Target;
            if (target == null) { return false; }

            Vector3 flat = target.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < Mathf.Epsilon) { return false; }

            aimDirection = flat.normalized;

            Vector3 muzzle = HitscanShooter.MuzzlePosition(gun, transform.position, aimDirection);
            if (!Physics.Raycast(muzzle, aimDirection, out RaycastHit hit, FireRange, gun.HitMask,
                    QueryTriggerInteraction.Ignore))
            {
                // 쏘기 시작하는 거리 밖
                return false;
            }

            return hit.collider.transform.IsChildOf(target);
        }

        private void Fire(Vector3 aimDirection)
        {
            // 탄을 쓰는 메서드가 직접 확인한다 (호출자를 믿지 않는다).
            if (!HasAmmo) { return; }

            cooldownRemaining = gun.Cooldown;
            AmmoRemaining--;

            // 조준은 정확히 플레이어를 향하고, 퍼짐(멈춤 최소 / 이동 중 최대)만이 빗나가게 만든다.
            Vector3 muzzle = HitscanShooter.MuzzlePosition(gun, transform.position, aimDirection);
            bool hitTarget = HitscanShooter.Fire(gun, muzzle, aimDirection, gun.GetSpreadAngle(brain.NormalizedSpeed), 0f, tracer, out _).Hit;

            if (hitTarget)
            {
                Debug.Log($"[{nameof(EnemyGunner)}] {name}의 {gun.DisplayName} 명중 — 데미지 {gun.Damage}", this);
            }

            if (!HasAmmo)
            {
                Debug.Log($"[{nameof(EnemyGunner)}] {name} 탄 소진 — 근접으로 전환", this);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (gun == null) { return; }

            Vector3 muzzle = HitscanShooter.MuzzlePosition(gun, transform.position, transform.forward);

            // 주황 = 최고 속도로 움직이며 쏠 때 탄이 튈 수 있는 좌우 한계
            Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.5f);
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 edge = Quaternion.AngleAxis(sign * gun.MovingSpreadAngle, Vector3.up) * transform.forward;
                Gizmos.DrawLine(muzzle, muzzle + edge * FireRange);
            }
        }
    }
}
