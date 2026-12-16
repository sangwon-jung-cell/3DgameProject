using Allike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Enemy
{
    /// <summary>몬스터의 행동 상태.</summary>
    public enum EnemyState
    {
        /// <summary>
        /// 플레이어를 아직 발견하지 못했다. 무작위 방향으로 잠깐씩 걷기를 반복한다.
        /// 각을 지키는 몬스터(holdsAngle)는 걷지 않고 배치된 방향을 계속 본다.
        /// </summary>
        Patrol,

        /// <summary>
        /// 플레이어를 향해 NavMesh 경로로 이동한다.
        /// 각을 지키는 몬스터는 제자리에서 플레이어를 마지막으로 본 곳을 바라보기만 한다.
        /// </summary>
        Chase,

        /// <summary>
        /// 공격 거리 안이다. 멈춰서 플레이어를 바라본다.
        /// 탄이 남았으면 사격 거리(사선이 열려 있을 때), 다 썼으면 근접 거리에서 멈춘다 (근접은 벽에 가리지 않아야 함).
        /// </summary>
        Attack,

        /// <summary>지킬 집이 있을 때: 집 둘레의 두드리는 자리로 걸어간다 (플레이어가 가까우면 대신 Chase).</summary>
        MoveToBase,

        /// <summary>두드리는 자리에 도착했다. 멈춰서 집을 바라보고 EnemyAttacker가 집을 할퀸다.</summary>
        AttackBase,

        /// <summary>사망. 더 이상 어떤 전이도 일어나지 않는다.</summary>
        Dead
    }

    /// <summary>
    /// 몬스터 단일 상태 머신: Patrol → Chase → Attack → Dead.
    /// 발견은 눈앞 부채꼴 시야(SightCone)로 한다: 거리·각도 안이고 벽에 가리지 않아야 한다.
    /// 순찰 중에는 걷는 방향이 곧 시선이라, 등 뒤로 몰래 다가갈 수 있다 (방향이 자주 바뀌니 운도 따른다).
    /// 일단 발견하면 추적은 거리만 본다 (모퉁이로 숨어도 쫓아오고, 우회는 NavMesh가 처리).
    /// 사격 위치에 멈출 때는 벽에 대고 쏘지 않도록 EnemyGunner에 사선을 물어본다.
    /// EnemyGunner가 없거나 꺼진 몬스터(지금의 Enemy_Grunt, 2026-12-09부터 꺼 둠)는 근접만 한다: 공격 거리까지 붙어서 할퀸다.
    /// 지킬 집(SetBaseTarget)이 있으면 평소엔 집으로 가서 벽을 두드리고(MoveToBase → AttackBase),
    /// 플레이어가 PlayerAggroRange 안에서 보이면(벽에 가리지 않으면) 플레이어를 쫓는다(Chase → Attack).
    /// 창문 너머로 본 집 안의 플레이어에겐 문으로 돌아 들어온다.
    /// holdsAngle을 켠 몬스터는 각 쪼개기 연습용 '각 지키는 적'이다: 배치된 자리·방향에서 절대 움직이지 않고,
    /// 발견하면 제자리에서 돌아서 쏜다. 시야에서 사라지면 마지막으로 본 곳을 계속 겨누고 있다 (같은 각 재피크 금지).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class EnemyBrain : MonoBehaviour, IFootstepMotion
    {
        private const string PlayerTag = "Player";

        /// <summary>공격 사거리 경계에서 Chase↔Attack이 깜빡이지 않도록 두는 여유 (m).</summary>
        private const float AttackRangeBuffer = 0.5f;

        /// <summary>두드리는 자리에서 이 거리(m, 수평) 안이면 도착한 것으로 보고 집을 할퀸다. 다른 좀비에 밀려도 벽에 닿는 거리.</summary>
        private const float BaseArriveDistance = 1.2f;

        /// <summary>집을 두드리다 이만큼(m) 더 밀려나면 다시 자리로 걸어간다 (경계에서 깜빡이지 않게).</summary>
        private const float BaseLeaveBuffer = 0.6f;

        /// <summary>플레이어를 쫓기 시작한 뒤엔 PlayerAggroRange보다 이만큼(m) 더 멀어져야 집으로 돌아간다 (경계에서 깜빡이지 않게).</summary>
        private const float AggroReleaseBuffer = 2f;

        /// <summary>순찰 방향이 벽(NavMesh 경계)에 막혔을 때 벽에서 이만큼(m) 떨어진 곳에서 멈춘다.</summary>
        private const float PatrolWallMargin = 0.3f;

        /// <summary>벽에 바로 막히는 방향을 피하려고 다시 뽑아보는 최대 횟수.</summary>
        private const int PatrolDirectionTries = 8;

        /// <summary>이번 구간 거리의 이 비율 이상 걸을 수 있는 방향이면 바로 채택한다.</summary>
        private const float PatrolMinClearRatio = 0.5f;

        /// <summary>배회 반경을 벗어났을 때, 배치 위치 쪽 방향에서 좌우로 이 각도(도) 안에서 다음 방향을 뽑는다.</summary>
        private const float PatrolReturnHalfAngle = 60f;

        /// <summary>배치 위치를 NavMesh 위로 찾을 때 허용하는 오차 (m). 캡슐 중심이 바닥에서 1m 떠 있다.</summary>
        private const float NavMeshSampleRadius = 2f;

        /// <summary>
        /// 각을 지키는 몬스터가 '지금 플레이어가 보이는지' 판정할 때 쓰는 시야각. 이미 교전 중이라 부채꼴 제한 없이 본다.
        /// </summary>
        private const float HoldTrackingViewAngle = 360f;

        /// <summary>
        /// 각을 지키는 몬스터의 회피 우선순위 (0 = 가장 높음). 다른 몬스터가 비켜 가게 해서 지키는 자리에서 밀려나지 않는다.
        /// </summary>
        private const int HoldAvoidancePriority = 0;

        [SerializeField] private EnemyStats stats;

        /// <summary>이 몬스터의 튜닝값. 사격(EnemyGunner)이 쏘기 시작하는 거리를 여기서 읽는다.</summary>
        public EnemyStats Stats => stats;

        [Tooltip("켜면 배치된 자리에서 움직이지 않고, 씬에 놓인 방향(파란 화살표)을 계속 지킨다. 발견하면 제자리에서 돌아서 쏜다")]
        [SerializeField] private bool holdsAngle;

        [Tooltip("비워두면 Awake에서 Player 태그를 가진 오브젝트를 찾는다.")]
        [SerializeField] private Transform target;

        private NavMeshAgent agent;
        private Health health;

        /// <summary>없으면(또는 꺼져 있으면) 처음부터 근접 전용 몬스터로 동작한다.</summary>
        private EnemyGunner gunner;
        private float repathTimer;

        /// <summary>지금 상태의 최고 속도 (순찰·추적). 총에 맞아 느려지면 여기에 감속을 곱해 에이전트에 넣는다.</summary>
        private float baseMoveSpeed;

        /// <summary>총에 맞으면 잠깐 느려지는 감속 (발로란트 태깅). 값은 쏜 총의 GunData가 DamageInfo에 실어 보낸다.</summary>
        private readonly MovementSlow tagSlow = new MovementSlow();

        /// <summary>배치된 자리 (NavMesh 위). 배회가 이 근처를 벗어나지 않게 하는 기준점.</summary>
        private Vector3 patrolHome;
        private bool hasPatrolHome;

        /// <summary>지금 방향으로 더 걸을 시간 (초). 0이 되면 새 방향을 뽑는다.</summary>
        private float patrolLegRemaining;
        private Vector3 patrolDestination;

        /// <summary>한 번이라도 맞았는지. 맞은 몬스터는 거리가 멀어져도 추적을 포기하지 않는다.</summary>
        private bool isAlerted;

        /// <summary>각을 지키는 몬스터가 평소 바라보는 방향 (씬에 배치된 회전).</summary>
        private Quaternion holdRotation;

        /// <summary>각을 지키는 몬스터가 플레이어를 마지막으로 본(또는 맞은) 위치. 교전 중엔 여기를 겨눈다.</summary>
        private Vector3 lastKnownTargetPosition;

        /// <summary>플레이어의 Health. 죽은 플레이어는 쫓지 않는다.</summary>
        private Health targetHealth;

        /// <summary>지킬 집의 HP. 없으면 예전처럼 플레이어만 쫓는다.</summary>
        private Health baseTarget;

        /// <summary>이 좀비가 서서 집을 두드릴 자리 (NavMesh 위).</summary>
        private Vector3 baseAttackPoint;

        /// <summary>집 가운데. 두드릴 때 이쪽을 본다.</summary>
        private Vector3 baseCenter;

        public EnemyState State { get; private set; } = EnemyState.Patrol;

        /// <summary>배치된 자리에서 움직이지 않고 각을 지키는 몬스터인지.</summary>
        public bool HoldsAngle => holdsAngle;

        /// <summary>탄이 남아 있어 멀리서 쏘는 중인지. 다 쓰면(또는 총이 없으면) 근접 거리까지 다가간다.</summary>
        public bool IsRangedMode => gunner != null && gunner.isActiveAndEnabled && gunner.HasAmmo;

        /// <summary>추적 대상 (보통 플레이어). 없으면 null.</summary>
        public Transform Target => target;

        /// <summary>지킬 집의 HP. AttackBase 상태에서 EnemyAttacker가 여기를 할퀸다. 집이 없으면 null.</summary>
        public Health BaseTarget => baseTarget;

        /// <summary>살아 있는 집이 있어 평소엔 집으로 가는지.</summary>
        private bool HasBaseObjective => baseTarget != null && baseTarget.IsAlive;

        /// <summary>
        /// 현재 속도 ÷ 추적(최고) 속도 (0~1). 0이면 멈춤. 플레이어의 PlayerMover.NormalizedSpeed와 같은 의미라
        /// 탄 퍼짐 규칙을 그대로 공유한다. 순찰 속도가 바뀌어도 기준이 흔들리지 않게 스탯의 이동 속도로 나눈다.
        /// </summary>
        public float TagSpeedMultiplier => tagSlow.SpeedMultiplier;

        /// <summary>살아서 NavMesh 위를 걷고 있는지 (발자국 소리용). 좀비는 뛰지 않으니 죽기 전까진 늘 땅 위.</summary>
        public bool IsGrounded => State != EnemyState.Dead && agent != null && agent.enabled && agent.isOnNavMesh;

        /// <summary>수평 속력 (m/s). 발자국 소리가 걸음 간격을 정할 때 쓴다.</summary>
        public float GroundSpeed
        {
            get
            {
                if (agent == null || !agent.enabled) { return 0f; }

                Vector3 flat = agent.velocity;
                flat.y = 0f;
                return flat.magnitude;
            }
        }

        public float NormalizedSpeed
        {
            get
            {
                if (!agent.enabled || stats == null || stats.MoveSpeed <= 0f) { return 0f; }

                Vector3 flat = agent.velocity;
                flat.y = 0f;
                return Mathf.Clamp01(flat.magnitude / stats.MoveSpeed);
            }
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            gunner = GetComponent<EnemyGunner>();

            if (target == null) { TryResolveTargetByTag(); }
            if (target != null) { targetHealth = target.GetComponent<Health>(); }

            ApplyStats();
        }

        /// <summary>배회 기준점은 NavMesh 위에서 찾아야 하므로 에이전트가 자리를 잡은 뒤(Start)에 잡는다.</summary>
        private void Start()
        {
            hasPatrolHome = NavMesh.SamplePosition(transform.position, out NavMeshHit home, NavMeshSampleRadius, NavMesh.AllAreas);
            patrolHome = home.position;

            if (holdsAngle)
            {
                holdRotation = transform.rotation;
                lastKnownTargetPosition = transform.position + transform.forward;
                agent.avoidancePriority = HoldAvoidancePriority;
                StopAgent();
                return;
            }

            if (State != EnemyState.Patrol) { return; }

            ResumePatrol();

            // 모두 같은 박자로 방향을 바꾸면 어색하므로 첫 구간 길이만 흩뜨린다.
            patrolLegRemaining *= Random.value;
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

            TickTagSlow(Time.deltaTime);

            // 집이 있으면 평소엔 집으로 간다. 플레이어가 가까이 오면 아래 플레이어 상태 머신으로 넘어간다.
            if (HasBaseObjective)
            {
                if (!IsPlayerNearForBase())
                {
                    TickBaseObjective();
                    return;
                }

                if (State == EnemyState.MoveToBase || State == EnemyState.AttackBase) { EnterState(EnemyState.Chase); }
            }

            if (target == null)
            {
                EnterState(EnemyState.Patrol);
                TickPatrol();
                return;
            }

            float distanceToTarget = Vector3.Distance(transform.position, target.position);
            UpdateState(distanceToTarget);
            TickCurrentState();
        }

        /// <summary>상태 전이만 판단한다. 실제 행동은 TickCurrentState가 한다.</summary>
        private void UpdateState(float distanceToTarget)
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    if (CanSeeTarget(distanceToTarget)) { EnterState(EnemyState.Chase); }
                    break;

                case EnemyState.Chase:
                    // 맞아서 경계된 몬스터는 사거리 밖으로 벗어나도 끝까지 쫓아온다.
                    if (!isAlerted && distanceToTarget > stats.LoseTargetRange) { EnterState(EnemyState.Patrol); }
                    else if (CanStartAttack(distanceToTarget)) { EnterState(EnemyState.Attack); }
                    break;

                case EnemyState.Attack:
                    // 탄을 다 쓰는 순간 근접 거리 기준으로 바뀌므로 저절로 다시 다가간다.
                    if (!CanKeepAttacking(distanceToTarget)) { EnterState(EnemyState.Chase); }
                    break;
            }
        }

        /// <summary>
        /// 집을 노리는 좀비가 플레이어 쪽으로 돌아설지.
        /// 시작: PlayerAggroRange 안이고 벽에 가리지 않아야 한다 (밖에 나온 플레이어, 창문·문 너머로 보이는 플레이어).
        /// 막힌 벽 앞의 좀비는 집 안 플레이어를 못 보니 계속 벽을 두드린다 → 집 안에만 있으면 집이 깎인다.
        /// 한번 쫓기 시작하면 벽에 가려져도(문으로 돌아가는 길) 조금 더 멀어질 때까지 놓지 않는다.
        /// </summary>
        private bool IsPlayerNearForBase()
        {
            if (target == null || (targetHealth != null && !targetHealth.IsAlive)) { return false; }

            Vector3 toPlayer = target.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            bool engaged = State == EnemyState.Chase || State == EnemyState.Attack;
            if (engaged) { return distance <= stats.PlayerAggroRange + AggroReleaseBuffer; }

            return distance <= stats.PlayerAggroRange && HasMeleeLineOfSight(stats.PlayerAggroRange);
        }

        /// <summary>집 둘레의 자기 자리로 걸어가고, 도착하면 멈춰서 집을 바라본다 (할퀴기는 EnemyAttacker).</summary>
        private void TickBaseObjective()
        {
            Vector3 toSpot = baseAttackPoint - transform.position;
            toSpot.y = 0f;
            float distance = toSpot.magnitude;

            if (State == EnemyState.AttackBase)
            {
                if (distance <= BaseArriveDistance + BaseLeaveBuffer)
                {
                    FacePosition(baseCenter);
                    return;
                }

                EnterState(EnemyState.MoveToBase);
            }

            if (State != EnemyState.MoveToBase) { EnterState(EnemyState.MoveToBase); }

            if (distance <= BaseArriveDistance)
            {
                EnterState(EnemyState.AttackBase);
                FacePosition(baseCenter);
                return;
            }

            // 다른 좀비에 밀리거나 플레이어를 쫓다 돌아온 경우에도 길이 이어지도록 간격을 두고 다시 깐다.
            repathTimer -= Time.deltaTime;
            if (repathTimer > 0f) { return; }

            repathTimer = stats.RepathInterval;
            if (agent.isOnNavMesh) { agent.SetDestination(baseAttackPoint); }
        }

        /// <summary>
        /// 지킬 집을 정해 준다. 이 좀비는 평소엔 attackPoint로 가서 집(baseHealth)을 할퀴고,
        /// 플레이어가 가까이 오면 플레이어를 쫓는다. WaveDirector가 좀비를 만든 직후 부른다.
        /// </summary>
        public void SetBaseTarget(Health baseHealth, Vector3 attackPoint, Vector3 center)
        {
            baseTarget = baseHealth;
            baseAttackPoint = attackPoint;
            baseCenter = center;
        }

        /// <summary>눈앞 부채꼴 안에서 벽에 가리지 않고 플레이어가 보이는지.</summary>
        private bool CanSeeTarget(float distanceToTarget)
        {
            // 레이캐스트 전에 거리로 먼저 거른다. 멀리 있는 몬스터는 매 프레임 레이를 쏘지 않는다.
            if (distanceToTarget > stats.DetectionRange) { return false; }

            return SightCone.CanSee(transform.position, transform.forward, target,
                stats.DetectionRange, stats.ViewAngle, stats.SightMask);
        }

        private bool CanStartAttack(float distanceToTarget)
        {
            if (IsRangedMode)
            {
                return distanceToTarget <= stats.ShootRange && gunner.HasLineOfFire();
            }

            return distanceToTarget <= stats.AttackRange && HasMeleeLineOfSight(stats.AttackRange);
        }

        /// <summary>
        /// 근접으로 닿는지: 플레이어까지 벽이 막지 않는지 (창문처럼 뚫린 곳은 통과).
        /// 막혀 있으면 멈추지 않고 경로대로 계속 걸어가 문으로 돌아 들어온다.
        /// </summary>
        private bool HasMeleeLineOfSight(float range)
        {
            return SightCone.CanSee(transform.position, transform.forward, target, range, HoldTrackingViewAngle, stats.SightMask);
        }

        /// <summary>멈춘 자리를 지킬지. 들어올 때보다 여유를 둬서 경계에서 깜빡이지 않게 한다.</summary>
        private bool CanKeepAttacking(float distanceToTarget)
        {
            if (IsRangedMode)
            {
                // 플레이어가 기둥 뒤로 숨으면 사선이 막히므로 다시 쫓아간다.
                return distanceToTarget <= stats.ShootRange + AttackRangeBuffer && gunner.HasLineOfFire();
            }

            float keepRange = stats.AttackRange + AttackRangeBuffer;
            return distanceToTarget <= keepRange && HasMeleeLineOfSight(keepRange);
        }

        private void TickCurrentState()
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    TickPatrol();
                    break;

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
            if (holdsAngle)
            {
                TickHoldChase();
                return;
            }

            // 매 프레임 SetDestination을 부르면 경로를 계속 다시 깐다. 간격을 두고 갱신한다.
            repathTimer -= Time.deltaTime;
            if (repathTimer > 0f) { return; }

            repathTimer = stats.RepathInterval;

            if (agent.isOnNavMesh) { agent.SetDestination(target.position); }
        }

        /// <summary>정해진 시간 동안 한 방향으로 걷고, 시간이 다 되면 새 방향을 뽑는다.</summary>
        private void TickPatrol()
        {
            if (holdsAngle)
            {
                // 추적을 포기했으면 원래 지키던 각으로 천천히 돌아선다.
                RotateTowards(holdRotation);
                return;
            }

            if (!hasPatrolHome || !agent.isOnNavMesh) { return; }

            patrolLegRemaining -= Time.deltaTime;
            if (patrolLegRemaining <= 0f) { StartPatrolLeg(); }
        }

        /// <summary>순찰 속도로 바꾸고 새 방향으로 걷기 시작한다. 추적을 포기했을 때도 여기로 돌아온다.</summary>
        private void ResumePatrol()
        {
            SetBaseSpeed(stats.PatrolSpeed);

            if (holdsAngle)
            {
                StopAgent();
                return;
            }

            if (!hasPatrolHome)
            {
                StopAgent();
                return;
            }

            if (!agent.isOnNavMesh) { return; }

            StartPatrolLeg();
        }

        /// <summary>
        /// 무작위 방향으로 '순찰 속도 × 구간 시간'만큼 떨어진 지점을 목적지로 잡는다.
        /// 벽에 바로 막히는 방향은 몇 번 다시 뽑고, 그래도 막히면 가장 멀리 갈 수 있는 방향을 쓴다.
        /// </summary>
        private void StartPatrolLeg()
        {
            patrolLegRemaining = stats.PatrolLegDuration;

            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit here, NavMeshSampleRadius, NavMesh.AllAreas))
            {
                return;
            }

            Vector3 origin = here.position;
            float legLength = stats.PatrolSpeed * stats.PatrolLegDuration;

            Vector3 bestEnd = origin;
            float bestClear = -1f;

            for (int i = 0; i < PatrolDirectionTries; i++)
            {
                Vector3 direction = PickPatrolDirection(origin);
                float clear = legLength;

                if (NavMesh.Raycast(origin, origin + direction * legLength, out NavMeshHit wall, NavMesh.AllAreas))
                {
                    clear = Mathf.Max(0f, wall.distance - PatrolWallMargin);
                }

                if (clear > bestClear)
                {
                    bestClear = clear;
                    bestEnd = origin + direction * clear;
                }

                if (clear >= legLength * PatrolMinClearRatio) { break; }
            }

            patrolDestination = bestEnd;
            agent.isStopped = false;
            agent.SetDestination(bestEnd);
        }

        /// <summary>
        /// 아무 방향이나 고른다. 단, 배치 위치에서 배회 반경보다 멀어졌으면 그쪽(배치 위치 쪽)으로 치우치게 고른다.
        /// 이게 없으면 한 방에 있던 몬스터들이 복도·다른 방으로 흩어져 스테이지 구성이 무너진다.
        /// </summary>
        private Vector3 PickPatrolDirection(Vector3 origin)
        {
            float yaw = Random.Range(0f, 360f);

            Vector3 toHome = patrolHome - origin;
            toHome.y = 0f;

            if (stats.PatrolLeashRadius > 0f && toHome.magnitude > stats.PatrolLeashRadius)
            {
                float homeYaw = Mathf.Atan2(toHome.x, toHome.z) * Mathf.Rad2Deg;
                yaw = homeYaw + Random.Range(-PatrolReturnHalfAngle, PatrolReturnHalfAngle);
            }

            return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        }

        /// <summary>
        /// 각을 지키는 몬스터의 추적: 걷지 않는다. 플레이어가 보이면 그쪽을 따라 돌고,
        /// 숨으면 마지막으로 본 곳을 계속 겨눈다 (벽 너머로 플레이어를 따라 돌지 않는다).
        /// </summary>
        private void TickHoldChase()
        {
            if (SightCone.CanSee(transform.position, transform.forward, target,
                    stats.DetectionRange, HoldTrackingViewAngle, stats.SightMask))
            {
                lastKnownTargetPosition = target.position;
            }

            FacePosition(lastKnownTargetPosition);
        }

        /// <summary>Y축만 돌려 플레이어 쪽을 본다. 기울어지면 캡슐이 바닥을 파고든다.</summary>
        private void FaceTarget()
        {
            if (holdsAngle) { lastKnownTargetPosition = target.position; }

            FacePosition(target.position);
        }

        private void FacePosition(Vector3 position)
        {
            Vector3 toPosition = position - transform.position;
            toPosition.y = 0f;

            if (toPosition.sqrMagnitude < Mathf.Epsilon) { return; }

            RotateTowards(Quaternion.LookRotation(toPosition, Vector3.up));
        }

        private void RotateTowards(Quaternion desired)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, desired, stats.AngularSpeed * Time.deltaTime);
        }

        private void EnterState(EnemyState next)
        {
            if (State == next) { return; }

            State = next;

            switch (next)
            {
                case EnemyState.Patrol:
                    ResumePatrol();
                    break;

                case EnemyState.Chase:
                    if (holdsAngle)
                    {
                        StopAgent();
                        break;
                    }

                    // 즉시 경로를 깔도록 타이머를 비운다.
                    repathTimer = 0f;
                    SetBaseSpeed(stats.MoveSpeed);
                    if (agent.isOnNavMesh) { agent.isStopped = false; }
                    break;

                case EnemyState.Attack:
                    StopAgent();
                    break;

                case EnemyState.MoveToBase:
                    repathTimer = 0f;
                    SetBaseSpeed(stats.MoveSpeed);
                    if (agent.isOnNavMesh) { agent.isStopped = false; }
                    break;

                case EnemyState.AttackBase:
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
        /// 시야·거리와 무관하게 플레이어 위치를 알고 끝까지 쫓게 한다 (맞았을 때와 같은 상태).
        /// 웨이브로 나온 적(WaveDirector)이 나오자마자 부른다.
        /// </summary>
        public void Alert()
        {
            if (State == EnemyState.Dead) { return; }

            isAlerted = true;
            if (holdsAngle && target != null) { lastKnownTargetPosition = target.position; }
            if (State == EnemyState.Patrol) { EnterState(EnemyState.Chase); }
        }

        /// <summary>
        /// 맞으면 시야·거리와 무관하게 추적을 시작한다.
        /// 이게 없으면 시야 밖(등 뒤·먼 거리)에서 총으로 일방적으로 저격할 수 있다.
        /// </summary>
        private void HandleDamaged(float amount)
        {
            // 각을 지키는 몬스터도 어디서 맞았는지는 안다 (Alert가 그쪽으로 돌려세운다).
            Alert();
            ApplyTagSlow(health.LastHit);
        }

        /// <summary>지금 상태의 최고 속도를 정한다. 실제 에이전트 속도는 여기에 총 맞은 감속을 곱한 값이다.</summary>
        private void SetBaseSpeed(float speed)
        {
            baseMoveSpeed = speed;
            agent.speed = baseMoveSpeed * tagSlow.SpeedMultiplier;
        }

        /// <summary>
        /// 총에 맞으면 맞은 순간 바로 느려진다 (발로란트 태깅). 에이전트는 속도를 가속도만큼만 줄이므로
        /// 최고 속도만 낮추면 늦게 느려진다 → 지금 속도도 새 최고 속도로 바로 자른다.
        /// </summary>
        private void ApplyTagSlow(DamageInfo hit)
        {
            if (hit.Slow <= 0f || hit.SlowDuration <= 0f) { return; }

            tagSlow.Apply(hit.Slow, hit.SlowDuration);
            agent.speed = baseMoveSpeed * tagSlow.SpeedMultiplier;

            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.velocity = Vector3.ClampMagnitude(agent.velocity, agent.speed);
            }
        }

        /// <summary>감속을 시간에 따라 풀고, 풀린 만큼 에이전트 최고 속도를 되돌린다.</summary>
        private void TickTagSlow(float deltaTime)
        {
            tagSlow.Tick(deltaTime);
            agent.speed = baseMoveSpeed * tagSlow.SpeedMultiplier;
        }

        private void HandleDied()
        {
            EnterState(EnemyState.Dead);
            Debug.Log($"[{nameof(EnemyBrain)}] {name} 사망. 막타: {health.LastHit.HitLabel}", this);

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

            SetBaseSpeed(stats.MoveSpeed);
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

            // 노랑 = 플레이어를 발견하는 눈앞 부채꼴 시야
            Gizmos.color = new Color(1f, 0.92f, 0.2f, 0.8f);
            DrawSightConeGizmo();

            // 초록 = 배회 반경 (이 밖으로 나가면 배치 위치 쪽으로 돌아온다). Play 중엔 지금 향하는 지점도 잇는다
            Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.9f);
            Vector3 home = Application.isPlaying && hasPatrolHome ? patrolHome : transform.position;
            if (!holdsAngle && stats.PatrolLeashRadius > 0f) { DrawCircleGizmo(home, stats.PatrolLeashRadius); }
            if (Application.isPlaying && !holdsAngle && State == EnemyState.Patrol)
            {
                Gizmos.DrawLine(transform.position, patrolDestination);
            }

            // 주황 = 추적을 포기하는 거리
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, stats.LoseTargetRange);

            // 하늘색 = 탄이 남았을 때 멈춰서 쏘는 거리 (총을 가진 몬스터만)
            EnemyGunner gizmoGunner = GetComponent<EnemyGunner>();
            if (gizmoGunner != null && gizmoGunner.enabled)
            {
                Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.7f);
                Gizmos.DrawWireSphere(transform.position, stats.ShootRange);
            }

            // 주황 선 = 집을 노릴 때 가는 두드리는 자리
            if (Application.isPlaying && baseTarget != null)
            {
                Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
                Gizmos.DrawLine(transform.position, baseAttackPoint);
            }

            // 빨강 = 근접하려고 멈추는 거리 (총이 있으면 탄을 다 쓴 뒤) (실제 타격 범위는 EnemyAttacker가 그린다)
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, stats.AttackRange);
        }

        private static void DrawCircleGizmo(Vector3 center, float radius)
        {
            const int Segments = 32;

            Vector3 previous = center + Vector3.forward * radius;
            for (int i = 1; i <= Segments; i++)
            {
                float angle = i * 360f / Segments;
                Vector3 point = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }

        private void DrawSightConeGizmo()
        {
            const int Segments = 24;

            Vector3 origin = transform.position;
            float half = stats.ViewAngle * 0.5f;
            Vector3 previous = origin + Quaternion.AngleAxis(-half, Vector3.up) * transform.forward * stats.DetectionRange;

            Gizmos.DrawLine(origin, previous);
            for (int i = 1; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(-half, half, i / (float)Segments);
                Vector3 point = origin + Quaternion.AngleAxis(angle, Vector3.up) * transform.forward * stats.DetectionRange;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(origin, previous);
        }
    }
}
