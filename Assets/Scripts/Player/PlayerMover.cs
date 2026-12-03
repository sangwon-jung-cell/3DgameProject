using Allike.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

namespace Allike.Player
{
    /// <summary>
    /// WASD로 직접 움직이고, 몸은 항상 마우스 커서 쪽을 바라본다 (트윈스틱 슈터 방식).
    /// [1인칭 시험판] PlayerViewMode가 1인칭이면 마우스 좌우로 몸을, 위아래로 고개(피치)를 돌리고, WASD는 몸 기준이 된다.
    /// 고개는 몸을 기울이지 않고 LookRotation으로만 알려준다. 카메라와 총이 같은 값을 읽어서 화면 중앙 = 탄 방향이 된다.
    /// 경로 찾기는 쓰지 않고 NavMeshAgent.Move로 입력만큼 밀어준다.
    /// 그래서 벽 충돌은 따로 물리 설정 없이 구워둔 NavMesh 경계가 처리한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class PlayerMover : MonoBehaviour
    {
        /// <summary>이 속도(m/s) 미만이면 멈춘 것으로 본다.</summary>
        private const float MovingSpeedThreshold = 0.05f;

        /// <summary>커서가 이 거리(m)보다 발밑에 가까우면 방향이 튀므로 회전하지 않는다.</summary>
        private const float MinFacingDistance = 0.3f;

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

        [Tooltip("비워두면 Camera.main을 사용한다. WASD 방향과 커서 위치를 이 카메라 기준으로 계산한다.")]
        [SerializeField] private Camera viewCamera;

        [Tooltip("커서가 가리키는 지점을 찾을 때 레이가 맞출 레이어. 플레이어 자신은 제외해야 한다.")]
        [FormerlySerializedAs("groundMask")]
        [SerializeField] private LayerMask aimMask = ~0;

        [Tooltip("몸으로 밀고 지나갈 수 없는 대상의 레이어 (보통 Enemy). 벽은 NavMesh가 막으므로 넣지 않는다.")]
        [SerializeField] private LayerMask bodyBlockMask;

        private NavMeshAgent agent;
        private Health health;
        private PlayerViewMode viewMode;
        private Vector3 velocity;

        /// <summary>1인칭 고개 각도 (도). +가 위. 쿼터뷰에서는 0으로 둔다.</summary>
        private float lookPitch;

        /// <summary>
        /// [1인칭] 총 반동으로 시선이 밀려난 양 (도). x = 오른쪽, y = 위.
        /// 마우스로 돌린 시선(몸 방향·lookPitch) 위에 따로 얹는다 → 쏘는 동안 마우스를 내려 잡을 수 있고,
        /// 놓으면 이것만 0으로 돌아온다 (반동을 잡느라 내린 만큼은 그대로 남는다).
        /// </summary>
        private Vector2 recoilOffset;

        private bool IsFirstPerson => viewMode != null && viewMode.IsFirstPerson;

        /// <summary>살아 있는지. 죽으면 입력을 받지 않는다.</summary>
        public bool IsAlive => health == null || health.IsAlive;

        /// <summary>실제로 움직이고 있는지. 애니메이션/연출 연결용.</summary>
        public bool IsMoving => velocity.sqrMagnitude > MovingSpeedThreshold * MovingSpeedThreshold;

        /// <summary>현재 이동 속도 (m/s, 월드 기준). 벽에 막히면 막힌 만큼 줄어든다.</summary>
        public Vector3 Velocity => velocity;

        /// <summary>현재 속도 ÷ 최고 속도 (0~1). 0이면 멈춤. 벽에 막혀 제자리걸음이면 실제 이동이 없으니 0에 가깝다.</summary>
        public float NormalizedSpeed => MoveSpeed > 0f ? Mathf.Clamp01(velocity.magnitude / MoveSpeed) : 0f;

        /// <summary>1인칭 눈 위치 (월드). 카메라가 여기 붙고 1인칭 사격도 여기서 나간다.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * EyeHeight;

        /// <summary>1인칭 시선 회전 = 몸의 좌우 방향 + 고개 위아래. 쿼터뷰에서는 고개가 0이라 몸 방향과 같다.</summary>
        public Quaternion LookRotation => Quaternion.Euler(
            -Mathf.Clamp(lookPitch + recoilOffset.y, -MaxLookPitch, MaxLookPitch),
            transform.eulerAngles.y + recoilOffset.x,
            0f);

        /// <summary>[1인칭] 지금 반동으로 밀려난 시선 (도). x = 오른쪽, y = 위.</summary>
        public Vector2 RecoilOffset => recoilOffset;

        /// <summary>1인칭 시선 방향 (3D, 정규화). 화면 중앙이 가리키는 방향이다.</summary>
        public Vector3 LookDirection => LookRotation * Vector3.forward;

        private float MoveSpeed => stats != null ? stats.MoveSpeed : agent.speed;
        private float WalkSpeed => stats != null ? stats.WalkSpeed : agent.speed;
        private float Acceleration => stats != null ? stats.Acceleration : agent.acceleration;
        private float Deceleration => stats != null ? stats.Deceleration : agent.acceleration;
        private float AngularSpeed => stats != null ? stats.AngularSpeed : agent.angularSpeed;
        private float LookSensitivity => stats != null ? stats.FirstPersonLookSensitivity : DefaultLookSensitivity;
        private float EyeHeight => stats != null ? stats.FirstPersonEyeHeight : DefaultEyeHeight;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            viewMode = GetComponent<PlayerViewMode>();

            // 몸의 방향은 이동 방향이 아니라 커서가 정한다. 에이전트가 회전을 건드리지 않게 한다.
            agent.updateRotation = false;

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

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
            // 1인칭은 회전을 먼저 해야 같은 프레임의 WASD가 새 정면 기준으로 움직인다.
            if (IsFirstPerson) { TurnWithMouse(inputReader.LookDelta); }
            else
            {
                lookPitch = 0f;
                recoilOffset = Vector2.zero;
            }

            ApplyMovement(inputReader.MoveInput, inputReader.IsWalkHeld, deltaTime);

            if (!IsFirstPerson) { FaceCursor(deltaTime); }
        }

