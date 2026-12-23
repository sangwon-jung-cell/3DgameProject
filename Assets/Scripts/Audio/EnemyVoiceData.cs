using System.Collections.Generic;
using UnityEngine;

namespace Allike.Audio
{
    /// <summary>좀비 한 종류의 목소리. 종류마다 높낮이만 달리해 같은 소리를 나눠 쓴다.</summary>
    [CreateAssetMenu(fileName = "EnemyVoiceData", menuName = "Allike/Enemy Voice Data")]
    public class EnemyVoiceData : ScriptableObject
    {
        [Tooltip("어슬렁거릴 때 가끔 내는 소리")]
        [SerializeField] private AudioClip[] idle;

        [Tooltip("플레이어를 알아챘을 때")]
        [SerializeField] private AudioClip[] alert;

        [Tooltip("휘두를 때")]
        [SerializeField] private AudioClip[] attack;

        [Tooltip("죽을 때")]
        [SerializeField] private AudioClip[] death;

        [Tooltip("높낮이 (1 = 그대로, 작을수록 굵다)")]
        [Range(0.4f, 2f)]
        [SerializeField] private float pitch = 1f;

        [Range(0f, 0.3f)]
        [SerializeField] private float pitchVariation = 0.08f;

        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.8f;

        [Tooltip("어슬렁거릴 때 소리와 소리 사이 (초, 최소~최대)")]
        [SerializeField] private Vector2 idleInterval = new Vector2(5f, 13f);

        [Tooltip("이 거리(m)부터 작아지기 시작한다")]
        [Min(0.1f)]
        [SerializeField] private float minDistance = 2.5f;

        [Tooltip("이 거리(m)를 넘으면 안 들린다")]
        [Min(1f)]
        [SerializeField] private float maxDistance = 32f;

        public IReadOnlyList<AudioClip> Idle => idle;
        public IReadOnlyList<AudioClip> Alert => alert;
        public IReadOnlyList<AudioClip> Attack => attack;
        public IReadOnlyList<AudioClip> Death => death;
        public float Pitch => pitch;
        public float PitchVariation => pitchVariation;
        public float Volume => volume;
        public Vector2 IdleInterval => idleInterval;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
    }
}
