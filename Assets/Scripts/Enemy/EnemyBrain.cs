using Allike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Enemy
{
    /// <summary>몬스터의 행동 상태.</summary>
    public enum EnemyState
    {
        /// <summary>플레이어를 아직 발견하지 못했다. 제자리 대기.</summary>
        Idle,

        /// <summary>플레이어를 향해 NavMesh 경로로 이동한다.</summary>
        Chase,

        /// <summary>
        /// 공격 거리 안이다. 멈춰서 플레이어를 바라본다.
        /// 탄이 남았으면 사격 거리(사선이 열려 있을 때), 다 썼으면 근접 거리에서 멈춘다.
        /// </summary>
        Attack,

        /// <summary>사망. 더 이상 어떤 전이도 일어나지 않는다.</summary>
        Dead
    }

    /// <summary>
    /// 몬스터 단일 상태 머신: Idle → Chase → Attack → Dead.
    /// 발견·추적은 거리만으로 판정한다 (시야 검사 없음, 벽 우회는 NavMesh가 처리).
    /// 예외는 사격 위치에 멈출 때뿐이다: 멈춰 서서 벽에 대고 쏘지 않도록 EnemyGunner에 사선을 물어본다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class EnemyBrain : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        /// <summary>공격 사거리 경계에서 Chase↔Attack이 깜빡이지 않도록 두는 여유 (m).</summary>
        private const float AttackRangeBuffer = 0.5f;

        [SerializeField] private EnemyStats stats;

        [Tooltip("비워두면 Awake에서 Player 태그를 가진 오브젝트를 찾는다.")]
        [SerializeField] private Transform target;

        private NavMeshAgent agent;
        private Health health;

        /// <summary>없으면(또는 꺼져 있으면) 처음부터 근접 전용 몬스터로 동작한다.</summary>
        private EnemyGunner gunner;
        private float repathTimer;

        /// <summary>한 번이라도 맞았는지. 맞은 몬스터는 거리가 멀어져도 추적을 포기하지 않는다.</summary>
        private bool isAlerted;

        public EnemyState State { get; private set; } = EnemyState.Idle;

        /// <summary>탄이 남아 있어 멀리서 쏘는 중인지. 다 쓰면 근접 거리까지 다가간다.</summary>
        public bool IsRangedMode => gunner != null && gunner.isActiveAndEnabled && gunner.HasAmmo;

        /// <summary>추적 대상 (보통 플레이어). 없으면 null.</summary>
        public Transform Target => target;

        /// <summary>
        /// 현재 속도 ÷ 최고 속도 (0~1). 0이면 멈춤. 플레이어의 PlayerMover.NormalizedSpeed와 같은 의미라
        /// 탄 퍼짐 규칙을 그대로 공유한다.
        /// </summary>
        public float NormalizedSpeed
        {
            get
            {
                if (!agent.enabled || agent.speed <= 0f) { return 0f; }

                Vector3 flat = agent.velocity;
                flat.y = 0f;
                return Mathf.Clamp01(flat.magnitude / agent.speed);
            }
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            gunner = GetComponent<EnemyGunner>();

            if (target == null) { TryResolveTargetByTag(); }

            ApplyStats();
        }

        private void OnEnable()
        {
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }

        private void Update()
        {
            if (State == EnemyState.Dead) { return; }

            if (target == null)
            {
                EnterState(EnemyState.Idle);
                return;
            }

            float distanceToTarget = Vector3.Distance(transform.position, target.position);
            UpdateState(distanceToTarget);
            TickCurrentState();
        }

        /// <summary>거리에 따른 상태 전이만 판단한다. 실제 행동은 TickCurrentState가 한다.</summary>
        private void UpdateState(float distanceToTarget)
        {
            switch (State)
            {
                case EnemyState.Idle:
                    if (distanceToTarget <= stats.DetectionRange) { EnterState(EnemyState.Chase); }
                    break;

                case EnemyState.Chase:
                    // 맞아서 경계된 몬스터는 사거리 밖으로 벗어나도 끝까지 쫓아온다.
                    if (!isAlerted && distanceToTarget > stats.LoseTargetRange) { EnterState(EnemyState.Idle); }
                    else if (CanStartAttack(distanceToTarget)) { EnterState(EnemyState.Attack); }
                    break;

                case EnemyState.Attack:
                    // 탄을 다 쓰는 순간 근접 거리 기준으로 바뀌므로 저절로 다시 다가간다.
                    if (!CanKeepAttacking(distanceToTarget)) { EnterState(EnemyState.Chase); }
                    break;
            }
        }

        private bool CanStartAttack(float distanceToTarget)
        {
            if (IsRangedMode)
            {
                return distanceToTarget <= stats.ShootRange && gunner.HasLineOfFire();
            }

            return distanceToTarget <= stats.AttackRange;
        }

        /// <summary>멈춘 자리를 지킬지. 들어올 때보다 여유를 둬서 경계에서 깜빡이지 않게 한다.</summary>
        private bool CanKeepAttacking(float distanceToTarget)
        {
            if (IsRangedMode)
            {
                // 플레이어가 기둥 뒤로 숨으면 사선이 막히므로 다시 쫓아간다.
                return distanceToTarget <= stats.ShootRange + AttackRangeBuffer && gunner.HasLineOfFire();
            }

            return distanceToTarget <= stats.AttackRange + AttackRangeBuffer;
        }

        private void TickCurrentState()
        {
            switch (State)
            {
                case EnemyState.Chase:
                    TickChase();
                    break;

                case EnemyState.Attack:
                    FaceTarget();
                    break;
            }
        }

        private void TickChase()
        {
            // 매 프레임 SetDestination을 부르면 경로를 계속 다시 깐다. 간격을 두고 갱신한다.
            repathTimer -= Time.deltaTime;
            if (repathTimer > 0f) { return; }

            repathTimer = stats.RepathInterval;

            if (agent.isOnNavMesh) { agent.SetDestination(target.position); }
        }

        /// <summary>Y축만 돌려 플레이어 쪽을 본다. 기울어지면 캡슐이 바닥을 파고든다.</summary>
        private void FaceTarget()
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < Mathf.Epsilon) { return; }

            Quaternion desired = Quaternion.LookRotation(toTarget, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, desired, stats.AngularSpeed * Time.deltaTime);
        }

        private void EnterState(EnemyState next)
        {
            if (State == next) { return; }

            State = next;

            switch (next)
            {
                case EnemyState.Idle:
                    StopAgent();
                    break;

                case EnemyState.Chase:
                    // 즉시 경로를 깔도록 타이머를 비운다.
                    repathTimer = 0f;
                    if (agent.isOnNavMesh) { agent.isStopped = false; }
                    break;

                case EnemyState.Attack:
                    StopAgent();
                    break;

                case EnemyState.Dead:
                    StopAgent();
                    agent.enabled = false;

                    // 시체가 살아있는 몬스터의 길을 막거나 클릭을 가로채지 않도록 한다.
                    foreach (Collider bodyCollider in GetComponentsInChildren<Collider>())
                    {
                        bodyCollider.enabled = false;
                    }
                    break;
            }
        }

        private void StopAgent()
        {
            if (!agent.isOnNavMesh) { return; }

            // ResetPath()가 isStopped를 false로 되돌리므로 순서가 중요하다.
            agent.ResetPath();
            agent.isStopped = true;
        }

        /// <summary>
        /// 맞으면 거리와 무관하게 추적을 시작한다.
        /// 이게 없으면 발견 거리(14m) 밖에서 총(사거리 20m)으로 일방적으로 저격할 수 있다.
        /// </summary>
        private void HandleDamaged(float amount)
        {
            if (State == EnemyState.Dead) { return; }

            isAlerted = true;

            if (State == EnemyState.Idle) { EnterState(EnemyState.Chase); }
        }

        private void HandleDied()
        {
            EnterState(EnemyState.Dead);
            Debug.Log($"[{nameof(EnemyBrain)}] {name} 사망.", this);

            // 사망 처리를 Health가 아니라 구독자가 결정한다는 설계에 따라 여기서 제거한다.
            Destroy(gameObject, stats.DespawnDelay);
        }

        private void ApplyStats()
        {
            if (stats == null)
            {
                Debug.LogError($"[{nameof(EnemyBrain)}] {name}: EnemyStats가 비어 있습니다. 몬스터가 동작하지 않습니다.", this);
                enabled = false;
                return;
            }

            agent.speed = stats.MoveSpeed;
            agent.angularSpeed = stats.AngularSpeed;
            agent.acceleration = stats.Acceleration;

            // 사거리 안에서 멈추는 건 상태 머신이 하므로 에이전트 자체는 목적지까지 간다.
            agent.stoppingDistance = 0f;

            health.Initialize(stats.MaxHealth);
        }

        private void TryResolveTargetByTag()
        {
            GameObject tagged = GameObject.FindGameObjectWithTag(PlayerTag);
            if (tagged != null)
            {
                target = tagged.transform;
                return;
            }

            Debug.LogError($"[{nameof(EnemyBrain)}] {name}: 추적 대상이 비어 있고 '{PlayerTag}' 태그를 가진 오브젝트도 없습니다.", this);
        }

        private void OnDrawGizmosSelected()
        {
            if (stats == null) { return; }

            // 노랑 = 플레이어를 발견하는 거리
            Gizmos.color = new Color(1f, 0.92f, 0.2f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, stats.DetectionRange);

            // 주황 = 추적을 포기하는 거리
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, stats.LoseTargetRange);

            // 하늘색 = 탄이 남았을 때 멈춰서 쏘는 거리
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, stats.ShootRange);

            // 빨강 = 탄을 다 쓴 뒤 근접하려고 멈추는 거리 (실제 타격 범위는 EnemyAttacker가 그린다)
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, stats.AttackRange);
        }
    }
}