        /// <summary>입력 방향으로 가속해서 이동한다. 벽에 막히면 실제로 움직인 만큼만 속도로 남긴다.</summary>
        private void ApplyMovement(Vector2 input, bool isWalking, float deltaTime)
        {
            if (deltaTime <= 0f || !agent.isOnNavMesh) { return; }

            // 걷다가 Shift를 떼면 가속도로, 달리다 누르면 감속도로 속도가 바뀐다 (StepVelocity).
            float topSpeed = isWalking ? WalkSpeed : MoveSpeed;
            Vector3 desiredVelocity = ToWorldDirection(input) * topSpeed;
            velocity = StepVelocity(velocity, desiredVelocity, deltaTime);

            Vector3 before = transform.position;
            agent.Move(ResolveBodyCollisions(velocity * deltaTime));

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

        /// <summary>WASD 입력을 카메라 기준 월드 방향으로 바꾼다. W는 항상 화면 위쪽이다 (1인칭이면 몸의 정면).</summary>
        private Vector3 ToWorldDirection(Vector2 input)
        {
            if (input.sqrMagnitude < Mathf.Epsilon) { return Vector3.zero; }

            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (IsFirstPerson)
            {
                // 카메라는 LateUpdate에서 몸을 따라오므로 이번 프레임의 회전은 몸에 먼저 반영돼 있다.
                forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            }
            else if (viewCamera != null)
            {
                forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(viewCamera.transform.right, Vector3.up).normalized;

                // 카메라가 바로 아래를 보면 forward가 0이 되므로 화면 위쪽(up)을 대신 쓴다.
                if (forward.sqrMagnitude < Mathf.Epsilon)
                {
                    forward = Vector3.ProjectOnPlane(viewCamera.transform.up, Vector3.up).normalized;
                }
            }

            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        /// <summary>[1인칭] 마우스 좌우 이동량만큼 몸을 돌리고, 위아래 이동량만큼 고개를 든다 (몸은 기울이지 않는다).</summary>
        private void TurnWithMouse(Vector2 lookDelta)
        {
            float yaw = lookDelta.x * LookSensitivity;
            if (Mathf.Abs(yaw) > Mathf.Epsilon) { transform.Rotate(0f, yaw, 0f, Space.World); }

            lookPitch = Mathf.Clamp(lookPitch + lookDelta.y * LookSensitivity, -MaxLookPitch, MaxLookPitch);
        }

        /// <summary>[1인칭] 총 반동만큼 시선을 민다. PlayerGunner가 쏠 때마다 부른다.</summary>
        public void AddRecoil(Vector2 kick)
        {
            if (!IsFirstPerson) { return; }

            recoilOffset += kick;
        }

        /// <summary>쌓인 반동을 이만큼(도) 원래 시선 쪽으로 되돌린다. 방향은 유지하고 크기만 줄인다.</summary>
        public void RecoverRecoil(float degrees)
        {
            recoilOffset = Vector2.MoveTowards(recoilOffset, Vector2.zero, degrees);
        }

        /// <summary>커서가 가리키는 바닥 지점을 향해 몸을 돌린다.</summary>
        private void FaceCursor(float deltaTime)
        {
            if (!PointerPicker.TryPickWorldPoint(viewCamera, inputReader.PointerPosition, aimMask, out Vector3 cursorPoint))
            {
                return;
            }

            Vector3 toCursor = cursorPoint - transform.position;
            toCursor.y = 0f;

            if (toCursor.sqrMagnitude < MinFacingDistance * MinFacingDistance) { return; }

            Quaternion target = Quaternion.LookRotation(toCursor, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, AngularSpeed * deltaTime);
        }

        /// <summary>
        /// Health가 사망을 알리면 이동을 멈춘다.
        /// Health는 HP만 보관하고, 죽었을 때 무엇을 할지는 이렇게 구독자가 결정한다.
        /// </summary>
        private void HandleDied()
        {
            velocity = Vector3.zero;

            // 더 이상 이동·조준 입력을 받지 않는다.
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
            agent.speed = stats.MoveSpeed;
            agent.angularSpeed = stats.AngularSpeed;
            agent.acceleration = stats.Acceleration;

            health.Initialize(stats.MaxHealth);
        }
    }
}
