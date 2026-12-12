using Allike.Enemy;
using UnityEngine;

namespace Allike.Stage
{
    /// <summary>
    /// 웨이브 생존 한 판의 규칙. 몇 웨이브인지, 웨이브마다 몇 마리인지, 언제·어디서 나오는지, 쉬는 시간.
    /// WaveDirector가 읽고, 나올 자리는 EdgeSpawnPicker가 이 값으로 고른다.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveSettings", menuName = "Allike/Wave Settings")]
    public class WaveSettings : ScriptableObject
    {
        [Header("웨이브")]
        [Tooltip("이 웨이브까지 깨면 승리. 이번 판 동전은 이때만 확정된다")]
        [Min(1)]
        [SerializeField] private int waveCount = 10;

        [Tooltip("1웨이브에 나오는 적 수")]
        [Min(1)]
        [SerializeField] private int firstWaveEnemies = 4;

        [Tooltip("웨이브가 하나 오를 때마다 더해지는 적 수 (1웨이브 4, +2면 10웨이브 22마리)")]
        [Min(0)]
        [SerializeField] private int enemiesAddedPerWave = 2;

        [Tooltip("숲에 동시에 살아 있을 수 있는 최대 적 수. 넘으면 하나가 죽을 때까지 기다렸다 나온다")]
        [Min(1)]
        [SerializeField] private int maxAliveEnemies = 8;

        [Tooltip("적이 한 마리씩 나오는 간격 (초)")]
        [Min(0.05f)]
        [SerializeField] private float spawnInterval = 1.5f;

        [Header("지킬 집")]
        [Tooltip("숲 가운데 집(DefenseBase)의 최대 HP. 0이 되면 진다. 한 판 내내 회복 없음. 좀비 한 번 할퀴기 = Skill_EnemyClaw 데미지(8)")]
        [Min(1f)]
        [SerializeField] private float houseMaxHealth = 1500f;

        [Header("쉬는 시간")]
        [Tooltip("숲에 들어와 1웨이브가 시작되기까지 (초)")]
        [Min(0f)]
        [SerializeField] private float firstWaveDelay = 3f;

        [Tooltip("웨이브를 깨고 다음 웨이브까지 쉬는 시간 (초). 이때 탄약을 가득 채운다 (HP는 회복 없음)")]
        [Min(0f)]
        [SerializeField] private float breakDuration = 8f;

        [Header("끝")]
        [Tooltip("마지막 웨이브를 깨고 타이틀로 돌아가기까지 (초). VICTORY 문구를 보여주는 시간")]
        [Min(0f)]
        [SerializeField] private float victoryReturnDelay = 4f;

        [Tooltip("죽고 나서 타이틀로 돌아가기까지 (초). YOU DIED 문구를 보여주는 시간")]
        [Min(0f)]
        [SerializeField] private float deathReturnDelay = 3f;

        [Header("나오는 적·자리")]
        [Tooltip("나오는 적 프리팹 (Enemy_Grunt). 나오자마자 플레이어를 쫓는다")]
        [SerializeField] private EnemyBrain enemyPrefab;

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
        public int MaxAliveEnemies => maxAliveEnemies;
        public float HouseMaxHealth => houseMaxHealth;
        public float SpawnInterval => spawnInterval;
        public float FirstWaveDelay => firstWaveDelay;
        public float BreakDuration => breakDuration;
        public float VictoryReturnDelay => victoryReturnDelay;
        public float DeathReturnDelay => deathReturnDelay;
        public EnemyBrain EnemyPrefab => enemyPrefab;
        public float MapHalfSize => mapHalfSize;
        public float EdgeInsetMin => edgeInsetMin;
        public float EdgeInsetMax => edgeInsetMax;
        public float MinSpawnDistance => minSpawnDistance;
        public float AvoidViewHalfAngle => avoidViewHalfAngle;

        /// <summary>wave번째(1부터) 웨이브에 나오는 적 수.</summary>
        public int GetEnemyCount(int wave)
        {
            return firstWaveEnemies + enemiesAddedPerWave * Mathf.Max(0, wave - 1);
        }

        private void OnValidate()
        {
            edgeInsetMax = Mathf.Max(edgeInsetMax, edgeInsetMin);
        }
    }
}
