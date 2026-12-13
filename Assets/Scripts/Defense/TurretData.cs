using Allike.Combat;
using UnityEngine;

namespace Allike.Defense
{
    /// <summary>
    /// 자동 기관총 포탑의 튜닝값. 가까운 좀비를 찾아 돌아서 쏜다. 탄은 무한이다.
    /// 데미지·연사 간격·명중 레이어·총소리는 총 정의(GunData, Gun_Turret)를 그대로 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "TurretData", menuName = "Allike/Defense/Turret Data")]
    public class TurretData : ScriptableObject
    {
        [Header("설치")]
        [Tooltip("한 번에 들고 다닐 수 있는 포탑 수 (상점에서 이보다 많이 못 삼)")]
        [Min(1)]
        [SerializeField] private int maxCarried = 2;

        [Tooltip("숲에 동시에 놓여 있을 수 있는 포탑 수")]
        [Min(1)]
        [SerializeField] private int maxActive = 4;

        [Tooltip("다른 포탑과 이보다 가까이는 못 놓는다 (m)")]
        [Min(0f)]
        [SerializeField] private float minSpacing = 1.5f;

        [Header("사격")]
        [Tooltip("쏘는 총. 데미지·연사 간격·명중 레이어·퍼짐(정지 퍼짐)·총소리를 여기서 읽는다")]
        [SerializeField] private GunData gun;

        [Tooltip("이 거리(m) 안의 좀비만 노린다")]
        [Min(1f)]
        [SerializeField] private float range = 24f;

        [Tooltip("과녁을 다시 고르는 간격 (초)")]
        [Min(0.05f)]
        [SerializeField] private float retargetInterval = 0.25f;

        [Tooltip("좌우로 도는 빠르기 (도/초)")]
        [Min(1f)]
        [SerializeField] private float turnSpeed = 300f;

        [Tooltip("과녁과 이 각도(도) 안으로 돌았으면 쏜다")]
        [Range(0f, 45f)]
        [SerializeField] private float fireAngle = 6f;

        [Tooltip("좀비 기준점(몸 가운데, 바닥 +1m)에서 이만큼(m) 위를 겨눈다. 0.2면 몸통 가운데")]
        [SerializeField] private float aimHeightOffset = 0.2f;

        [Tooltip("좀비를 찾는 레이어 (Enemy)")]
        [SerializeField] private LayerMask targetMask;

        [Tooltip("시선을 막는 레이어 (Default = 벽·나무·바위). 막히면 그 좀비는 노리지 않는다")]
        [SerializeField] private LayerMask sightBlockMask;

        public int MaxCarried => maxCarried;
        public int MaxActive => maxActive;
        public float MinSpacing => minSpacing;
        public GunData Gun => gun;
        public float Range => range;
        public float RetargetInterval => retargetInterval;
        public float TurnSpeed => turnSpeed;
        public float FireAngle => fireAngle;
        public float AimHeightOffset => aimHeightOffset;
        public LayerMask TargetMask => targetMask;
        public LayerMask SightBlockMask => sightBlockMask;
    }
}
