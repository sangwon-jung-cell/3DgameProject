using Allike.Core;
using UnityEngine;

namespace Allike.Economy
{
    /// <summary>
    /// 동전 규칙과 연출 튜닝값. 몇 개 떨어지는지(막타 부위), 어디로 튀는지, 얼마나 가까이 가면 빨려 오는지.
    /// </summary>
    [CreateAssetMenu(fileName = "CoinSettings", menuName = "Allike/Economy/Coin Settings")]
    public class CoinSettings : ScriptableObject
    {
        [Header("드롭")]
        [Tooltip("바닥에 떨어질 동전 프리팹")]
        [SerializeField] private Coin coinPrefab;

        [Tooltip("머리로 처치했을 때 떨어지는 동전 수")]
        [Min(0)]
        [SerializeField] private int headKillCoins = 2;

        [Tooltip("몸통·다리·근접·지뢰로 처치했을 때 떨어지는 동전 수")]
        [Min(0)]
        [SerializeField] private int otherKillCoins = 1;

        [Tooltip("동전 1개의 값 (지갑에 더해지는 수). 상점 가격은 이 값 기준")]
        [Min(1)]
        [SerializeField] private int valuePerCoin = 1;

        [Tooltip("죽은 자리에서 동전이 흩어지는 반지름 (m)")]
        [Min(0f)]
        [SerializeField] private float scatterRadius = 0.7f;

        [Tooltip("동전이 튀어나오는 높이 (몸 기준점에서 m). 몸 기준점은 바닥 +1m")]
        [SerializeField] private float popStartHeight = 0.2f;

        [Tooltip("튀어나와 바닥에 닿기까지 (초)")]
        [Min(0.01f)]
        [SerializeField] private float popDuration = 0.45f;

        [Tooltip("튀어나올 때 포물선 꼭대기 높이 (m)")]
        [Min(0f)]
        [SerializeField] private float popArcHeight = 0.6f;

        [Header("바닥에 놓인 동안")]
        [Tooltip("바닥에서 동전 중심까지 (m)")]
        [Min(0f)]
        [SerializeField] private float restHeight = 0.25f;

        [Tooltip("도는 속도 (도/초)")]
        [SerializeField] private float spinSpeed = 180f;

        [Tooltip("위아래로 떠오르는 폭 (m)")]
        [Min(0f)]
        [SerializeField] private float bobAmplitude = 0.05f;

        [Tooltip("위아래로 떠오르는 빠르기 (회/초)")]
        [Min(0f)]
        [SerializeField] private float bobFrequency = 1.2f;

        [Header("빨려 들어오기")]
        [Tooltip("플레이어가 이 거리(m) 안에 오면 빨려 오기 시작한다")]
        [Min(0f)]
        [SerializeField] private float attractRadius = 3f;

        [Tooltip("빨려 오기 시작할 때 속도 (m/s)")]
        [Min(0f)]
        [SerializeField] private float attractStartSpeed = 4f;

        [Tooltip("빨려 오는 가속도 (m/s²). 달리는 플레이어(6.75m/s)도 따라잡게 한다")]
        [Min(0f)]
        [SerializeField] private float attractAcceleration = 30f;

        [Tooltip("빨려 오는 최고 속도 (m/s)")]
        [Min(0.1f)]
        [SerializeField] private float attractMaxSpeed = 25f;

        [Tooltip("스테이지를 깼을 때 남은 동전이 날아오는 가속도 (m/s²). 다음 스테이지로 넘어가기 전에 닿도록 빠르게")]
        [Min(0f)]
        [SerializeField] private float vacuumAcceleration = 80f;

        [Tooltip("플레이어 몸 기준점에서 동전이 날아갈 목표 높이 (m). 가슴쯤")]
        [SerializeField] private float collectTargetHeight = 0.2f;

        [Tooltip("목표에 이 거리(m)까지 오면 주운 것으로 친다")]
        [Min(0.01f)]
        [SerializeField] private float collectDistance = 0.35f;

        public Coin CoinPrefab => coinPrefab;
        public int ValuePerCoin => valuePerCoin;
        public float ScatterRadius => scatterRadius;
        public float PopStartHeight => popStartHeight;
        public float PopDuration => popDuration;
        public float PopArcHeight => popArcHeight;
        public float RestHeight => restHeight;
        public float SpinSpeed => spinSpeed;
        public float BobAmplitude => bobAmplitude;
        public float BobFrequency => bobFrequency;
        public float AttractRadius => attractRadius;
        public float AttractStartSpeed => attractStartSpeed;
        public float AttractAcceleration => attractAcceleration;
        public float AttractMaxSpeed => attractMaxSpeed;
        public float VacuumAcceleration => vacuumAcceleration;
        public float CollectTargetHeight => collectTargetHeight;
        public float CollectDistance => collectDistance;

        /// <summary>막타로 떨어질 동전 수. 근접·폭발은 부위와 상관없이 '그 외'다.</summary>
        public int GetCoinCount(DamageInfo killingBlow)
        {
            if (killingBlow.Kind == DamageKind.Gun && killingBlow.Part == BodyPart.Head) { return headKillCoins; }
            return otherKillCoins;
        }
    }
}
