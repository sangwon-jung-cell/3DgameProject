using System;
using System.Collections.Generic;
using Allike.Core;
using Allike.Enemy;
using Allike.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Stage
{
    /// <summary>
    /// 산속 탈출 한 판의 진행을 맡는다. 산 씬에 하나 둔다 (씬을 넘어 살아남는 싱글톤이 아니다).
    /// - 시작하면 길 여기저기에 좀비를 놓는다 (판마다 자리가 다르다). 좀비는 돌아다니다 플레이어를 보거나 맞으면 쫓아온다
    /// - 플레이어가 탈출 지점(TrailMap.Exit)에 닿으면 탈출 성공, 죽으면 실패. 그 뒤는 결과 화면(ResultMenu)이 맡는다
    /// 규칙 숫자는 EscapeSettings, 자리는 TrailMap과 SpotPicker가 정한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class EscapeDirector : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const string ZombieContainerName = "Zombies";
        private const float NormalTimeScale = 1f;

        /// <summary>좀비 자리를 NavMesh 위로 옮길 때 허용하는 거리 (m).</summary>
        private const float SpotSampleRadius = 3f;

        [SerializeField] private EscapeSettings settings;

        private TrailMap map;
        private Health playerHealth;
        private PlayerInputReader playerInput;
        private Transform zombieContainer;

        public enum Phase
        {
            /// <summary>길을 찾는 중.</summary>
            Playing,
            /// <summary>탈출했다.</summary>
            Escaped,
            /// <summary>죽었다.</summary>
            Dead,
        }

        public Phase CurrentPhase { get; private set; } = Phase.Playing;

        /// <summary>판을 시작하고 지난 시간 (초). 끝나면 멈춘다.</summary>
        public float ElapsedTime { get; private set; }

        /// <summary>이번 판에 잡은 좀비 수.</summary>
        public int TotalKills { get; private set; }

        /// <summary>탈출 지점까지 남은 직선 거리 (m, 수평).</summary>
        public float DistanceToExit { get; private set; }

        /// <summary>탈출 지점에 닿았다.</summary>
        public event Action OnEscaped;

        /// <summary>플레이어가 죽었다.</summary>
        public event Action OnPlayerDied;

        private void Awake()
        {
            // 이전 씬에서 시간이 멈춘 채 넘어와도 정상 속도로 흐르게 한다.
            Time.timeScale = NormalTimeScale;
        }

        /// <summary>Start에서 찾는 이유: 플레이어의 Health는 자기 Awake에서 초기화된다.</summary>
        private void Start()
        {
            map = FindAnyObjectByType<TrailMap>();
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            playerHealth = player != null ? player.GetComponent<Health>() : null;
            playerInput = player != null ? player.GetComponent<PlayerInputReader>() : null;

            if (settings == null || map == null || map.Exit == null || playerHealth == null)
            {
                Debug.LogError($"[{nameof(EscapeDirector)}] {name}: EscapeSettings·TrailMap(탈출 지점)·플레이어 중 빠진 게 있어 판을 진행할 수 없습니다.", this);
                enabled = false;
                return;
            }

            playerHealth.OnDied += HandlePlayerDied;
            PlaceZombies();
        }

        private void OnDestroy()
        {
            if (playerHealth != null) { playerHealth.OnDied -= HandlePlayerDied; }
        }

        private void Update()
        {
            if (CurrentPhase != Phase.Playing) { return; }

            ElapsedTime += Time.deltaTime;

            Vector3 toExit = map.Exit.position - playerHealth.transform.position;
            toExit.y = 0f;
            DistanceToExit = toExit.magnitude;
            if (DistanceToExit <= settings.ExitRadius) { HandleEscaped(); }
        }

        private void PlaceZombies()
        {
            zombieContainer = new GameObject(ZombieContainerName).transform;

            // 좀비가 모이는 곳(옛길·볼거리)과 길에 따로 놓는다 → 들르면 위험하지만 얻는 것도 많다.
            int number = 0;
            int placed = PlaceGroup(settings.DenZombies, map.DenSpots, settings.DenSpacing, ref number);
            placed += PlaceGroup(settings.Zombies, map.ZombieSpots, settings.ZombieSpacing, ref number);
            Debug.Log($"[{nameof(EscapeDirector)}] 좀비 {placed} / {number}마리 배치", this);
        }

        private int PlaceGroup(IReadOnlyList<ZombieGroup> groups, IReadOnlyList<Vector3> candidates, float spacing, ref int number)
        {
            var queue = new List<EnemyBrain>();
            foreach (ZombieGroup group in groups)
            {
                for (int i = 0; i < group.count && group.prefab != null; i++) { queue.Add(group.prefab); }
            }

            // 자리가 모자라면 목록 앞쪽만 놓이므로 종류를 섞어 둔다.
            for (int i = queue.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (queue[i], queue[j]) = (queue[j], queue[i]);
            }

            List<Vector3> spots = SpotPicker.Pick(candidates, queue.Count, playerHealth.transform.position, settings.SafeStartRadius, spacing);
            int placed = 0;
            for (int i = 0; i < queue.Count; i++)
            {
                number++;
                if (i < spots.Count && TryPlaceZombie(queue[i], spots[i], number)) { placed++; }
            }

            return placed;
        }

        private bool TryPlaceZombie(EnemyBrain prefab, Vector3 spot, int number)
        {
            if (!NavMesh.SamplePosition(spot, out NavMeshHit hit, SpotSampleRadius, NavMesh.AllAreas)) { return false; }

            Quaternion facing = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            EnemyBrain zombie = Instantiate(prefab, hit.position, facing, zombieContainer);
            zombie.name = $"{prefab.name}_{number}";

            // 프리팹 기준점 높이와 상관없이 NavMesh 위에 정확히 올린다.
            var agent = zombie.GetComponent<NavMeshAgent>();
            if (agent != null) { agent.Warp(hit.position); }

            var health = zombie.GetComponent<Health>();
            if (health != null) { health.OnDied += HandleZombieDied; }

            return true;
        }

        private void HandleZombieDied() => TotalKills++;

        private void HandleEscaped()
        {
            CurrentPhase = Phase.Escaped;

            // 탈출한 뒤에 맞아 죽지 않게 좀비를 치우고, 화면을 보는 동안 조작을 멈춘다.
            zombieContainer.gameObject.SetActive(false);
            if (playerInput != null) { playerInput.AddBlock(this); }

            Debug.Log($"[{nameof(EscapeDirector)}] 탈출 — {ElapsedTime:F0}초, {TotalKills}마리 처치", this);
            OnEscaped?.Invoke();
        }

        private void HandlePlayerDied()
        {
            if (CurrentPhase != Phase.Playing) { return; }

            CurrentPhase = Phase.Dead;
            Debug.Log($"[{nameof(EscapeDirector)}] 사망 — {ElapsedTime:F0}초, {TotalKills}마리 처치", this);
            OnPlayerDied?.Invoke();
        }
    }
}
