using System;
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
        /// </summary>
        Patrol,

        /// <summary>
        /// 소리를 들었거나 쫓던 플레이어를 놓쳤다. 그 자리로 가서 잠깐 두리번거린 뒤 거기서부터 다시 배회한다.
        /// 가는 길에 플레이어를 보면 바로 쫓는다.
        /// </summary>
        Investigate,

        /// <summary>플레이어를 향해 NavMesh 경로로 이동한다.</summary>
        Chase,

        /// <summary>
        /// 공격 거리 안이고 사이에 가리는 것이 없다. 멈춰서 플레이어를 바라보며 할퀸다.
        /// </summary>
        Attack,

        /// <summary>사망. 더 이상 어떤 전이도 일어나지 않는다.</summary>
        Dead
    }

    /// <summary>
    /// 몬스터 단일 상태 머신: Patrol → (Investigate) → Chase → Attack → Dead.
    /// 소리(NoiseBus)를 들으면 살피러 가고, 손전등(IVisibility)에 비춰지면 곧 알아챈다. 불을 끈 플레이어는 가까이 와야 보인다.
    /// 발견은 눈앞 부채꼴 시야(SightCone)로 한다: 거리·각도 안이고 벽에 가리지 않아야 한다.
    /// 순찰 중에는 걷는 방향이 곧 시선이라, 등 뒤로 몰래 다가갈 수 있다 (방향이 자주 바뀌니 운도 따른다).
    /// 일단 발견하면 추적은 거리만 본다 (모퉁이로 숨어도 쫓아오고, 우회는 NavMesh가 처리).
    /// 공격은 근접뿐이다: 공격 거리까지 붙어서 할퀸다 (EnemyAttacker).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class EnemyBrain : MonoBehaviour, IFootstepMotion
    {
        private const string PlayerTag = "Player";

        /// <summary>공격 사거리 경계에서 Chase↔Attack이 깜빡이지 않도록 두는 여유 (m).</summary>
        private const float AttackRangeBuffer = 0.5f;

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

        /// <summary>방향을 따지지 않고 가려졌는지만 볼 때 쓰는 시야각 (°). 이미 쫓는 중이거나 불빛에 비춰졌을 때.</summary>
        private const float AllAroundViewAngle = 360f;

        /// <summary>쫓는 동안 플레이어가 보이는지 다시 확인하는 간격 (초).</summary>
        private const float SightCheckInterval = 0.25f;

        /// <summary>소리 난 곳에 이만큼(m) 가까이 가면 도착한 것으로 친다.</summary>
        private const float InvestigateArriveDistance = 1.3f;

        /// <summary>소리 난 곳을 정확히는 모른다: 거리의 이 비율만큼 어긋난 자리로 간다 (한 점에 겹쳐 서지 않게도 한다).</summary>
        private const float HearingErrorRatio = 0.15f;
        private const float MinHearingError = 1.5f;

        /// <summary>먼 길은 한 번에 끝까지 못 찾는다(PathPartial). 도중에 멈추면 이만큼까지 다시 찾는다.</summary>
        private const int InvestigateRepathTries = 6;
        private const float InvestigateSampleRadius = 6f;

        /// <summary>두리번거릴 때 좌우로 도는 각도(°)와 빠르기.</summary>
        private const float LookAroundAngle = 70f;
        private const float LookAroundSpeed = 1.6f;

        /// <summary>듣고 나서 움직이기까지 걸리는 시간 (초). 여럿이 한꺼번에 돌아서면 기계 같다.</summary>
        private const float MaxReactionDelay = 0.8f;

        [SerializeField] private EnemyStats stats;

        /// <summary>이 몬스터의 튜닝값.</summary>
        public EnemyStats Stats => stats;

        [Tooltip("비워두면 Awake에서 Player 태그를 가진 오브젝트를 찾는다.")]
        [SerializeField] private Transform target;

        private NavMeshAgent agent;
        private Health health;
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

        /// <summary>쫓는 동안 플레이어를 마지막으로 본 위치. 놓치면 여기를 살피러 간다.</summary>
        private Vector3 lastKnownTargetPosition;

        /// <summary>플레이어의 Health. 죽은 플레이어는 쫓지 않는다.</summary>
        private Health targetHealth;

        /// <summary>플레이어가 얼마나 눈에 띄는지 (손전등). 없으면 늘 그대로 보인다.</summary>
        private IVisibility targetVisibility;

        private float lightExposure;
        private float sightCheckRemaining;
        private float unseenTime;
        private Vector3 investigatePoint;
        private Quaternion lookAroundBase;
        private float reactionRemaining;
        private float lookRemaining;
        private int repathTriesLeft;
        private bool isLookingAround;

        public EnemyState State { get; private set; } = EnemyState.Patrol;

        /// <summary>지금 플레이어를 쫓거나 때리는 좀비들. 긴장 음악이 수를 본다.</summary>
        private static readonly System.Collections.Generic.HashSet<EnemyBrain> Hunters = new System.Collections.Generic.HashSet<EnemyBrain>();
        public static int HuntingCount => Hunters.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() => Hunters.Clear();

        /// <summary>상태가 바뀌었다 (목소리·긴장 음악).</summary>
        public event Action<EnemyState> OnStateChanged;

        /// <summary>추적 대상 (보통 플레이어). 없으면 null.</summary>
        public Transform Target => target;

        /// <summary>총에 맞아 느려진 비율을 곱한 값 (1 = 그대로).</summary>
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

        /// <summary>
        /// 현재 속도 ÷ 추적(최고) 속도 (0~1). 0이면 멈춤. 플레이어의 PlayerMover.NormalizedSpeed와 같은 의미라
        /// 탄 퍼짐 규칙을 그대로 공유한다. 순찰 속도가 바뀌어도 기준이 흔들리지 않게 스탯의 이동 속도로 나눈다.
        /// </summary>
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

            if (target == null) { TryResolveTargetByTag(); }
            if (target != null) { targetHealth = target.GetComponent<Health>(); targetVisibility = target.GetComponent<IVisibility>(); }

            ApplyStats();
        }

        /// <summary>배회 기준점은 NavMesh 위에서 찾아야 하므로 에이전트가 자리를 잡은 뒤(Start)에 잡는다.</summary>
        private void Start()
        {
            hasPatrolHome = NavMesh.SamplePosition(transform.position, out NavMeshHit home, NavMeshSampleRadius, NavMesh.AllAreas);
            patrolHome = home.position;

            if (State != EnemyState.Patrol) { return; }

            ResumePatrol();

            // 모두 같은 박자로 방향을 바꾸면 어색하므로 첫 구간 길이만 흩뜨린다.
            patrolLegRemaining *= UnityEngine.Random.value;
        }

        private void OnEnable()
        {
            health.OnDamaged += HandleDamaged;
            NoiseBus.OnNoise += HandleNoise;
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            health.OnDamaged -= HandleDamaged;
            NoiseBus.OnNoise -= HandleNoise;
            Hunters.Remove(this);
            health.OnDied -= HandleDied;
        }

        private void Update()
        {
            if (State == EnemyState.Dead) { return; }

            TickTagSlow(Time.deltaTime);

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
                case EnemyState.Investigate:
                    if (CanSeeTarget(distanceToTarget) || NoticesLight(distanceToTarget)) { EnterState(EnemyState.Chase); }
                    break;

                case EnemyState.Chase:
                    // 맞아서 경계된 몬스터는 사거리 밖으로 벗어나도 끝까지 쫓아온다.
                    if (!isAlerted && HasLostTarget(distanceToTarget)) { Investigate(lastKnownTargetPosition); }
                    else if (CanStartAttack(distanceToTarget)) { EnterState(EnemyState.Attack); }
                    break;

                case EnemyState.Attack:
                    // 탄을 다 쓰는 순간 근접 거리 기준으로 바뀌므로 저절로 다시 다가간다.
                    if (!CanKeepAttacking(distanceToTarget)) { EnterState(EnemyState.Chase); }
                    break;
            }
        }

        /// <summary>눈앞 부채꼴 안에서 벽에 가리지 않고 플레이어가 보이는지.</summary>
        private bool CanSeeTarget(float distanceToTarget)
        {
            // 레이캐스트 전에 거리로 먼저 거른다. 멀리 있는 몬스터는 매 프레임 레이를 쏘지 않는다.
            float range = stats.DetectionRange * Visibility;
            if (distanceToTarget > range) { return false; }

            return SightCone.CanSee(transform.position, transform.forward, target, range, stats.ViewAngle, stats.SightMask);
        }

        private float Visibility => targetVisibility != null ? targetVisibility.VisibilityMultiplier : 1f;

        /// <summary>손전등에 계속 비춰지면 등을 돌리고 있어도 알아챈다.</summary>
        private bool NoticesLight(float distanceToTarget)
        {
            bool isLit = targetVisibility != null && targetVisibility.IsShiningOn(transform.position)
                && SightCone.CanSee(transform.position, transform.forward, target, distanceToTarget + 1f, AllAroundViewAngle, stats.SightMask);
            lightExposure = isLit ? lightExposure + Time.deltaTime : 0f;
            return isLit && lightExposure >= stats.LightNoticeTime;
        }

        /// <summary>쫓던 플레이어를 놓쳤는지: 너무 멀거나, 한동안 못 봤다. 불을 끄면 못 보는 거리가 짧아져 따돌리기 쉽다.</summary>
        private bool HasLostTarget(float distanceToTarget)
        {
            if (distanceToTarget > stats.LoseTargetRange) { return true; }

            unseenTime += Time.deltaTime;
            sightCheckRemaining -= Time.deltaTime;
            if (sightCheckRemaining <= 0f)
            {
                sightCheckRemaining = SightCheckInterval;
                float range = stats.LoseTargetRange * Visibility;
                if (SightCone.CanSee(transform.position, transform.forward, target, range, AllAroundViewAngle, stats.SightMask))
                {
                    unseenTime = 0f;
                    lastKnownTargetPosition = target.position;
                }
            }

            return unseenTime > stats.LoseSightTime;
        }

        /// <summary>소리를 들었다. 쫓는 중이면 무시한다.</summary>
        private void HandleNoise(Vector3 position, float radius)
        {
            if (State != EnemyState.Patrol && State != EnemyState.Investigate) { return; }

            float distance = Vector3.Distance(transform.position, position);
            if (distance > radius) { return; }

            Vector2 error = UnityEngine.Random.insideUnitCircle * Mathf.Max(MinHearingError, distance * HearingErrorRatio);
            Investigate(position + new Vector3(error.x, 0f, error.y));
        }

        /// <summary>그 자리로 살피러 간다.</summary>
        private void Investigate(Vector3 point)
        {
            // 가는 중에 새 소리가 나면 목적지만 바꾼다. 이미 움직이고 있으면 다시 머뭇거리지 않는다.
            bool alreadyMoving = State == EnemyState.Investigate && reactionRemaining <= 0f;
            investigatePoint = NavMesh.SamplePosition(point, out NavMeshHit hit, InvestigateSampleRadius, NavMesh.AllAreas) ? hit.position : point;
            repathTriesLeft = InvestigateRepathTries;
            isLookingAround = false;
            reactionRemaining = alreadyMoving ? 0f : UnityEngine.Random.Range(0.1f, MaxReactionDelay);
            EnterState(EnemyState.Investigate);
            if (alreadyMoving) { GoToInvestigatePoint(); }
        }

        private void GoToInvestigatePoint()
        {
            if (!agent.isOnNavMesh) { return; }

            agent.isStopped = false;
            agent.SetDestination(investigatePoint);
        }

        private void TickInvestigate()
        {
            if (!agent.isOnNavMesh) { return; }

            if (reactionRemaining > 0f)
            {
                reactionRemaining -= Time.deltaTime;
                FacePosition(investigatePoint);
                if (reactionRemaining <= 0f) { GoToInvestigatePoint(); }
                return;
            }

            if (isLookingAround)
            {
                lookRemaining -= Time.deltaTime;
                float yaw = Mathf.Sin((stats.InvestigateLookTime - lookRemaining) * LookAroundSpeed) * LookAroundAngle;
                RotateTowards(lookAroundBase * Quaternion.Euler(0f, yaw, 0f));
                if (lookRemaining <= 0f)
                {
                    // 여기서부터 다시 배회한다 → 소리를 낸 곳 둘레에 좀비가 모인다.
                    patrolHome = transform.position;
                    EnterState(EnemyState.Patrol);
                }

                return;
            }

            if (agent.pathPending || agent.remainingDistance > InvestigateArriveDistance) { return; }

            if (Vector3.Distance(transform.position, investigatePoint) > InvestigateArriveDistance * 3f && repathTriesLeft-- > 0)
            {
                GoToInvestigatePoint();
                return;
            }

            StopAgent();
            isLookingAround = true;
            lookRemaining = stats.InvestigateLookTime;
            lookAroundBase = transform.rotation;
        }

        private bool CanStartAttack(float distanceToTarget)
        {
            return distanceToTarget <= stats.AttackRange && HasMeleeLineOfSight(stats.AttackRange);
        }

        /// <summary>
        /// 근접으로 닿는지: 플레이어까지 나무·바위가 막지 않는지.
        /// 막혀 있으면 멈추지 않고 경로대로 계속 걸어 돌아온다.
        /// </summary>
        private bool HasMeleeLineOfSight(float range)
        {
            return SightCone.CanSee(transform.position, transform.forward, target, range, AllAroundViewAngle, stats.SightMask);
        }

        /// <summary>멈춘 자리를 지킬지. 들어올 때보다 여유를 둬서 경계에서 깜빡이지 않게 한다.</summary>
        private bool CanKeepAttacking(float distanceToTarget)
        {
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

                case EnemyState.Investigate:
                    TickInvestigate();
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
            // 매 프레임 SetDestination을 부르면 경로를 계속 다시 깐다. 간격을 두고 갱신한다.
            repathTimer -= Time.deltaTime;
            if (repathTimer > 0f) { return; }

            repathTimer = stats.RepathInterval;

            if (agent.isOnNavMesh) { agent.SetDestination(target.position); }
        }

        /// <summary>정해진 시간 동안 한 방향으로 걷고, 시간이 다 되면 새 방향을 뽑는다.</summary>
        private void TickPatrol()
        {
            if (!hasPatrolHome || !agent.isOnNavMesh) { return; }

            patrolLegRemaining -= Time.deltaTime;
            if (patrolLegRemaining <= 0f) { StartPatrolLeg(); }
        }

        /// <summary>순찰 속도로 바꾸고 새 방향으로 걷기 시작한다. 추적을 포기했을 때도 여기로 돌아온다.</summary>
        private void ResumePatrol()
        {
            SetBaseSpeed(stats.PatrolSpeed);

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
            float yaw = UnityEngine.Random.Range(0f, 360f);

            Vector3 toHome = patrolHome - origin;
            toHome.y = 0f;

            if (stats.PatrolLeashRadius > 0f && toHome.magnitude > stats.PatrolLeashRadius)
            {
                float homeYaw = Mathf.Atan2(toHome.x, toHome.z) * Mathf.Rad2Deg;
                yaw = homeYaw + UnityEngine.Random.Range(-PatrolReturnHalfAngle, PatrolReturnHalfAngle);
            }

            return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        }

        /// <summary>Y축만 돌려 플레이어 쪽을 본다. 기울어지면 캡슐이 바닥을 파고든다.</summary>
        private void FaceTarget() => FacePosition(target.position);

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

                case EnemyState.Investigate:
                    SetBaseSpeed(stats.InvestigateSpeed);
                    StopAgent();
                    break;

                case EnemyState.Chase:
                    // 즉시 경로를 깔도록 타이머를 비운다.
                    repathTimer = 0f;
                    unseenTime = 0f;
                    lightExposure = 0f;
                    if (target != null) { lastKnownTargetPosition = target.position; }
                    SetBaseSpeed(stats.MoveSpeed);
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

            if (next == EnemyState.Chase || next == EnemyState.Attack) { Hunters.Add(this); }
            else { Hunters.Remove(this); }

            OnStateChanged?.Invoke(next);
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
        /// 맞았을 때 부른다. 나중에 총소리에 모여들게 할 때도 쓸 수 있다.
        /// </summary>
        public void Alert()
        {
            if (State == EnemyState.Dead) { return; }

            isAlerted = true;
            if (State == EnemyState.Patrol || State == EnemyState.Investigate) { EnterState(EnemyState.Chase); }
        }

        /// <summary>
        /// 맞으면 시야·거리와 무관하게 추적을 시작한다.
        /// 이게 없으면 시야 밖(등 뒤·먼 거리)에서 총으로 일방적으로 저격할 수 있다.
        /// </summary>
        private void HandleDamaged(float amount)
        {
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
            if (stats.PatrolLeashRadius > 0f) { DrawCircleGizmo(home, stats.PatrolLeashRadius); }
            if (Application.isPlaying && State == EnemyState.Patrol)
            {
                Gizmos.DrawLine(transform.position, patrolDestination);
            }

            // 주황 = 추적을 포기하는 거리
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, stats.LoseTargetRange);

            // 빨강 = 근접하려고 멈추는 거리 (실제 타격 범위는 EnemyAttacker가 그린다)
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
