using System;
using System.Collections;
using System.Collections.Generic;
using Allike.Core;
using Allike.Economy;
using Allike.Enemy;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Allike.Stage
{
    /// <summary>
    /// 스테이지 한 판의 진행을 맡는다. 스테이지 씬마다 하나씩 둔다 (씬을 넘어 살아남는 싱글톤이 아니다).
    /// - 씬의 몬스터가 모두 죽으면 빌드 설정의 다음 씬을 불러온다. 다음 씬이 없으면 게임 클리어 후 타이틀로 돌아간다.
    /// - 플레이어가 죽으면 현재 씬을 다시 불러온다.
    /// 씬을 새로 불러오면 플레이어가 HP·탄약을 가득 채운 채 시작하므로 따로 넘겨줄 상태가 없다.
    /// 스테이지 번호는 빌드 설정의 씬 순서를 따른다. 0번 씬은 타이틀이라 스테이지는 1번 씬부터 센다 (<see cref="StageOrder"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class StageDirector : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float NormalTimeScale = 1f;

        [Tooltip("모든 몬스터를 처치한 뒤 다음 스테이지로 넘어가기까지 (초). 클리어 문구를 보여주는 시간이다")]
        [Min(0f)]
        [SerializeField] private float nextStageDelay = 2f;

        [Tooltip("마지막 스테이지를 클리어한 뒤 타이틀로 돌아가기까지 (초). GAME CLEAR 문구를 보여주는 시간이다")]
        [Min(0f)]
        [SerializeField] private float returnToTitleDelay = 3f;

        [Tooltip("플레이어가 죽은 뒤 스테이지를 다시 시작하기까지 (초)")]
        [Min(0f)]
        [SerializeField] private float restartDelay = 2f;

        private readonly List<Health> trackedEnemies = new List<Health>();
        private Health playerHealth;

        /// <summary>클리어·사망 중 하나가 이미 일어났는지. 둘이 같은 순간에 겹쳐도 먼저 난 쪽만 처리한다.</summary>
        private bool isResolved;

        /// <summary>1부터 시작하는 스테이지 번호. 빌드 설정에 없거나 스테이지 구간 앞(타이틀)의 씬이면 0 이하.</summary>
        public int StageNumber
        {
            get
            {
                int buildIndex = SceneManager.GetActiveScene().buildIndex;
                return buildIndex < 0 ? 0 : buildIndex - StageOrder.FirstStageBuildIndex + 1;
            }
        }

        /// <summary>빌드 설정에 들어 있는 스테이지 수 (타이틀 등 앞쪽 씬은 빼고 센다).</summary>
        public int TotalStages => Mathf.Max(0, SceneManager.sceneCountInBuildSettings - StageOrder.FirstStageBuildIndex);

        public bool IsFinalStage => StageNumber <= 0 || StageNumber >= TotalStages;

        public int RemainingEnemies { get; private set; }

        /// <summary>남은 몬스터 수가 바뀔 때 발행. 인자는 남은 수.</summary>
        public event Action<int> OnRemainingEnemiesChanged;

        /// <summary>이 스테이지를 클리어했고 곧 다음 스테이지로 넘어간다.</summary>
        public event Action OnStageCleared;

        /// <summary>마지막 스테이지까지 클리어했다. 곧 타이틀로 돌아간다.</summary>
        public event Action OnGameCleared;

        /// <summary>플레이어가 죽었고 곧 이 스테이지를 다시 시작한다.</summary>
        public event Action OnPlayerDied;

        private void Awake()
        {
            // 이전 씬에서 시간이 멈춘 채 넘어와도 이 스테이지는 정상 속도로 흐르게 한다.
            Time.timeScale = NormalTimeScale;

            // 이번 스테이지에서 주울 몫은 0부터. 죽어서 다시 시작할 때 이미 버렸지만, 어떤 길로 들어와도 확정 안 된 동전이 넘어오지 않게 한 번 더 비운다.
            Wallet.DiscardPending();

            if (StageNumber <= 0)
            {
                Debug.LogWarning($"[{nameof(StageDirector)}] 현재 씬이 빌드 설정에 없어 스테이지 번호를 알 수 없습니다. 클리어하면 게임 클리어로 처리합니다.", this);
            }
        }

        private void Start()
        {
            // Start에서 찾는 이유: 몬스터·플레이어의 Health는 각자의 Awake에서 초기화된다.
            BindPlayer();
            BindEnemies();
        }

        private void OnDestroy()
        {
            if (playerHealth != null) { playerHealth.OnDied -= HandlePlayerDied; }

            foreach (Health enemy in trackedEnemies)
            {
                if (enemy != null) { enemy.OnDied -= HandleEnemyDied; }
            }
        }

        private void BindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            playerHealth = player != null ? player.GetComponent<Health>() : null;

            if (playerHealth == null)
            {
                Debug.LogError($"[{nameof(StageDirector)}] '{PlayerTag}' 태그의 Health를 찾지 못했습니다. 사망 시 재시작이 동작하지 않습니다.", this);
                return;
            }

            playerHealth.OnDied += HandlePlayerDied;
        }

        private void BindEnemies()
        {
            // 몬스터는 씬에 직접 배치하므로(스포너 없음) 시작 시점의 목록이 이 스테이지의 전부다.
            foreach (EnemyBrain brain in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Health enemyHealth = brain.GetComponent<Health>();
                if (enemyHealth == null || !enemyHealth.IsAlive) { continue; }

                enemyHealth.OnDied += HandleEnemyDied;
                trackedEnemies.Add(enemyHealth);
            }

            RemainingEnemies = trackedEnemies.Count;
            OnRemainingEnemiesChanged?.Invoke(RemainingEnemies);

            // 처음부터 몬스터가 없는 맵(지금의 숲 — 웨이브 생존으로 바꾸는 중)은 클리어 판정을 하지 않고 자유롭게 돌아다니게 둔다.
            // 예전엔 바로 클리어 처리해서 들어가자마자 타이틀로 튕겨 나왔다.
            if (RemainingEnemies == 0)
            {
                Debug.Log($"[{nameof(StageDirector)}] 이 맵에는 배치된 몬스터가 없어 클리어 판정을 하지 않습니다.", this);
            }
        }

        private void HandleEnemyDied()
        {
            RemainingEnemies = Mathf.Max(0, RemainingEnemies - 1);
            OnRemainingEnemiesChanged?.Invoke(RemainingEnemies);

            if (RemainingEnemies == 0) { HandleAllEnemiesDefeated(); }
        }

        private void HandleAllEnemiesDefeated()
        {
            if (isResolved) { return; }
            isResolved = true;

            // 곧 씬이 바뀌어 주우러 갈 시간이 없다. 바닥에 남은 동전은 지금 다 지갑에 넣는다 (날아오는 모습만 보여줌).
            Coin.CollectAllRemaining();

            // 이번 스테이지에서 번 동전을 확정하고 파일에 저장한다.
            int earned = Wallet.PendingCoins;
            Wallet.ConfirmStage();
            Debug.Log($"[{nameof(StageDirector)}] 동전 {earned}개 확정 → 저장된 동전 {Wallet.BankedCoins}", this);

            if (IsFinalStage)
            {
                Debug.Log($"[{nameof(StageDirector)}] 마지막 스테이지 클리어 — 게임 클리어, {returnToTitleDelay}초 뒤 타이틀로.", this);
                OnGameCleared?.Invoke();
                StartCoroutine(LoadSceneAfter(StageOrder.TitleBuildIndex, returnToTitleDelay));
                return;
            }

            Debug.Log($"[{nameof(StageDirector)}] 스테이지 {StageNumber} 클리어 — {nextStageDelay}초 뒤 다음 스테이지.", this);
            OnStageCleared?.Invoke();
            StartCoroutine(LoadSceneAfter(SceneManager.GetActiveScene().buildIndex + 1, nextStageDelay));
        }

        private void HandlePlayerDied()
        {
            if (isResolved) { return; }
            isResolved = true;

            // 이번 스테이지에서 주운 동전은 확정되지 않았으니 버린다 (죽고 다시 잡기로 무한히 버는 것 방지).
            int lost = Wallet.DiscardPending();
            Debug.Log($"[{nameof(StageDirector)}] 플레이어 사망 — 이번 스테이지 동전 {lost}개 잃음, {restartDelay}초 뒤 스테이지 {StageNumber} 재시작.", this);
            OnPlayerDied?.Invoke();

            int currentIndex = SceneManager.GetActiveScene().buildIndex;
            if (currentIndex < 0)
            {
                Debug.LogError($"[{nameof(StageDirector)}] 빌드 설정에 없는 씬이라 다시 불러올 수 없습니다.", this);
                return;
            }

            StartCoroutine(LoadSceneAfter(currentIndex, restartDelay));
        }

        private IEnumerator LoadSceneAfter(int buildIndex, float delay)
        {
            yield return new WaitForSeconds(delay);
            SceneManager.LoadScene(buildIndex);
        }
    }
}
