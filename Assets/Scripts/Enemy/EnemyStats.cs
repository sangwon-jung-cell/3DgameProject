using UnityEngine;

namespace Allike.Enemy
{
    /// <summary>몬스터 1종의 공유 튜닝값. 인스턴스별 상태는 EnemyBrain과 Health가 들고 있는다.</summary>
    [CreateAssetMenu(fileName = "EnemyStats", menuName = "Allike/Enemy Stats")]
    public class EnemyStats : ScriptableObject
    {
        [Header("체력")]
        [Min(1f)]
        [SerializeField] private float maxHealth = 40f;

        [Header("이동")]
        [Min(0.1f)]
        [SerializeField] private float moveSpeed = 3.5f;

        [Min(0f)]
        [SerializeField] private float angularSpeed = 720f;

        [Min(0.1f)]
        [SerializeField] private float acceleration = 20f;

        [Header("순찰")]
        [Tooltip("순찰할 때 걷는 속도 (m/s). 추적 속도보다 느려야 발견 전후가 구분된다")]
        [Min(0.1f)]
        [SerializeField] private float patrolSpeed = 1.6f;

        [Tooltip("무작위로 고른 한 방향으로 걷는 시간 (초). 지나면 새 방향을 고른다. 벽에 막히면 그 앞에서 남은 시간만큼 서 있는다")]
        [Min(0.1f)]
        [SerializeField] private float patrolLegDuration = 2f;

        [Tooltip("배치된 자리에서 이 거리(m)보다 멀어지면 다음 방향을 배치 위치 쪽으로 고른다. 몬스터가 다른 방으로 흩어지지 않게 한다. 0이면 제한 없음")]
        [Min(0f)]
        [SerializeField] private float patrolLeashRadius = 6f;

        [Header("인지")]
        [Tooltip("눈앞 부채꼴 시야의 거리 (m). 이 안 + 시야각 안 + 벽에 가리지 않아야 발견한다")]
        [Min(0.1f)]
        [SerializeField] private float detectionRange = 20f;

        [Tooltip("눈앞 부채꼴 시야의 전체 각도 (도). 135면 정면 기준 좌우 67.5°씩. 등 뒤로 다가가면 들키지 않는다")]
        [Range(1f, 360f)]
        [SerializeField] private float viewAngle = 135f;

        [Tooltip("시선을 가리거나 받는 레이어. 벽(Default)과 Player를 넣는다. Enemy는 빼야 다른 몬스터 뒤의 플레이어도 보인다")]
        [SerializeField] private LayerMask sightMask = ~0;

        [Tooltip("추적을 포기하는 거리 (m). 발견 거리보다 커야 경계선에서 순찰↔추적이 깜빡이지 않는다. 맞은 몬스터는 포기하지 않는다")]
        [Min(0.1f)]
        [SerializeField] private float loseTargetRange = 25f;

        [Tooltip("탄이 없을 때 근접 공격하려고 멈추는 거리 (m). 실제 타격 범위는 EnemyAttacker의 SkillData가 정한다")]
        [Min(0.1f)]
        [SerializeField] private float attackRange = 2f;

        [Tooltip("탄이 남아 있을 때 멈춰서 쏘는 거리 (m). 플레이어까지 사선이 열려 있어야 멈춘다. 사격 시작 거리(fireRange)보다 짧아야 멈춘 자리에서 쏜다")]
        [Min(0.1f)]
        [SerializeField] private float shootRange = 10f;

        [Tooltip("이 거리 안에 플레이어가 있어야 방아쇠를 당긴다 (m). 추적하며 쏘는 것도 이 안에서만. " +
                 "탄 자체는 사거리 제한이 없지만, 멀리서 달리며 쏘면 퍼짐이 커서 5발을 허공에 버리므로 막아 둔다")]
        [Min(0.1f)]
        [SerializeField] private float fireRange = 12f;

        [Tooltip("지킬 집이 있을 때: 평소엔 집으로 가서 벽을 두드리다가, 플레이어가 이 거리 안에서 보이면(벽에 가리지 않으면) 플레이어를 쫓는다 (m, 수평 거리). 창문·문 너머로 본 집 안의 플레이어에겐 문으로 돌아 들어온다. 한번 쫓으면 2m 더 멀어져야 놓는다")]
        [Min(0f)]
        [SerializeField] private float playerAggroRange = 6f;

        [Tooltip("추적 중 목적지를 다시 계산하는 간격 (초). 매 프레임 경로를 다시 깔면 비싸다")]
        [Min(0.02f)]
        [SerializeField] private float repathInterval = 0.2f;

        [Header("사망")]
        [Tooltip("사망 후 오브젝트가 사라지기까지의 시간 (초). 나중에 사망 연출을 넣을 자리")]
        [Min(0f)]
        [SerializeField] private float despawnDelay = 0.4f;

        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float AngularSpeed => angularSpeed;
        public float Acceleration => acceleration;
        public float PatrolSpeed => patrolSpeed;
        public float PatrolLegDuration => patrolLegDuration;
        public float PatrolLeashRadius => patrolLeashRadius;
        public float DetectionRange => detectionRange;
        public float ViewAngle => viewAngle;
        public LayerMask SightMask => sightMask;
        public float LoseTargetRange => loseTargetRange;
        public float AttackRange => attackRange;
        public float PlayerAggroRange => playerAggroRange;
        public float ShootRange => shootRange;
        public float FireRange => fireRange;
        public float RepathInterval => repathInterval;
        public float DespawnDelay => despawnDelay;

        private void OnValidate()
        {
            // 포기 거리가 발견 거리보다 짧으면 매 프레임 발견/포기를 반복한다.
            loseTargetRange = Mathf.Max(loseTargetRange, detectionRange);

            // 쏘기 시작하는 거리가 멈춰 서는 거리보다 짧으면 멈춘 자리에서 쏘지 못한다.
            fireRange = Mathf.Max(fireRange, shootRange);

            // 순찰이 추적보다 빠르면 발견했을 때 오히려 느려진다.
            patrolSpeed = Mathf.Min(patrolSpeed, moveSpeed);

            // 공격 사거리가 발견 거리보다 길면 Chase 상태를 건너뛰어 버린다.
            attackRange = Mathf.Min(attackRange, detectionRange);

            // 사격 거리도 같은 이유로 발견 거리 이하, 그리고 근접 거리보다는 멀어야 한다.
            shootRange = Mathf.Clamp(shootRange, attackRange, detectionRange);
        }
    }
}
