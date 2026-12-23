using Allike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Player
{
    /// <summary>
    /// 1인칭 이동. 마우스 좌우로 몸을, 위아래로 고개(피치)를 돌리고, WASD는 몸 기준으로 움직인다.
    /// 고개는 몸을 기울이지 않고 LookRotation으로만 알려준다. 카메라와 총이 같은 값을 읽어서 화면 중앙 = 탄 방향이 된다.
    /// 경로 찾기는 쓰지 않고 NavMeshAgent.Move로 입력만큼 밀어준다.
    /// 그래서 벽 충돌은 따로 물리 설정 없이 구워둔 NavMesh 경계가 처리한다.
    /// 몸(transform)은 에이전트가 아니라 이 스크립트가 옮긴다 (agent.updatePosition = false).
    /// 땅에선 agent.Move로 NavMesh 위 자리를 옮긴 뒤 몸을 그 자리 + 기준 높이에 맞춘다.
    /// 공중(점프, 발로란트 근사)에선 NavMesh를 떠나 물리 충돌(airObstacleMask)로만 막는다 → 발이 장애물보다 높으면
    /// 통나무처럼 낮은 것을 넘을 수 있다. 착지하면 가장 가까운 NavMesh 자리로 에이전트를 옮긴다 (Warp).
    /// 공중에선 마찰이 없어 뛴 순간의 속도가 이어진다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class PlayerMover : MonoBehaviour, IFootstepMotion
    {
        /// <summary>이 속도(m/s) 미만이면 멈춘 것으로 본다.</summary>
        private const float MovingSpeedThreshold = 0.05f;

        /// <summary>PlayerStats가 없을 때 쓰는 1인칭 마우스 감도 (도/픽셀).</summary>
        private const float DefaultLookSensitivity = 0.12f;

        /// <summary>PlayerStats가 없을 때 쓰는 1인칭 눈 높이 (몸 기준점에서 m).</summary>
        private const float DefaultEyeHeight = 0.6f;

        /// <summary>고개를 들거나 숙일 수 있는 최대 각도 (도). 90°면 정면 방향 계산이 뒤집힌다.</summary>
        private const float MaxLookPitch = 85f;

        /// <summary>몸끼리 딱 붙어 떨리지 않도록 남겨두는 틈 (m).</summary>
        private const float CollisionSkin = 0.05f;

        [SerializeField] private PlayerStats stats;
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("몸으로 밀고 지나갈 수 없는 대상의 레이어 (보통 Enemy). 벽은 NavMesh가 막으므로 넣지 않는다.")]
        [SerializeField] private LayerMask bodyBlockMask;

        [Tooltip("공중에서 몸을 막는 것의 레이어 (보통 Default = 나무 줄기·바위·통나무·집 벽·천장). 땅에선 NavMesh가 막고, 공중에선 이걸로 막는다. 발이 장애물 위로 높으면 넘어간다")]
        [SerializeField] private LayerMask airObstacleMask;

        /// <summary>공중 충돌 검사에서 몸과 장애물 사이에 남기는 틈 (m). 발바닥도 이만큼 띄워 땅에 걸리지 않게 한다.</summary>
        private const float AirSkin = 0.05f;

        /// <summary>
        /// 공중에서 NavMesh를 이만큼(m)까지만 벗어날 수 있다. 통나무를 넘을 땐 NavMesh가 끊긴 폭이 약 1.3m라 한가운데도 0.65m 안.
        /// 맵 끝(NavMesh가 끝나는 곳) 밖으로 뛰어나가지 못하게 막는다.
        /// </summary>
        private const float AirOffMeshTolerance = 1f;

        /// <summary>착지할 때 이 거리(m) 안에서 가장 가까운 NavMesh 자리를 찾아 에이전트를 옮긴다.</summary>
        private const float LandingSampleRadius = 2f;

        /// <summary>통나무 위에 얹혔는데 이보다 느리면(m/s) 서 있지 않고 가까운 땅 쪽으로 미끄러뜨린다.</summary>
        private const float RestingMinSpeed = 0.5f;

        /// <summary>통나무 위에서 미끄러져 내려오는 속도 (m/s).</summary>
        private const float RestingSlideSpeed = 1.5f;

        /// <summary>이보다 법선이 위를 보면 걸을 수 있는 비탈 (NavMesh 굽기 경사 45°와 같다: cos 45°).</summary>
        private const float WalkableSlopeNormalY = 0.7071f;

        /// <summary>공중 충돌 검사가 한 번에 볼 수 있는 수. 넘치면 나머지는 무시된다.</summary>
        private const int AirHitCapacity = 16;

        /// <summary>PlayerStats가 없을 때 쓰는 점프 값 (발로란트 근사와 같은 값).</summary>
        private const float DefaultJumpHeight = 1.15f;
        private const float DefaultJumpAirTime = 0.672f;
        private const float DefaultAirAcceleration = 5f;

        private readonly RaycastHit[] airHits = new RaycastHit[AirHitCapacity];
        private readonly Collider[] airOverlaps = new Collider[AirHitCapacity];

        private NavMeshAgent agent;
        private Health health;
        private Vector3 velocity;

        /// <summary>
        /// 들고 있는 총이 정하는 이동 속도 배율 (빈손·칼 = 1, 소총 0.8). PlayerGunner가 총을 들 때 넣는다.
        /// 이동 코드는 총을 모르고 이 숫자만 안다.
        /// </summary>
        private float speedMultiplier = 1f;
        private float lookSensitivityMultiplier = 1f;

        /// <summary>PlayerStats가 없을 때 쓸 원래 NavMeshAgent 속도. 배율을 곱한 값을 agent.speed에 다시 넣으므로 처음 값을 따로 둔다.</summary>
        private float fallbackAgentSpeed;

        /// <summary>고개 각도 (도). +가 위.</summary>
        private float lookPitch;

        /// <summary>프리팹에 정해진 NavMeshAgent 기준 높이 (몸 기준점이 NavMesh에서 떠 있는 높이, m). 몸 높이 = 땅 + 이 값 + 점프 높이.</summary>
        private float groundBaseOffset;

        /// <summary>
        /// 공중에서 땅으로 보는 높이 (m). 뛴 자리의 NavMesh 높이로 시작하고,
        /// 산(Terrain)에선 날아가는 동안 발밑 지형 높이로 계속 바뀐다 (TrackTerrainBelow). 숲은 평평해서 그대로다.
        /// </summary>
        private float airGroundY;

        /// <summary>발이 땅에서 떠 있는 높이 (m). 땅에 있으면 0.</summary>
        private float heightAboveGround;

        /// <summary>위아래 속도 (m/s, +가 위). 땅에 있으면 0.</summary>
        private float verticalVelocity;

        private bool isGrounded = true;

        /// <summary>마지막으로 땅에 닿은 뒤 지난 시간 (초). 착지 직후 탄 퍼짐(GunData)에 쓴다. 한 번도 뛰지 않았으면 무한대.</summary>
        private float timeSinceLanded = float.PositiveInfinity;

        /// <summary>
        /// 총 반동으로 시선이 밀려난 양 (도). x = 오른쪽, y = 위.
        /// 마우스로 돌린 시선(몸 방향·lookPitch) 위에 따로 얹는다 → 쏘는 동안 마우스를 내려 잡을 수 있고,
        /// 놓으면 이것만 0으로 돌아온다 (반동을 잡느라 내린 만큼은 그대로 남는다).
        /// 한 프레임에 튀지 않고 recoilTarget을 부드럽게 따라간다. 화면과 탄 방향은 이 값을 쓴다.
        /// </summary>
        private Vector2 recoilOffset;

        /// <summary>반동이 결국 가야 할 곳 (도). 쏠 때 바로 더해지고 회복 때 0으로 줄어든다. recoilOffset이 이걸 따라간다.</summary>
        private Vector2 recoilTarget;

        /// <summary>recoilOffset이 recoilTarget을 따라가는 속도 (도/초, SmoothDamp용).</summary>
        private Vector2 recoilVelocity;

        /// <summary>반동이 시선에 실리는 부드러움 (초). 들고 있는 총이 정한다. 0이면 한 프레임에 바로 튄다.</summary>
        private float recoilSmoothTime;

        /// <summary>살아 있는지. 죽으면 입력을 받지 않는다.</summary>
        public bool IsAlive => health == null || health.IsAlive;

        /// <summary>땅에 서 있는지. 공중이면 false.</summary>
        public bool IsGrounded => isGrounded;

        /// <summary>점프로 공중에 떠 있는지. 공중에선 탄 퍼짐이 커진다.</summary>
        public bool IsAirborne => !isGrounded;

        /// <summary>발이 땅에서 떠 있는 높이 (m).</summary>
        public float HeightAboveGround => heightAboveGround;

        /// <summary>마지막으로 착지한 뒤 지난 시간 (초). 공중이거나 한 번도 뛰지 않았으면 무한대.</summary>
        public float TimeSinceLanded => isGrounded ? timeSinceLanded : float.PositiveInfinity;

        /// <summary>실제로 움직이고 있는지. 애니메이션/연출 연결용.</summary>
        public bool IsMoving => velocity.sqrMagnitude > MovingSpeedThreshold * MovingSpeedThreshold;

        /// <summary>현재 이동 속도 (m/s, 월드 기준). 벽에 막히면 막힌 만큼 줄어든다.</summary>
        public Vector3 Velocity => velocity;

        /// <summary>들고 있는 총에 따른 이동 속도 배율. 1 = 빈손·칼 속도.</summary>
        public float SpeedMultiplier => speedMultiplier;

        /// <summary>수평 속력 (m/s). 발자국 소리(FootstepEmitter)가 걸음 간격을 정할 때 쓴다.</summary>
        public float GroundSpeed => new Vector2(velocity.x, velocity.z).magnitude;

        /// <summary>현재 속도 ÷ 최고 속도 (0~1). 0이면 멈춤. 벽에 막혀 제자리걸음이면 실제 이동이 없으니 0에 가깝다.</summary>
        public float NormalizedSpeed => MoveSpeed > 0f ? Mathf.Clamp01(velocity.magnitude / MoveSpeed) : 0f;

        /// <summary>눈 위치 (월드). 카메라가 여기 붙고 사격도 여기서 나간다.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * EyeHeight;

        /// <summary>시선 회전 = 몸의 좌우 방향 + 고개 위아래 + 반동.</summary>
        public Quaternion LookRotation => Quaternion.Euler(
            -Mathf.Clamp(lookPitch + recoilOffset.y, -MaxLookPitch, MaxLookPitch),
            transform.eulerAngles.y + recoilOffset.x,
            0f);

        /// <summary>지금 반동으로 밀려난 시선 (도). x = 오른쪽, y = 위.</summary>
        public Vector2 RecoilOffset => recoilOffset;

        /// <summary>시선 방향 (3D, 정규화). 화면 중앙이 가리키는 방향이다.</summary>
        public Vector3 LookDirection => LookRotation * Vector3.forward;

        /// <summary>지금 들고 있는 총 기준 달리기 최고 속도. 탄 퍼짐 구간(NormalizedSpeed)도 이 값 기준이라, 소총을 들고 끝까지 달리면 달리기 퍼짐이다.</summary>
        private float MoveSpeed => (stats != null ? stats.MoveSpeed : fallbackAgentSpeed) * speedMultiplier;
        private float WalkSpeed => (stats != null ? stats.WalkSpeed : fallbackAgentSpeed) * speedMultiplier;
        private float Acceleration => stats != null ? stats.Acceleration : agent.acceleration;
        private float Deceleration => stats != null ? stats.Deceleration : agent.acceleration;
        private float LookSensitivity => stats != null ? stats.FirstPersonLookSensitivity : DefaultLookSensitivity;
        private float EyeHeight => stats != null ? stats.FirstPersonEyeHeight : DefaultEyeHeight;
        private float JumpGravity => stats != null ? stats.JumpGravity : 8f * DefaultJumpHeight / (DefaultJumpAirTime * DefaultJumpAirTime);
        private float JumpVelocity => stats != null ? stats.JumpVelocity : 4f * DefaultJumpHeight / DefaultJumpAirTime;
        private float AirAcceleration => stats != null ? stats.AirAcceleration : DefaultAirAcceleration;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            fallbackAgentSpeed = agent.speed;
            groundBaseOffset = agent.baseOffset;
            health = GetComponent<Health>();

            // 몸의 방향은 이동 방향이 아니라 마우스가 정한다. 에이전트가 회전을 건드리지 않게 한다.
            agent.updateRotation = false;

            // 몸 위치도 이 스크립트가 정한다. 공중에선 NavMesh를 떠나 장애물을 넘어야 하기 때문이다.
            agent.updatePosition = false;

            ApplyStats();
        }

        private void OnEnable()
        {
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            health.OnDied -= HandleDied;
        }

        private void Update()
        {
            if (inputReader == null) { return; }

            float deltaTime = Time.deltaTime;
            TickRecoil(deltaTime);

            // 회전을 먼저 해야 같은 프레임의 WASD가 새 정면 기준으로 움직인다.
            TurnWithMouse(inputReader.LookDelta);

            // 뛰는 프레임부터 공중 이동(마찰 없음)을 쓴다 → 달리다 뛰면 그 속도 그대로 날아간다.
            if (inputReader.WasJumpPressedThisFrame) { TryJump(); }

            ApplyMovement(inputReader.MoveInput, inputReader.IsWalkHeld, deltaTime);

            // 높이는 수평 이동 뒤에 바꾼다. 카메라(LateUpdate)는 같은 프레임의 위치를 본다.
            TickVertical(deltaTime);
        }

        /// <summary>땅에 서 있으면 뛴다. 공중에선 다시 뛸 수 없다 (이단 점프 없음).</summary>
        private void TryJump()
        {
            if (!isGrounded || !agent.isOnNavMesh) { return; }

            isGrounded = false;
            verticalVelocity = JumpVelocity;
            // nextPosition은 기준 높이(baseOffset)까지 더한 몸 자리다. 땅 = 거기서 기준 높이를 뺀 곳.
            airGroundY = agent.nextPosition.y - groundBaseOffset;
        }

        /// <summary>
        /// 공중이면 중력으로 높이를 바꾸고, 땅에 닿으면 착지한다.
        /// 중력이 일정하므로 프레임마다 정확한 포물선 식으로 옮긴다 → 프레임 속도와 상관없이 최고 높이·체공 시간이 같다.
        /// </summary>
        private void TickVertical(float deltaTime)
        {
            if (isGrounded)
            {
                timeSinceLanded += deltaTime;
                return;
            }

            TrackTerrainBelow();

            float gravity = JumpGravity;
            float nextHeight = heightAboveGround + verticalVelocity * deltaTime - 0.5f * gravity * deltaTime * deltaTime;
            float nextVelocity = verticalVelocity - gravity * deltaTime;

            if (nextHeight <= 0f)
            {
                LandOnNavMesh();
                return;
            }

            // 올라가다 천장(집 지붕 아래)에 머리가 닿으면 거기서 떨어지기 시작하고,
            // 내려가다 통나무 위에 발이 닿으면 그 위에 얹힌다 (계속 움직이면 미끄러져 내려온다).
            // 지금 자리부터 이미 겹쳐 있으면(있어선 안 되지만) 막지 않는다 → 공중에 갇히지 않게.
            if (IsBodyBlockedAt(nextHeight) && !IsBodyBlockedAt(heightAboveGround))
            {
                if (nextVelocity < 0f) { SlideOffIfResting(); }

                nextHeight = heightAboveGround;
                nextVelocity = 0f;
            }

            heightAboveGround = nextHeight;
            verticalVelocity = nextVelocity;
            PlaceAirborneBody();
        }

        /// <summary>
        /// 비탈: 발의 실제 높이는 그대로 두고 '땅'만 지금 발밑의 지형 높이로 바꾼다.
        /// 그래야 내리막으로 뛰면 더 오래 떨어지고, 오르막으로 뛰면 더 일찍 땅에 닿는다. 지형이 없는 맵에선 아무것도 안 한다.
        /// </summary>
        private void TrackTerrainBelow()
        {
            Vector3 position = transform.position;
            float feetY = airGroundY + heightAboveGround;

            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                Vector3 local = position - terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z) { continue; }

                airGroundY = terrain.SampleHeight(position) + terrain.transform.position.y;
                heightAboveGround = feetY - airGroundY;
                return;
            }
        }

        /// <summary>
        /// 통나무 위에 얹혀 거의 멈췄으면 가장 가까운 땅(NavMesh) 쪽으로 밀어 준다.
        /// 공중 판정이라 그 위에선 다시 뛸 수 없으므로, 서 있게 두면 키를 누를 때까지 갇힌다.
        /// </summary>
        private void SlideOffIfResting()
        {
            Vector3 flat = velocity;
            flat.y = 0f;
            if (flat.sqrMagnitude >= RestingMinSpeed * RestingMinSpeed) { return; }

            Vector3 feet = transform.position;
            feet.y = airGroundY;
            if (!NavMesh.SamplePosition(feet, out NavMeshHit hit, LandingSampleRadius, NavMesh.AllAreas)) { return; }

            Vector3 toGround = hit.position - feet;
            toGround.y = 0f;
            if (toGround.sqrMagnitude < Mathf.Epsilon) { return; }

            velocity = toGround.normalized * RestingSlideSpeed;
        }

        /// <summary>공중 몸을 (지금 수평 자리, 땅 + 기준 높이 + 점프 높이)에 둔다.</summary>
        private void PlaceAirborneBody()
        {
            Vector3 position = transform.position;
            position.y = airGroundY + groundBaseOffset + heightAboveGround;
            transform.position = position;
        }

        /// <summary>땅에선 몸을 에이전트 자리에 맞춘다. nextPosition은 이미 NavMesh 높이 + 기준 높이(baseOffset)다.</summary>
        private void SyncBodyToAgent()
        {
            transform.position = agent.nextPosition;
        }

        /// <summary>
        /// 착지: 발밑에서 가장 가까운 NavMesh 자리로 에이전트를 옮기고 몸을 맞춘다.
        /// 장애물 바로 옆(NavMesh가 벽에서 0.3m 깎여 있는 곳)에 내리면 그만큼 살짝 밀려난다.
        /// </summary>
        private void LandOnNavMesh()
        {
            Vector3 feet = transform.position;
            feet.y = airGroundY;

            if (NavMesh.SamplePosition(feet, out NavMeshHit hit, LandingSampleRadius, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }

            heightAboveGround = 0f;
            verticalVelocity = 0f;
            isGrounded = true;
            timeSinceLanded = 0f;
            SyncBodyToAgent();
        }

        /// <summary>발이 땅에서 height만큼 떠 있을 때 몸(캡슐)이 장애물과 겹치는지. 몬스터는 보지 않는다 (위에 얹히지 않게).</summary>
        private bool IsBodyBlockedAt(float height)
        {
            if (airObstacleMask.value == 0) { return false; }

            GetAirCapsule(transform.position, height, out Vector3 bottom, out Vector3 top);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, agent.radius - AirSkin, airOverlaps, airObstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // 지형은 땅 높이(TrackTerrainBelow)로 따로 다룬다. 여기서 막으면 비탈에 걸려 공중에 선다.
                if (!(airOverlaps[i] is TerrainCollider)) { return true; }
            }

            return false;
        }

        /// <summary>공중 몸 캡슐의 아래·위 구 중심. 발바닥은 AirSkin만큼 띄워 땅에 걸리지 않게 한다. 키는 에이전트 높이(2m).</summary>
        private void GetAirCapsule(Vector3 position, float height, out Vector3 bottom, out Vector3 top)
        {
            float radius = agent.radius;
            float feetY = airGroundY + height;
            bottom = new Vector3(position.x, feetY + radius + AirSkin, position.z);
            top = new Vector3(position.x, feetY + Mathf.Max(agent.height - radius, radius + AirSkin), position.z);
        }

        /// <summary>입력 방향으로 가속해서 이동한다. 벽에 막히면 실제로 움직인 만큼만 속도로 남긴다.</summary>
        private void ApplyMovement(Vector2 input, bool isWalking, float deltaTime)
        {
            if (deltaTime <= 0f || !agent.isOnNavMesh) { return; }

            // 걷다가 Shift를 떼면 가속도로, 달리다 누르면 감속도로 속도가 바뀐다 (StepVelocity).
            // 공중에선 마찰이 없고 입력으로 살짝만 꺾는다 (StepAirVelocity).
            float topSpeed = isWalking ? WalkSpeed : MoveSpeed;
            Vector3 desiredVelocity = ToWorldDirection(input) * topSpeed;
            velocity = isGrounded
                ? StepVelocity(velocity, desiredVelocity, deltaTime)
                : StepAirVelocity(velocity, desiredVelocity, deltaTime);

            Vector3 before = transform.position;
            if (isGrounded)
            {
                agent.Move(ResolveBodyCollisions(velocity * deltaTime));
                SyncBodyToAgent();
            }
            else
            {
                transform.position += ResolveAirCollisions(velocity * deltaTime);
            }

            // 벽에 대고 밀고 있으면 실제 이동은 벽을 따라 미끄러진 성분뿐이다.
            // 그걸 속도로 삼아야 키를 뗀 뒤 벽 쪽으로 '저장된' 속도가 남지 않는다.
            Vector3 actual = transform.position - before;
            actual.y = 0f;
            velocity = actual / deltaTime;
        }

        /// <summary>
        /// 속도를 한 프레임만큼 목표 속도에 가깝게 바꾼다. 가속과 감속을 나눠서 다룬다.
        /// 입력 방향과 어긋난 성분(옆·뒤로 남은 관성)은 감속도로 빨리 죽이고,
        /// 입력 방향 성분만 가속도로 올린다. 그래서 좌↔우로 꺾을 때 미끄러지는 시간이 짧다.
        /// </summary>
        private Vector3 StepVelocity(Vector3 current, Vector3 desired, float deltaTime)
        {
            float brake = Deceleration * deltaTime;

            float targetSpeed = desired.magnitude;
            if (targetSpeed < Mathf.Epsilon)
            {
                return Vector3.MoveTowards(current, Vector3.zero, brake);
            }

            Vector3 direction = desired / targetSpeed;
            float along = Vector3.Dot(current, direction);
            Vector3 sideways = current - direction * along;

            sideways = Vector3.MoveTowards(sideways, Vector3.zero, brake);

            if (along < 0f)
            {
                // 반대로 가던 중이면 먼저 감속도로 멈춘다. 이번 프레임에 남은 몫은 쓰지 않는다 (한 프레임 차이라 체감 없음).
                along = Mathf.Min(0f, along + brake);
            }
            else
            {
                // 패드 스틱을 덜 밀어 목표가 지금보다 느려진 경우도 감속으로 본다.
                float rate = along > targetSpeed ? Deceleration : Acceleration;
                along = Mathf.MoveTowards(along, targetSpeed, rate * deltaTime);
            }

            return direction * along + sideways;
        }

        /// <summary>
        /// 공중에서 속도를 한 프레임만큼 바꾼다. 마찰(감속)이 없어 키를 떼도 뛴 순간의 속도가 그대로 이어지고,
        /// 반대 키를 눌러도 공중에선 바로 서지 못한다 (카운터 스트레이핑은 땅에서만).
        /// 입력 방향 성분만 AirAcceleration으로 올려 궤적을 살짝 꺾을 수 있다. 다만 속력은
        /// '뛸 때 속력'과 '지금 최고 속도' 중 큰 값을 넘지 않는다 → 공중에서 좌우로 흔들어 빨라질 수 없다.
        /// </summary>
        private Vector3 StepAirVelocity(Vector3 current, Vector3 desired, float deltaTime)
        {
            float targetSpeed = desired.magnitude;
            if (targetSpeed < Mathf.Epsilon) { return current; }

            Vector3 direction = desired / targetSpeed;
            float along = Vector3.Dot(current, direction);
            if (along >= targetSpeed) { return current; }

            Vector3 next = current + direction * Mathf.Min(targetSpeed - along, AirAcceleration * deltaTime);
            return Vector3.ClampMagnitude(next, Mathf.Max(targetSpeed, current.magnitude));
        }

        /// <summary>
        /// agent.Move는 다른 에이전트를 피하지 않아서 그대로 두면 몬스터를 통과한다.
        /// 몸 크기만큼 구체를 쏴서 막히면 그 앞에서 멈추고, 남은 이동은 부딪힌 면을 따라 미끄러지게 한다.
        /// </summary>
        private Vector3 ResolveBodyCollisions(Vector3 displacement)
        {
            float distance = displacement.magnitude;
            if (distance < Mathf.Epsilon || bodyBlockMask.value == 0) { return displacement; }

            Vector3 direction = displacement / distance;
            Vector3 origin = transform.position;
            float radius = agent.radius;

            if (!Physics.SphereCast(origin, radius, direction, out RaycastHit hit,
                    distance + CollisionSkin, bodyBlockMask, QueryTriggerInteraction.Ignore))
            {
                return displacement;
            }

            Vector3 moved = direction * Mathf.Max(0f, hit.distance - CollisionSkin);

            Vector3 normal = hit.normal;
            normal.y = 0f;
            if (normal.sqrMagnitude < Mathf.Epsilon) { return moved; }
            normal.Normalize();

            Vector3 slide = Vector3.ProjectOnPlane(displacement - moved, normal);
            float slideDistance = slide.magnitude;

            // 미끄러지는 쪽에 또 다른 몸이 있으면 거기서도 멈춘다 (몬스터 사이에 끼인 경우).
            if (slideDistance > Mathf.Epsilon
                && Physics.SphereCast(origin + moved, radius, slide / slideDistance, out _,
                    slideDistance + CollisionSkin, bodyBlockMask, QueryTriggerInteraction.Ignore))
            {
                return moved;
            }

            return moved + slide;
        }

        /// <summary>
        /// 공중 수평 이동: NavMesh 대신 지금 높이의 몸 캡슐로 장애물(airObstacleMask)과 몬스터(bodyBlockMask)를 검사한다.
        /// 막히면 그 앞에서 멈추고 남은 이동은 부딪힌 면을 따라 미끄러진다. 발이 통나무보다 높으면 캡슐이 위로 지나가 넘어간다.
        /// 몬스터는 키(1.83m)보다 높이 못 뛰니 늘 막힌다. 착지할 NavMesh가 AirOffMeshTolerance 안에 없는 쪽(맵 밖)으로는 가지 않는다.
        /// </summary>
        private Vector3 ResolveAirCollisions(Vector3 displacement)
        {
            displacement.y = 0f;
            float distance = displacement.magnitude;
            if (distance < Mathf.Epsilon) { return Vector3.zero; }

            int mask = airObstacleMask.value | bodyBlockMask.value;
            Vector3 direction = displacement / distance;
            float radius = agent.radius;
            GetAirCapsule(transform.position, heightAboveGround, out Vector3 bottom, out Vector3 top);

            Vector3 moved = displacement;
            if (mask != 0 && CastAirBody(bottom, top, direction, distance + AirSkin, mask, out RaycastHit hit))
            {
                moved = direction * Mathf.Max(0f, hit.distance - AirSkin);

                Vector3 normal = hit.normal;
                normal.y = 0f;
                if (normal.sqrMagnitude > Mathf.Epsilon)
                {
                    Vector3 slide = Vector3.ProjectOnPlane(displacement - moved, normal.normalized);
                    float slideDistance = slide.magnitude;
                    if (slideDistance > Mathf.Epsilon
                        && !CastAirBody(bottom + moved, top + moved, slide / slideDistance, slideDistance + AirSkin, mask, out _))
                    {
                        moved += slide;
                    }
                }
            }

            Vector3 landing = transform.position + moved;
            landing.y = airGroundY;
            if (!NavMesh.SamplePosition(landing, out _, AirOffMeshTolerance, NavMesh.AllAreas)) { return Vector3.zero; }

            return moved;
        }

        /// <summary>
        /// 공중 몸 캡슐을 밀어 가장 먼저 닿는 것을 찾는다. 걸어 올라갈 수 있는 비탈은 지나친다
        /// (땅 높이가 따로 따라가므로, 막으면 오르막으로 뛸 때 제자리에 선다). 절벽처럼 가파른 지형은 벽으로 본다.
        /// </summary>
        private bool CastAirBody(Vector3 bottom, Vector3 top, Vector3 direction, float distance, int mask, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            int count = Physics.CapsuleCastNonAlloc(bottom, top, agent.radius, direction, airHits, distance, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = airHits[i];

                // 거리 0 = 이미 겹쳐 있는 것. 막으면 공중에 갇히므로 무시한다.
                if (hit.distance <= 0f || (found && hit.distance >= nearest.distance)) { continue; }
                if (hit.collider is TerrainCollider && hit.normal.y >= WalkableSlopeNormalY) { continue; }

                nearest = hit;
                found = true;
            }

            return found;
        }

        /// <summary>WASD 입력을 몸 기준 월드 방향으로 바꾼다. W는 몸의 정면이다.</summary>
        private Vector3 ToWorldDirection(Vector2 input)
        {
            if (input.sqrMagnitude < Mathf.Epsilon) { return Vector3.zero; }

            // 카메라는 LateUpdate에서 몸을 따라오므로 이번 프레임의 회전은 몸에 먼저 반영돼 있다.
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        /// <summary>마우스 좌우 이동량만큼 몸을 돌리고, 위아래 이동량만큼 고개를 든다 (몸은 기울이지 않는다).</summary>
        private void TurnWithMouse(Vector2 lookDelta)
        {
            float sensitivity = LookSensitivity * GameSettings.Sensitivity * lookSensitivityMultiplier;
            float yaw = lookDelta.x * sensitivity;
            if (Mathf.Abs(yaw) > Mathf.Epsilon) { transform.Rotate(0f, yaw, 0f, Space.World); }

            lookPitch = Mathf.Clamp(lookPitch + lookDelta.y * sensitivity, -MaxLookPitch, MaxLookPitch);
        }

        /// <summary>
        /// 들고 있는 총에 맞춰 이동 속도 배율을 바꾼다 (PlayerGunner가 부름). 지금 속도는 그대로 두고 최고 속도만 바뀐다
        /// → 더 느린 총으로 바꾸면 감속도로 새 최고 속도까지 자연스럽게 줄어든다.
        /// </summary>
        /// <summary>마우스 감도 배율 (1 = 평소). 저격총 조준 중엔 화면이 확대되는 만큼 낮춘다 (PlayerGunner가 넣음).</summary>
        public void SetLookSensitivityMultiplier(float multiplier)
        {
            lookSensitivityMultiplier = Mathf.Clamp(multiplier, 0.05f, 1f);
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Max(0.01f, multiplier);

            // 몬스터 쪽 회피 계산이 플레이어의 실제 최고 속도를 보도록 맞춘다.
            if (agent != null) { agent.speed = MoveSpeed; }
        }

        /// <summary>
        /// 반동이 시선에 실리는 부드러움(초)을 바꾼다. PlayerGunner가 총을 들 때 넣는다.
        /// 이동 속도 배율처럼, 시선 코드는 총을 모르고 이 숫자만 안다.
        /// </summary>
        public void SetRecoilSmoothTime(float seconds)
        {
            recoilSmoothTime = Mathf.Max(0f, seconds);
        }

        /// <summary>총 반동만큼 시선을 민다. PlayerGunner가 쏠 때마다 부른다. 화면은 몇 프레임에 걸쳐 따라 올라간다.</summary>
        public void AddRecoil(Vector2 kick)
        {
            recoilTarget += kick;
        }

        /// <summary>쌓인 반동을 이만큼(도) 원래 시선 쪽으로 되돌린다. 방향은 유지하고 크기만 줄인다.</summary>
        public void RecoverRecoil(float degrees)
        {
            recoilTarget = Vector2.MoveTowards(recoilTarget, Vector2.zero, degrees);
        }

        /// <summary>
        /// 실제 시선의 반동이 목표를 따라간다. 임계 감쇠 스프링(SmoothDamp)이라 넘치지 않고,
        /// 연사 중엔 속도가 이어져 계단처럼 끊기지 않고 쭉 올라간다.
        /// </summary>
        private void TickRecoil(float deltaTime)
        {
            if (recoilSmoothTime <= 0f)
            {
                recoilOffset = recoilTarget;
                recoilVelocity = Vector2.zero;
                return;
            }

            recoilOffset = Vector2.SmoothDamp(recoilOffset, recoilTarget, ref recoilVelocity, recoilSmoothTime, Mathf.Infinity, deltaTime);
        }

        /// <summary>
        /// Health가 사망을 알리면 이동을 멈춘다.
        /// Health는 HP만 보관하고, 죽었을 때 무엇을 할지는 이렇게 구독자가 결정한다.
        /// </summary>
        private void HandleDied()
        {
            velocity = Vector3.zero;

            // 공중에서 죽으면 그 자리 땅으로 내려놓는다 (이동 코드가 꺼지면 높이가 더 바뀌지 않으므로).
            if (!isGrounded) { LandOnNavMesh(); }

            // 더 이상 이동·시선 입력을 받지 않는다.
            enabled = false;

            Debug.Log($"[{nameof(PlayerMover)}] 플레이어 사망 — 이동을 정지합니다.", this);
        }

        /// <summary>ScriptableObject의 튜닝값을 NavMeshAgent와 Health에 반영한다.</summary>
        private void ApplyStats()
        {
            if (stats == null)
            {
                Debug.LogWarning($"[{nameof(PlayerMover)}] {name}: PlayerStats가 없어 NavMeshAgent 기본값으로 움직입니다.", this);
                return;
            }

            // 직접 이동에서도 에이전트 값을 맞춰두면 몬스터 쪽 회피 계산이 플레이어 크기·속도를 제대로 본다.
            agent.speed = MoveSpeed;
            agent.angularSpeed = stats.AngularSpeed;
            agent.acceleration = stats.Acceleration;

            health.Initialize(stats.MaxHealth);
        }
    }
}
