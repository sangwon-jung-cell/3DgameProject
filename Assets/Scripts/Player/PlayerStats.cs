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
        [Tooltip("초당 이동 속도 (m/s)")]
        [Min(0.1f)]
        [SerializeField] private float moveSpeed = 6f;

        [Tooltip("초당 회전 속도 (도). 디아블로 느낌을 내려면 크게 둔다.")]
        [Min(0f)]
        [SerializeField] private float angularSpeed = 1080f;

        [Tooltip("가속도 (m/s^2). 클수록 즉각적으로 출발/정지한다.")]
        [Min(0.1f)]
        [SerializeField] private float acceleration = 40f;

        [Tooltip("목적지에 이 거리 안으로 들어오면 멈춘다 (m)")]
        [Min(0f)]
        [SerializeField] private float stoppingDistance = 0.1f;

        [Header("1인칭 시험판")]
        [Tooltip("1인칭에서 마우스를 1픽셀 움직일 때 몸이 도는 각도 (도)")]
        [Min(0.001f)]
        [SerializeField] private float firstPersonLookSensitivity = 0.12f;

        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float AngularSpeed => angularSpeed;
        public float Acceleration => acceleration;
        public float StoppingDistance => stoppingDistance;
        public float FirstPersonLookSensitivity => firstPersonLookSensitivity;
    }
}
