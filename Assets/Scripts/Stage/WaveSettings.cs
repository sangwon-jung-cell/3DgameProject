using System;
using System.Collections.Generic;
using Allike.Enemy;
using UnityEngine;

namespace Allike.Stage
{
    /// <summary>
    /// 한 종류의 좀비가 웨이브마다 몇 마리 나오는지. firstWave부터 baseCount마리, 그 뒤 웨이브마다 addedPerWave씩 늘어난다 (소수는 내림).
    /// </summary>
    [Serializable]
    public class EnemySpawnGroup
    {
        [Tooltip("나오는 좀비 프리팹")]
        public EnemyBrain prefab;

        [Tooltip("이 웨이브부터 나온다 (1부터)")]
        [Min(1)] public int firstWave = 1;

        [Tooltip("처음 나오는 웨이브의 마릿수")]
        [Min(0)] public int baseCount = 1;

        [Tooltip("웨이브가 하나 오를 때마다 늘어나는 마릿수 (0.5면 두 웨이브에 한 마리)")]
        [Min(0f)] public float addedPerWave = 1f;

        /// <summary>wave번째 웨이브에 나오는 이 종류의 마릿수.</summary>
        public int GetCount(int wave)
        {
            if (prefab == null || wave < firstWave) { return 0; }
            return baseCount + Mathf.FloorToInt(addedPerWave * (wave - firstWave) + 0.0001f);
        }
    }

    /// <summary>
    /// 웨이브 생존 한 판의 규칙. 몇 웨이브인지, 웨이브마다 어떤 좀비가 몇 마리인지, 언제·어디서 나오는지.
    /// 웨이브 사이엔 시간 제한이 없고 플레이어(들)가 준비(F)해야 다음 웨이브가 시작된다 — 과반수가 준비하면 startCountdown 뒤 시작.
    /// WaveDirector가 읽고, 나올 자리는 EdgeSpawnPicker가 이 값으로 고른다.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveSettings", menuName = "Allike/Wave Settings")]
    public class WaveSettings : ScriptableObject
    {
        [Header("웨이브")]
        [Tooltip("이 웨이브까지 깨면 승리")]
        [Min(1)]
        [SerializeField] private int waveCount = 10;

        [Tooltip("좀비 종류별 마릿수 규칙. 한 웨이브의 좀비는 이 목록을 합쳐 섞은 순서로 나온다")]
        [SerializeField] private List<EnemySpawnGroup> spawnGroups = new List<EnemySpawnGroup>();

        [Tooltip("숲에 동시에 살아 있을 수 있는 최대 적 수. 넘으면 하나가 죽을 때까지 기다렸다 나온다")]
        [Min(1)]
        [SerializeField] private int maxAliveEnemies = 10;

        [Tooltip("적이 한 마리씩 나오는 간격 (초)")]
        [Min(0.05f)]
        [SerializeField] private float spawnInterval = 1.2f;

        [Header("지킬 집")]
        [Tooltip("숲 가운데 집(DefenseBase)의 최대 HP. 0이 되면 진다. 저절로 회복되지 않고 상점에서 수리한다")]
        [Min(1f)]
        [SerializeField] private float houseMaxHealth = 1500f;

        [Header("웨이브 시작")]
        [Tooltip("과반수가 준비(F)한 뒤 웨이브가 시작되기까지 (초). 이 동안 준비를 풀면 취소된다")]
        [Min(0f)]
        [SerializeField] private float startCountdown = 3f;

        [Header("끝")]
        [Tooltip("마지막 웨이브를 깨고 타이틀로 돌아가기까지 (초). VICTORY 문구를 보여주는 시간")]
        [Min(0f)]
        [SerializeField] private float victoryReturnDelay = 6f;

        [Tooltip("지고 나서 타이틀로 돌아가기까지 (초). YOU DIED 문구를 보여주는 시간")]
        [Min(0f)]
        [SerializeField] private float deathReturnDelay = 5f;

        [Header("나오는 자리")]
        [Tooltip("놀 수 있는 땅의 반폭 (m). 숲은 100×100이라 50. 적은 이 가장자리 근처에서 나온다")]
        [Min(1f)]
        [SerializeField] private float mapHalfSize = 50f;

        [Tooltip("가장자리에서 이만큼 안쪽부터 (m)")]
        [Min(0f)]
        [SerializeField] private float edgeInsetMin = 1.5f;

        [Tooltip("가장자리에서 이만큼 안쪽까지 (m). 이 띠 안의 아무 데서나 나온다")]
        [Min(0f)]
        [SerializeField] private float edgeInsetMax = 6f;

        [Tooltip("플레이어에게서 최소 이만큼 떨어진 곳에서만 나온다 (m). 안개(20m에 30%, 40m에 76%) 속에서 나오게")]
        [Min(0f)]
        [SerializeField] private float minSpawnDistance = 30f;

        [Tooltip("플레이어가 보는 방향 ± 이 각도 안은 되도록 피한다 (도). 눈앞에서 갑자기 생기지 않게. 자리가 없으면 결국 허용")]
        [Range(0f, 180f)]
        [SerializeField] private float avoidViewHalfAngle = 50f;

        public int WaveCount => waveCount;
        public IReadOnlyList<EnemySpawnGroup> SpawnGroups => spawnGroups;
        public int MaxAliveEnemies => maxAliveEnemies;
        public float HouseMaxHealth => houseMaxHealth;
        public float SpawnInterval => spawnInterval;
        public float StartCountdown => startCountdown;
        public float VictoryReturnDelay => victoryReturnDelay;
        public float DeathReturnDelay => deathReturnDelay;
        public float MapHalfSize => mapHalfSize;
        public float EdgeInsetMin => edgeInsetMin;
        public float EdgeInsetMax => edgeInsetMax;
        public float MinSpawnDistance => minSpawnDistance;
        public float AvoidViewHalfAngle => avoidViewHalfAngle;

        /// <summary>wave번째(1부터) 웨이브에 나오는 적 수 (모든 종류 합).</summary>
        public int GetEnemyCount(int wave)
        {
            int total = 0;
            foreach (EnemySpawnGroup group in spawnGroups) { total += group.GetCount(wave); }
            return total;
        }

        /// <summary>wave번째 웨이브에 나올 좀비 프리팹을 마릿수만큼 넣고 섞어서 queue에 채운다.</summary>
        public void FillSpawnQueue(int wave, List<EnemyBrain> queue)
        {
            queue.Clear();
            foreach (EnemySpawnGroup group in spawnGroups)
            {
                int count = group.GetCount(wave);
                for (int i = 0; i < count; i++) { queue.Add(group.prefab); }
            }

            // 섞기 (Fisher–Yates). 덩치가 한꺼번에 몰려오지 않게.
            for (int i = queue.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (queue[i], queue[j]) = (queue[j], queue[i]);
            }
        }

        private void OnValidate()
        {
            edgeInsetMax = Mathf.Max(edgeInsetMax, edgeInsetMin);
        }
    }
}
