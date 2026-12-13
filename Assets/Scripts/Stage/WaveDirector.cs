using System;
using System.Collections;
using System.Collections.Generic;
using Allike.Core;
using Allike.Economy;
using Allike.Enemy;
using Allike.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Allike.Stage
{
    /// <summary>
    /// 웨이브 생존 한 판의 진행을 맡는다. 숲 씬에 하나 둔다 (씬을 넘어 살아남는 싱글톤이 아니다).
    /// - 숲에 들어오면 준비 단계(Preparing). 플레이어가 준비(F)하면 — 여럿이면 과반수가 — 잠깐 세고 1웨이브 시작
    /// - 웨이브마다 WaveSettings의 좀비 종류별 마릿수를 섞어 맵 가장자리에서 하나씩 내보낸다 (동시에 최대 N마리)
    /// - 웨이브의 적을 다 잡으면 쉬는 시간(Break). 시간 제한이 없고, 상점(B)을 쓰다가 준비(F)하면 다음 웨이브
    /// - 탄약·HP·집은 저절로 채워지지 않는다. 상점에서 동전으로 산다
    /// - 마지막 웨이브까지 깨면 승리, 죽거나 지킬 집(DefenseBase)이 무너지면 패배. 둘 다 잠시 뒤 타이틀로
    /// 규칙 숫자는 WaveSettings, 나올 자리는 EdgeSpawnPicker가 정한다.
    /// 나중에 멀티플레이를 붙이면: 투표 인원 = 접속 인원, 죽은 사람은 관전하다 웨이브가 끝나면 부활 (사용자 결정, 아직 없음).
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveDirector : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float NormalTimeScale = 1f;
        private const string EnemyContainerName = "Enemies";

        /// <summary>혼자 하는 지금은 플레이어가 하나뿐이고 ID는 0이다.</summary>
        private const int LocalPlayerId = 0;

        /// <summary>나온 적이 처음 바라볼 방향을 정할 때, 플레이어와 이보다 가까우면 기본 방향을 쓴다 (m).</summary>
        private const float MinFacingDistance = 0.1f;

        [SerializeField] private WaveSettings settings;

        private Health playerHealth;
        private PlayerInputReader playerInput;

        /// <summary>지킬 집. 씬에 없으면 null이고 예전처럼 플레이어만 지키면 된다.</summary>
        private DefenseBase house;
        private Transform enemyContainer;

        private readonly ReadyVote vote = new ReadyVote();
        private readonly List<EnemyBrain> spawnQueue = new List<EnemyBrain>();

        /// <summary>지금 숲에 살아 있는 이번 웨이브 적 수.</summary>
        private int aliveEnemies;

        private float spawnCooldown;

        /// <summary>과반수가 준비한 뒤 웨이브 시작까지 남은 시간. 음수면 세는 중이 아니다.</summary>
        private float countdownRemaining = -1f;
        private int shownCountdown;
        private int enemySerial;

        public enum Phase
        {
            /// <summary>숲에 들어와 1웨이브 준비를 기다리는 중.</summary>
            Preparing,
            /// <summary>적이 나오고 싸우는 중.</summary>
            Fighting,
            /// <summary>웨이브를 깨고 다음 웨이브 준비를 기다리는 중 (상점 열림).</summary>
            Break,
            /// <summary>마지막 웨이브까지 깼다. 곧 타이틀로.</summary>
            Victory,
            /// <summary>플레이어가 죽거나 집이 무너졌다. 곧 타이틀로.</summary>
            Defeated,
        }

        public Phase CurrentPhase { get; private set; } = Phase.Preparing;

        /// <summary>웨이브 사이(준비·쉬는 시간)라 상점을 쓰고 준비 투표를 할 수 있는지.</summary>
        public bool IsBetweenWaves => CurrentPhase == Phase.Preparing || CurrentPhase == Phase.Break;

        /// <summary>지금(또는 쉬는 동안엔 방금 깬) 웨이브 번호. 1부터. 시작 전엔 0.</summary>
        public int CurrentWave { get; private set; }

        /// <summary>다음에 시작할 웨이브 번호.</summary>
        public int NextWave => CurrentWave + 1;

        public int TotalWaves => settings != null ? settings.WaveCount : 0;

        /// <summary>이번 웨이브에서 더 잡아야 하는 적 수 (아직 안 나온 적 + 살아 있는 적).</summary>
        public int RemainingEnemies => spawnQueue.Count + aliveEnemies;

        /// <summary>이번 판에 잡은 좀비 수 (지뢰·포탑이 잡은 것 포함).</summary>
        public int TotalKills { get; private set; }

        /// <summary>투표하는 플레이어 수. 지금은 혼자라 1.</summary>
        public int PlayerCount => 1;

        public int ReadyCount => vote.ReadyCount;
        public int RequiredReady => ReadyVote.RequiredFor(PlayerCount);
        public bool IsLocalPlayerReady => vote.IsReady(LocalPlayerId);

        /// <summary>웨이브 시작까지 남은 초 (올림). 세는 중이 아니면 0.</summary>
        public int CountdownSeconds => countdownRemaining >= 0f ? shownCountdown : 0;

        /// <summary>HUD가 다시 그려야 할 것(단계·준비 수·카운트다운·남은 적)이 바뀌었다.</summary>
        public event Action OnStatusChanged;

        /// <summary>웨이브가 시작됐다. 인자는 웨이브 번호.</summary>
        public event Action<int> OnWaveStarted;

        /// <summary>웨이브를 깼다 (마지막 웨이브는 OnVictory도 이어서 온다). 인자는 웨이브 번호.</summary>
        public event Action<int> OnWaveCleared;

        /// <summary>마지막 웨이브까지 깼다.</summary>
        public event Action OnVictory;

        /// <summary>플레이어가 죽었다.</summary>
        public event Action OnPlayerDied;

        /// <summary>지킬 집이 무너졌다.</summary>
        public event Action OnHouseDestroyed;

        /// <summary>지킬 집. 없으면 null.</summary>
        public DefenseBase House => house;

        private void Awake()
        {
            // 이전 씬에서 시간이 멈춘 채 넘어와도 정상 속도로 흐르게 한다.
            Time.timeScale = NormalTimeScale;

            // 새 판은 동전 0부터.
            Wallet.ResetForNewRun();

            if (settings == null || settings.GetEnemyCount(1) <= 0)
            {
                Debug.LogError($"[{nameof(WaveDirector)}] {name}: WaveSettings가 비었거나 1웨이브 좀비가 없어 웨이브를 시작하지 않습니다.", this);
                enabled = false;
                return;
            }

            // HUD가 Start에서 집 HP를 읽으므로 Awake에서 채워 둔다.
            BindHouse();
        }

        private void BindHouse()
        {
            house = FindAnyObjectByType<DefenseBase>();
            if (house == null) { return; }

            if (house.Health == null)
            {
                Debug.LogError($"[{nameof(WaveDirector)}] {house.name}: 집의 Health가 연결되지 않아 집을 지키는 규칙 없이 진행합니다.", house);
                house = null;
                return;
            }

            house.Health.Initialize(settings.HouseMaxHealth);
            house.Health.OnDied += HandleHouseDestroyed;
        }

        private void Start()
        {
            // Start에서 찾는 이유: 플레이어의 Health는 자기 Awake에서 초기화된다.
            BindPlayer();
            enemyContainer = new GameObject(EnemyContainerName).transform;

            if (!enabled) { return; }

            Debug.Log($"[{nameof(WaveDirector)}] 준비 단계 — F를 눌러 1웨이브 시작", this);
            OnStatusChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (playerHealth != null) { playerHealth.OnDied -= HandlePlayerDied; }
            if (house != null && house.Health != null) { house.Health.OnDied -= HandleHouseDestroyed; }
        }

        private void Update()
        {
            switch (CurrentPhase)
            {
                case Phase.Preparing:
                case Phase.Break:
                    if (playerInput != null && playerInput.WasReadyPressedThisFrame) { ToggleLocalReady(); }
                    TickCountdown(Time.deltaTime);
                    break;

                case Phase.Fighting:
                    TickSpawning(Time.deltaTime);
                    break;
            }
        }

        private void BindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            playerHealth = player != null ? player.GetComponent<Health>() : null;
            playerInput = player != null ? player.GetComponent<PlayerInputReader>() : null;

            if (playerHealth == null)
            {
                Debug.LogError($"[{nameof(WaveDirector)}] '{PlayerTag}' 태그의 Health를 찾지 못했습니다. 웨이브를 시작하지 않습니다.", this);
                enabled = false;
                return;
            }

            playerHealth.OnDied += HandlePlayerDied;
        }

        /// <summary>이 컴퓨터의 플레이어 준비를 켜거나 끈다 (F 키, 상점의 READY 버튼).</summary>
        public void ToggleLocalReady() => ToggleReady(LocalPlayerId);

        /// <summary>
        /// 그 플레이어의 준비를 켜거나 끈다. 웨이브 사이에만 된다.
        /// 과반수가 되면 카운트다운을 시작하고, 카운트다운 중 과반수가 깨지면 멈춘다.
        /// </summary>
        public void ToggleReady(int playerId)
        {
            if (!IsBetweenWaves) { return; }

            bool ready = vote.Toggle(playerId);
            Debug.Log($"[{nameof(WaveDirector)}] 플레이어 {playerId} {(ready ? "준비" : "준비 취소")} ({vote.ReadyCount}/{RequiredReady})", this);

            if (vote.HasMajority(PlayerCount))
            {
                if (countdownRemaining < 0f) { BeginCountdown(); }
            }
            else
            {
                countdownRemaining = -1f;
            }

            OnStatusChanged?.Invoke();
        }

        private void BeginCountdown()
        {
            countdownRemaining = settings.StartCountdown;
            shownCountdown = Mathf.CeilToInt(countdownRemaining);
        }

        private void TickCountdown(float deltaTime)
        {
            if (countdownRemaining < 0f) { return; }

            countdownRemaining -= deltaTime;
            if (countdownRemaining <= 0f)
            {
                StartWave(NextWave);
                return;
            }

            int seconds = Mathf.CeilToInt(countdownRemaining);
            if (seconds == shownCountdown) { return; }

            shownCountdown = seconds;
            OnStatusChanged?.Invoke();
        }

        private void StartWave(int wave)
        {
            CurrentWave = wave;
            CurrentPhase = Phase.Fighting;
            countdownRemaining = -1f;
            vote.Clear();

            settings.FillSpawnQueue(wave, spawnQueue);
            aliveEnemies = 0;
            spawnCooldown = 0f;

            Debug.Log($"[{nameof(WaveDirector)}] 웨이브 {wave} / {TotalWaves} 시작 — 적 {spawnQueue.Count}마리", this);
            OnWaveStarted?.Invoke(wave);
            OnStatusChanged?.Invoke();
        }

        private void TickSpawning(float deltaTime)
        {
            spawnCooldown -= deltaTime;
            if (spawnQueue.Count == 0 || aliveEnemies >= settings.MaxAliveEnemies || spawnCooldown > 0f) { return; }

            // 자리를 못 찾으면 쿨다운을 쓰지 않고 다음 프레임에 다시 해 본다.
            if (TrySpawnEnemy(spawnQueue[spawnQueue.Count - 1]))
            {
                spawnQueue.RemoveAt(spawnQueue.Count - 1);
                spawnCooldown = settings.SpawnInterval;
            }
        }

        private bool TrySpawnEnemy(EnemyBrain prefab)
        {
            Transform player = playerHealth.transform;
            if (!EdgeSpawnPicker.TryPick(settings, player.position, player.forward, out Vector3 point)) { return false; }

            Vector3 toPlayer = player.position - point;
            toPlayer.y = 0f;
            Quaternion facing = toPlayer.sqrMagnitude > MinFacingDistance * MinFacingDistance
                ? Quaternion.LookRotation(toPlayer)
                : Quaternion.identity;

            EnemyBrain enemy = Instantiate(prefab, point, facing, enemyContainer);
            enemySerial++;
            enemy.name = $"{prefab.name}_W{CurrentWave}_{enemySerial}";

            // 프리팹 기준점 높이와 상관없이 NavMesh 위에 정확히 올린다.
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null) { agent.Warp(point); }

            Health health = enemy.GetComponent<Health>();
            if (health != null) { health.OnDied += HandleEnemyDied; }

            // 집이 있으면 나온 쪽에서 가까운 벽의 두드리는 자리를 정해 준다.
            if (house != null) { enemy.SetBaseTarget(house.Health, house.PickAttackPoint(point), house.Center); }

            // 웨이브 적은 숲에 들어서자마자 플레이어 위치를 알고 끝까지 쫓아온다 (집이 있으면 집으로 간다).
            enemy.Alert();

            aliveEnemies++;
            return true;
        }

        private void HandleEnemyDied()
        {
            aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
            TotalKills++;
            OnStatusChanged?.Invoke();

            if (CurrentPhase == Phase.Fighting && RemainingEnemies == 0) { HandleWaveCleared(); }
        }

        private void HandleWaveCleared()
        {
            // 바닥에 남은 동전은 지금 다 끌어온다 (줍느라 돌아다니지 않게).
            Coin.CollectAllRemaining();

            Debug.Log($"[{nameof(WaveDirector)}] 웨이브 {CurrentWave} 클리어 — 동전 {Wallet.Coins}", this);
            OnWaveCleared?.Invoke(CurrentWave);

            if (CurrentWave >= TotalWaves)
            {
                HandleVictory();
                return;
            }

            // 탄약·HP는 채우지 않는다. 쉬는 시간에 상점에서 산다.
            CurrentPhase = Phase.Break;
            vote.Clear();
            countdownRemaining = -1f;
            OnStatusChanged?.Invoke();
        }

        private void HandleVictory()
        {
            CurrentPhase = Phase.Victory;
            Debug.Log($"[{nameof(WaveDirector)}] 승리 — {TotalKills}마리 처치. {settings.VictoryReturnDelay}초 뒤 타이틀로.", this);

            OnVictory?.Invoke();
            OnStatusChanged?.Invoke();
            StartCoroutine(LoadSceneAfter(StageOrder.TitleBuildIndex, settings.VictoryReturnDelay));
        }

        private void HandlePlayerDied()
        {
            if (!TryEnterDefeat("플레이어 사망")) { return; }
            OnPlayerDied?.Invoke();
        }

        private void HandleHouseDestroyed()
        {
            if (!TryEnterDefeat("집이 무너짐")) { return; }
            OnHouseDestroyed?.Invoke();
        }

        /// <summary>
        /// 졌다: 잠시 뒤 타이틀로. 이미 끝난 판(승리·패배)이면 false.
        /// 플레이어 사망과 집 붕괴가 같은 프레임에 겹쳐도 한 번만 처리한다.
        /// </summary>
        private bool TryEnterDefeat(string reason)
        {
            if (CurrentPhase == Phase.Victory || CurrentPhase == Phase.Defeated) { return false; }
            CurrentPhase = Phase.Defeated;
            countdownRemaining = -1f;

            Debug.Log($"[{nameof(WaveDirector)}] 패배: {reason} (웨이브 {CurrentWave}, {TotalKills}마리 처치) — {settings.DeathReturnDelay}초 뒤 타이틀로.", this);

            OnStatusChanged?.Invoke();
            StartCoroutine(LoadSceneAfter(StageOrder.TitleBuildIndex, settings.DeathReturnDelay));
            return true;
        }

        private IEnumerator LoadSceneAfter(int buildIndex, float delay)
        {
            yield return new WaitForSeconds(delay);
            SceneManager.LoadScene(buildIndex);
        }
    }
}
