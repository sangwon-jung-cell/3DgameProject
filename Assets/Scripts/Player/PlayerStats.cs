using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 플레이어의 튜닝값 정의. 인스턴스 상태(현재 HP 등)는 들어가지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerStats", menuName = "Allike/Player Stats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("체력")]
        [Tooltip("최대 HP. Health 컴포넌트에 주입된다.")]
        [Min(1f)]
        [SerializeField] private float maxHealth = 100f;

        [Header("이동")]
        [Tooltip("달리기(기본 이동) 속도 (m/s). 탄 퍼짐의 '속도 비율'은 이 값 기준이다. 발로란트 근사치 6.75")]
        [Min(0.1f)]
        [SerializeField] private float moveSpeed = 6.75f;

        [Tooltip("걷기(Shift를 누르는 동안) 속도 (m/s). 발로란트 근사치 = 달리기의 약 61%. GunData의 걷기 구간 비율보다 낮아야 걷기 퍼짐이 적용된다")]
        [Min(0.1f)]
        [SerializeField] private float walkSpeed = 4.1f;

        [Tooltip("초당 회전 속도 (도). 디아블로 느낌을 내려면 크게 둔다.")]
        [Min(0f)]
        [SerializeField] private float angularSpeed = 1080f;

        [Tooltip("가속도 (m/s^2). 입력 방향으로 속도를 올릴 때 쓴다. 67.5면 0 → 달리기 속도까지 0.1초 (발로란트 수치가 공개돼 있지 않아 빠릿한 쪽으로 정함)")]
        [Min(0.1f)]
        [SerializeField] private float acceleration = 67.5f;

        [Tooltip("감속도 (m/s^2). 키를 떼거나 반대·옆으로 꺾을 때 기존 속도를 죽이는 데 쓴다. 42면 달리다 완전히 서기까지 0.16초 (발로란트 측정값)")]
        [Min(0.1f)]
        [SerializeField] private float deceleration = 42f;

        [Tooltip("목적지에 이 거리 안으로 들어오면 멈춘다 (m)")]
        [Min(0f)]
        [SerializeField] private float stoppingDistance = 0.1f;

        [Header("점프 (발로란트 근사)")]
        [Tooltip("점프 최고 높이 (m, 발바닥 기준). 발로란트 리플레이 측정값: 수직 이동 115 (언리얼 단위 = cm로 봄)")]
        [Min(0.01f)]
        [SerializeField] private float jumpHeight = 1.15f;

        [Tooltip("평평한 땅에서 뛰어 다시 닿기까지 체공 시간 (초). 발로란트 리플레이 측정값 약 0.672초. 높이와 이 값으로 중력과 뛰는 속도를 정한다")]
        [Min(0.05f)]
        [SerializeField] private float jumpAirTime = 0.672f;

        [Tooltip("공중에서 입력 방향으로 속도를 바꾸는 가속도 (m/s^2). 공중엔 감속(마찰)이 없어 뛴 순간의 속도가 그대로 이어지고, 이 값으로만 살짝 꺾는다. 달리기 속도 이상으로는 빨라지지 않는다. 발로란트 수치는 공개되지 않아 근사")]
        [Min(0f)]
        [SerializeField] private float airAcceleration = 5f;

        [Header("1인칭 시험판")]
        [Tooltip("1인칭에서 마우스를 1픽셀 움직일 때 몸이 도는 각도 (도)")]
        [Min(0.001f)]
        [SerializeField] private float firstPersonLookSensitivity = 0.12f;

        [Tooltip("1인칭 눈 높이: 몸 기준점(캡슐 중심)에서 위로 몇 m인지. 카메라와 사격 시작점이 둘 다 여기다")]
        [SerializeField] private float firstPersonEyeHeight = 0.6f;

        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float WalkSpeed => walkSpeed;
        public float AngularSpeed => angularSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float StoppingDistance => stoppingDistance;
        public float JumpHeight => jumpHeight;
        public float JumpAirTime => jumpAirTime;
        public float AirAcceleration => airAcceleration;

        /// <summary>점프에 쓰는 중력 (m/s^2, 양수). 높이 h와 체공 t에서 g = 8h / t². 1.15m · 0.672초면 약 20.4 (지구의 약 2배)</summary>
        public float JumpGravity => 8f * jumpHeight / (jumpAirTime * jumpAirTime);

        /// <summary>뛰는 순간의 위쪽 속도 (m/s). v = 4h / t. 1.15m · 0.672초면 약 6.85</summary>
        public float JumpVelocity => 4f * jumpHeight / jumpAirTime;

        public float FirstPersonLookSensitivity => firstPersonLookSensitivity;
        public float FirstPersonEyeHeight => firstPersonEyeHeight;
    }
}
