using Allike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Economy
{
    /// <summary>
    /// 이 몸이 죽으면 막타 부위(Health.LastHit)에 따라 동전을 떨어뜨린다. 개수는 CoinSettings(머리 / 그 외) × rewardMultiplier(좀비 종류별).
    /// 동전은 죽은 자리 둘레의 NavMesh 위로 흩어진다 → 벽 속이나 갈 수 없는 곳에 떨어지지 않는다.
    /// Health.OnDied를 OnEnable에서 구독하므로, 적을 만든 직후에 구독하는 WaveDirector보다 먼저 불린다
    /// → 마지막 적의 동전도 웨이브 클리어 때 거둘 목록에 들어 있다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public class CoinDropper : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        /// <summary>흩어질 곳에서 이 거리(m) 안의 NavMesh를 찾는다.</summary>
        private const float NavMeshSearchDistance = 2f;

        [SerializeField] private CoinSettings settings;

        [Tooltip("막타 부위로 정한 동전 수에 곱하는 배수. 잡기 힘든 좀비(덩치)일수록 크게")]
        [Min(1)]
        [SerializeField] private int rewardMultiplier = 1;

        private Health health;
        private float bodyHeightAboveFloor;

        private void Awake()
        {
            health = GetComponent<Health>();

            // 몸 기준점은 바닥보다 NavMeshAgent.baseOffset(1m)만큼 위에 있다. NavMesh를 못 찾을 때 바닥 높이를 짐작하는 데 쓴다.
            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            bodyHeightAboveFloor = agent != null ? agent.baseOffset : 0f;

            if (settings == null || settings.CoinPrefab == null)
            {
                Debug.LogWarning($"[{nameof(CoinDropper)}] {name}: CoinSettings나 동전 프리팹이 없어 동전을 떨어뜨리지 않습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            health.OnDied -= HandleDied;
        }

        private void HandleDied()
        {
            int count = settings.GetCoinCount(health.LastHit) * rewardMultiplier;
            if (count <= 0) { return; }

            GameObject playerObject = GameObject.FindGameObjectWithTag(PlayerTag);
            Transform player = playerObject != null ? playerObject.transform : null;

            Vector3 origin = transform.position;
            Vector3 popStart = origin + Vector3.up * settings.PopStartHeight;

            // 여러 개면 고르게 다른 방향으로 흩는다 (같은 자리에 겹치지 않게).
            float baseAngle = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + 360f * i / count + Random.Range(-25f, 25f);
                float distance = settings.ScatterRadius * Random.Range(0.6f, 1f);
                Vector3 scatter = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;

                Coin coin = Instantiate(settings.CoinPrefab, popStart, Quaternion.identity);
                coin.Launch(settings, player, popStart, FindRestPoint(origin + scatter));
            }
        }

        /// <summary>흩어질 곳 가까운 NavMesh 위 지점 + 떠 있는 높이. NavMesh가 없으면 몸 아래 바닥으로 짐작한다.</summary>
        private Vector3 FindRestPoint(Vector3 point)
        {
            Vector3 floorGuess = point + Vector3.down * bodyHeightAboveFloor;

            if (NavMesh.SamplePosition(floorGuess, out NavMeshHit hit, NavMeshSearchDistance, NavMesh.AllAreas))
            {
                return hit.position + Vector3.up * settings.RestHeight;
            }

            return floorGuess + Vector3.up * settings.RestHeight;
        }
    }
}
