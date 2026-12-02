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

        [Header("인지")]
        [Tooltip("플레이어를 발견하는 거리 (m). 시야 판정은 하지 않으므로 벽 너머도 감지하고, 우회는 NavMesh가 처리한다")]
        [Min(0.1f)]
        [SerializeField] private float detectionRange = 14f;

        [Tooltip("추적을 포기하는 거리 (m). 발견 거리보다 커야 경계선에서 Idle↔Chase가 깜빡이지 않는다")]
        [Min(0.1f)]
        [SerializeField] private float loseTargetRange = 18f;

        [Tooltip("탄이 없을 때 근접 공격하려고 멈추는 거리 (m). 실제 타격 범위는 EnemyAttacker의 SkillData가 정한다")]
        [Min(0.1f)]
        [SerializeField] private float attackRange = 2f;

        [Tooltip("탄이 남아 있을 때 멈춰서 쏘는 거리 (m). 플레이어까지 사선이 열려 있어야 멈춘다. 총 사거리보다 짧아야 멈춘 자리에서 탄이 닿는다")]
        [Min(0.1f)]
        [SerializeField] private float shootRange = 10f;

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
        public float DetectionRange => detectionRange;
        public float LoseTargetRange => loseTargetRange;
        public float AttackRange => attackRange;
        public float ShootRange => shootRange;
        public float RepathInterval => repathInterval;
        public float DespawnDelay => despawnDelay;

        private void OnValidate()
        {
            // 포기 거리가 발견 거리보다 짧으면 매 프레임 발견/포기를 반복한다.
            loseTargetRange = Mathf.Max(loseTargetRange, detectionRange);

            // 공격 사거리가 발견 거리보다 길면 Chase 상태를 건너뛰어 버린다.
            attackRange = Mathf.Min(attackRange, detectionRange);

            // 사격 거리도 같은 이유로 발견 거리 이하, 그리고 근접 거리보다는 멀어야 한다.
            shootRange = Mathf.Clamp(shootRange, attackRange, detectionRange);
        }
    }
}
