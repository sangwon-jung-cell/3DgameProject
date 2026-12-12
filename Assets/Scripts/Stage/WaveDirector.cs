using System;
using System.Collections;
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
    /// - 웨이브마다 정해진 수의 적을 맵 가장자리에서 하나씩 내보낸다 (동시에 최대 N마리). 나오자마자 플레이어를 쫓는다
    /// - 웨이브의 적을 다 잡으면 탄약을 가득 채우고 잠시 쉰 뒤 다음 웨이브 (HP는 회복 없음)
    /// - 마지막 웨이브까지 깨면 승리: 이번 판에 주운 동전을 확정·저장하고 타이틀로
    /// - 죽거나 지킬 집(DefenseBase)이 무너지면 이번 판 동전은 전부 사라지고 타이틀로 (상점에서 쓰고 다시 1웨이브부터)
    /// - 집이 있으면 좀비마다 집 둘레의 두드리는 자리를 정해 준다 (평소엔 집으로, 플레이어가 가까우면 플레이어로)
    /// 규칙 숫자는 WaveSettings, 나올 자리는 EdgeSpawnPicker가 정한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveDirector : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float NormalTimeScale = 1f;
        private const string EnemyContainerName = "Enemies";

        /// <summary>나온 적이 처음 바라볼 방향을 정할 때, 플레이어와 이보다 가까우면 기본 방향을 쓴다 (m).</summary>
        private const float MinFacingDistance = 0.1f;

        [SerializeField] private WaveSettings settings;

        private Health playerHealth;
        private PlayerGunner playerGunner;

        /// <summary>지킬 집. 씬에 없으면 null이고 예전처럼 플레이어만 지키면 된다.</summary>
        private DefenseBase house;
        private Transform enemyContainer;

        /// <summary>이번 웨이브에서 아직 내보내지 않은 적 수.</summary>
        private int enemiesToSpawn;

        /// <summary>지금 숲에 살아 있는 이번 웨이브 적 수.</summary>
        private int aliveEnemies;

        private float spawnCooldown;
        private float countdownRemaining;
        private int shownCountdown = -1;
        private int enemySerial;

        public enum Phase
        {
            /// <summary>숲에 들어와 1웨이브를 기다리는 중.</summary>
            Starting,
            /// <summary>적이 나오고 싸우는 중.</summary>
            Fighting,
            /// <summary>웨이브를 깨고 다음 웨이브를 기다리는 중.</summary>
            Break,
            /// <summary>마지막 웨이브까지 깼다. 곧 타이틀로.</summary>
            Victory,
            /// <summary>플레이어가 죽었다. 곧 타이틀로.</summary>
            Defeated,
        }

        public Phase CurrentPhase { get; private set; } = Phase.Starting;

        /// <summary>지금(또는 쉬는 동안엔 방금 깬) 웨이브 번호. 1부터. 시작 전엔 0.</summary>
        public int CurrentWave { get; private set; }

        public int TotalWaves => settings != null ? settings.WaveCount : 0;

        /// <summary>이번 웨이브에서 더 잡아야 하는 적 수 (아직 안 나온 적 + 살아 있는 적).</summary>
        public int RemainingEnemies => enemiesToSpawn + aliveEnemies;

        /// <summary>다음 웨이브까지 남은 초 (올림). 기다리는 중이 아니면 0.</summary>
        public int CountdownSeconds => shownCountdown > 0 ? shownCountdown : 0;

        /// <summary>웨이브가 시작됐다. 인자는 웨이브 번호.</summary>
        public event Action<int> OnWaveStarted;

        /// <summary>이번 웨이브에서 더 잡아야 하는 적 수가 바뀌었다.</summary>
        public event Action<int> OnRemainingEnemiesChanged;

        /// <summary>웨이브를 깼다 (마지막 웨이브는 OnVictory도 이어서 온다). 인자는 웨이브 번호.</summary>
        public event Action<int> OnWaveCleared;

        /// <summary>다음 웨이브까지 남은 초가 바뀌었다 (1초 단위). 0이면 기다림이 끝났다.</summary>
        public event Action<int> OnCountdownChanged;

        /// <summary>마지막 웨이브까지 깼다. 인자는 이번 판에 확정된 동전 수.</summary>
        public event Action<int> OnVictory;

        /// <summary>플레이어가 죽었다. 인자는 잃은 동전 수.</summary>
        public event Action<int> OnPlayerDied;

        /// <summary>지킬 집이 무너졌다. 인자는 잃은 동전 수.</summary>
        public event Action<int> OnHouseDestroyed;

        /// <summary>지킬 집. 없으면 null.</summary>
        public DefenseBase House => house;

        private void Awake()
        {
            // 이전 씬에서 시간이 멈춘 채 넘어와도 정상 속도로 흐르게 한다.
            Time.timeScale = NormalTimeScale;

            // 새 판은 주운 동전 0부터. 어떤 길로 들어와도 확정 안 된 동전이 넘어오지 않게 비운다.
            Wallet.DiscardPending();

            if (settings == null || settings.EnemyPrefab == null)
            {
                Debug.LogError($"[{nameof(WaveDirector)}] {name}: WaveSettings 또는 적 프리팹이 비어 있어 웨이브를 시작하지 않습니다.", this);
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

            BeginCountdown(settings.FirstWaveDelay);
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
                case Phase.Starting:
                case Phase.Break:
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
            playerGunner = player != null ? player.GetComponent<PlayerGunner>() : null;

            if (playerHealth == null)
            {
                Debug.LogError($"[{nameof(WaveDirector)}] '{PlayerTag}' 태그의 Health를 찾지 못했습니다. 웨이브를 시작하지 않습니다.", this);
                enabled = false;
                return;
            }

            playerHealth.OnDied += HandlePlayerDied;
        }

        private void BeginCountdown(float seconds)
        {
            countdownRemaining = seconds;
            UpdateShownCountdown();
        }

        private void TickCountdown(float deltaTime)
        {
            countdownRemaining -= deltaTime;
            UpdateShownCountdown();

            if (countdownRemaining <= 0f) { StartWave(CurrentWave + 1); }
        }

        private void UpdateShownCountdown()
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(countdownRemaining));
            if (seconds == shownCountdown) { return; }

            shownCountdown = seconds;
            OnCountdownChanged?.Invoke(seconds);
        }

        private void StartWave(int wave)
        {
            CurrentWave = wave;
            CurrentPhase = Phase.Fighting;
            enemiesToSpawn = settings.GetEnemyCount(wave);
            aliveEnemies = 0;
            spawnCooldown = 0f;

            shownCountdown = 0;
            OnCountdownChanged?.Invoke(0);

            Debug.Log($"[{nameof(WaveDirector)}] 웨이브 {wave} / {TotalWaves} 시작 — 적 {enemiesToSpawn}마리", this);
            OnWaveStarted?.Invoke(wave);
            OnRemainingEnemiesChanged?.Invoke(RemainingEnemies);
        }

        private void TickSpawning(float deltaTime)
        {
            spawnCooldown -= deltaTime;
            if (enemiesToSpawn <= 0 || aliveEnemies >= settings.MaxAliveEnemies || spawnCooldown > 0f) { return; }

            // 자리를 못 찾으면 쿨다운을 쓰지 않고 다음 프레임에 다시 해 본다.
            if (TrySpawnEnemy()) { spawnCooldown = settings.SpawnInterval; }
        }

        private bool TrySpawnEnemy()
        {
            Transform player = playerHealth.transform;
            if (!EdgeSpawnPicker.TryPick(settings, player.position, player.forward, out Vector3 point)) { return false; }

            Vector3 toPlayer = player.position - point;
            toPlayer.y = 0f;
            Quaternion facing = toPlayer.sqrMagnitude > MinFacingDistance * MinFacingDistance
                ? Quaternion.LookRotation(toPlayer)
                : Quaternion.identity;

            EnemyBrain enemy = Instantiate(settings.EnemyPrefab, point, facing, enemyContainer);
            enemySerial++;
            enemy.name = $"{settings.EnemyPrefab.name}_W{CurrentWave}_{enemySerial}";

            // 프리팹 기준점 높이와 상관없이 NavMesh 위에 정확히 올린다.
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null) { agent.Warp(point); }

            Health health = enemy.GetComponent<Health>();
            if (health != null) { health.OnDied += HandleEnemyDied; }

            // 집이 있으면 나온 쪽에서 가까운 벽의 두드리는 자리를 정해 준다.
            if (house != null) { enemy.SetBaseTarget(house.Health, house.PickAttackPoint(point), house.Center); }

            // 웨이브 적은 숲에 들어서자마자 플레이어 위치를 알고 끝까지 쫓아온다 (집이 있으면 집으로 간다).
            enemy.Alert();

            enemiesToSpawn--;
            aliveEnemies++;
            return true;
        }

        private void HandleEnemyDied()
        {
            aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
            OnRemainingEnemiesChanged?.Invoke(RemainingEnemies);

            if (CurrentPhase == Phase.Fighting && RemainingEnemies == 0) { HandleWaveCleared(); }
        }

        private void HandleWaveCleared()
        {
            // 바닥에 남은 동전은 지금 다 끌어온다 (줍느라 쉬는 시간을 다 쓰지 않게). 확정은 아직 아니다.
            Coin.CollectAllRemaining();

            Debug.Log($"[{nameof(WaveDirector)}] 웨이브 {CurrentWave} 클리어 — 주운 동전(미확정) {Wallet.PendingCoins}", this);
            OnWaveCleared?.Invoke(CurrentWave);

            if (CurrentWave >= TotalWaves)
            {
                HandleVictory();
                return;
            }

            // 쉬는 동안 탄만 가득 채운다. HP는 회복하지 않는다.
            if (playerGunner != null) { playerGunner.RefillAllAmmo(); }

            CurrentPhase = Phase.Break;
            BeginCountdown(settings.BreakDuration);
        }

        private void HandleVictory()
        {
            CurrentPhase = Phase.Victory;

            // 끝까지 살아 나와야만 이번 판 동전이 확정·저장된다.
            int earned = Wallet.PendingCoins;
            Wallet.ConfirmPending();
            Debug.Log($"[{nameof(WaveDirector)}] 승리 — 동전 {earned}개 확정 → 저장된 동전 {Wallet.BankedCoins}. {settings.VictoryReturnDelay}초 뒤 타이틀로.", this);

            OnVictory?.Invoke(earned);
            StartCoroutine(LoadSceneAfter(StageOrder.TitleBuildIndex, settings.VictoryReturnDelay));
        }

        private void HandlePlayerDied()
        {
            if (!TryEnterDefeat("플레이어 사망", out int lost)) { return; }
            OnPlayerDied?.Invoke(lost);
        }

        private void HandleHouseDestroyed()
        {
            if (!TryEnterDefeat("집이 무너짐", out int lost)) { return; }
            OnHouseDestroyed?.Invoke(lost);
        }

        /// <summary>
        /// 졌다: 이번 판 동전을 버리고 잠시 뒤 타이틀로. 이미 끝난 판(승리·패배)이면 false.
        /// 플레이어 사망과 집 붕괴가 같은 프레임에 겹쳐도 한 번만 처리한다.
        /// </summary>
        private bool TryEnterDefeat(string reason, out int lost)
        {
            lost = 0;
            if (CurrentPhase == Phase.Victory || CurrentPhase == Phase.Defeated) { return false; }
            CurrentPhase = Phase.Defeated;

            // 살아 나가지 못했으니 이번 판에 주운 동전은 전부 버린다.
            lost = Wallet.DiscardPending();
            Debug.Log($"[{nameof(WaveDirector)}] 패배: {reason} (웨이브 {CurrentWave}) — 동전 {lost}개 잃음, {settings.DeathReturnDelay}초 뒤 타이틀로.", this);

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
