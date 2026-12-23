using System;
using System.Collections.Generic;
using Allike.Enemy;
using UnityEngine;

namespace Allike.Stage
{
    /// <summary>한 판에 나오는 좀비 한 종류와 마릿수.</summary>
    [Serializable]
    public class ZombieGroup
    {
        public EnemyBrain prefab;

        [Min(0)] public int count = 1;
    }

    /// <summary>산속 탈출 한 판의 규칙 숫자. EscapeDirector가 읽는다.</summary>
    [CreateAssetMenu(fileName = "EscapeSettings", menuName = "Allike/Escape Settings")]
    public class EscapeSettings : ScriptableObject
    {
        [Header("탈출")]
        [Tooltip("탈출 지점에서 이 거리(m, 수평) 안에 들어오면 탈출 성공")]
        [Min(0.5f)]
        [SerializeField] private float exitRadius = 2.5f;

        [Tooltip("탈출한 뒤 타이틀로 돌아가기까지 (초)")]
        [Min(0f)]
        [SerializeField] private float escapeReturnDelay = 7f;

        [Tooltip("죽은 뒤 타이틀로 돌아가기까지 (초)")]
        [Min(0f)]
        [SerializeField] private float deathReturnDelay = 5f;

        [Header("좀비")]
        [Tooltip("종류별 마릿수. 판을 시작할 때 한꺼번에 길 여기저기에 놓이고, 죽여도 다시 나오지 않는다")]
        [SerializeField] private List<ZombieGroup> zombies = new List<ZombieGroup>();

        [Tooltip("출발 지점에서 이 거리(m) 안에는 좀비를 놓지 않는다")]
        [Min(0f)]
        [SerializeField] private float safeStartRadius = 35f;

        [Tooltip("좀비끼리 처음에 떨어져 있는 거리 (m). 자리가 모자라면 조금씩 줄인다")]
        [Min(0f)]
        [SerializeField] private float zombieSpacing = 18f;

        public float ExitRadius => exitRadius;
        public float EscapeReturnDelay => escapeReturnDelay;
        public float DeathReturnDelay => deathReturnDelay;
        public IReadOnlyList<ZombieGroup> Zombies => zombies;
        public float SafeStartRadius => safeStartRadius;
        public float ZombieSpacing => zombieSpacing;
    }
}
