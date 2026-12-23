using System.Collections.Generic;
using UnityEngine;

namespace Allike.Audio
{
    /// <summary>밤 산의 배경 소리와 긴장 소리의 크기·간격. NightAmbience가 읽는다.</summary>
    [CreateAssetMenu(fileName = "AmbienceSettings", menuName = "Allike/Ambience Settings")]
    public class AmbienceSettings : ScriptableObject
    {
        [Header("늘 깔리는 소리")]
        [Tooltip("바람·벌레 소리 (이어 붙는 소리)")]
        [SerializeField] private AudioClip night;
        [Range(0f, 1f)]
        [SerializeField] private float nightVolume = 0.4f;

        [Header("가끔 멀리서 나는 소리")]
        [SerializeField] private AudioClip[] distant;
        [Range(0f, 1f)]
        [SerializeField] private float distantVolume = 0.35f;

        [Tooltip("소리와 소리 사이 (초, 최소~최대)")]
        [SerializeField] private Vector2 distantInterval = new Vector2(14f, 38f);

        [Header("쫓길 때")]
        [Tooltip("낮게 깔리는 불길한 소리 (이어 붙는 소리)")]
        [SerializeField] private AudioClip chase;
        [Range(0f, 1f)]
        [SerializeField] private float chaseVolume = 0.5f;

        [Tooltip("커지는 데 걸리는 시간 / 가라앉는 데 걸리는 시간 (초)")]
        [SerializeField] private Vector2 chaseFade = new Vector2(0.9f, 5f);

        [Header("심장 소리")]
        [SerializeField] private AudioClip heartbeat;
        [Range(0f, 1f)]
        [SerializeField] private float heartbeatVolume = 0.75f;

        [Tooltip("HP가 이 비율 아래로 내려가면 들리기 시작해, 낮을수록 크고 빨라진다")]
        [Range(0f, 1f)]
        [SerializeField] private float heartbeatBelow = 0.4f;

        public AudioClip Night => night;
        public float NightVolume => nightVolume;
        public IReadOnlyList<AudioClip> Distant => distant;
        public float DistantVolume => distantVolume;
        public Vector2 DistantInterval => distantInterval;
        public AudioClip Chase => chase;
        public float ChaseVolume => chaseVolume;
        public Vector2 ChaseFade => chaseFade;
        public AudioClip Heartbeat => heartbeat;
        public float HeartbeatVolume => heartbeatVolume;
        public float HeartbeatBelow => heartbeatBelow;
    }
}
