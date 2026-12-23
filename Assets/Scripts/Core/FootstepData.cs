using System.Collections.Generic;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 한 종류(플레이어·좀비 종류별)의 발자국 소리 설정. FootstepEmitter가 읽는다.
    /// </summary>
    [CreateAssetMenu(fileName = "FootstepData", menuName = "Allike/Footstep Data")]
    public class FootstepData : ScriptableObject
    {
        [Header("걸음")]
        [Tooltip("산길(풀·흙) 발소리. 걸음마다 무작위로 고르고 같은 소리를 연달아 내지 않는다")]
        [SerializeField] private AudioClip[] stepSounds;

        [Tooltip("이만큼(m) 움직일 때마다 한 걸음. 달리는 속도 ÷ 보폭 = 1초에 걷는 걸음 수")]
        [Min(0.1f)]
        [SerializeField] private float strideLength = 1.6f;

        [Tooltip("지금 속도 ÷ 최고 속도가 이보다 작으면 소리가 안 난다. 플레이어는 걷기(최고 속도의 약 61%)를 조용하게 하려고 0.75")]
        [Range(0f, 1f)]
        [SerializeField] private float minNormalizedSpeed = 0.1f;

        [Header("착지 (공중에서 땅에 닿을 때, 비우면 소리 없음)")]
        [SerializeField] private AudioClip[] landSounds;

        [Range(0f, 1f)]
        [SerializeField] private float landVolume = 0.6f;

        [Tooltip("착지 소리 음높이 (기본 음높이에 곱함). 1보다 낮으면 묵직하다")]
        [SerializeField] private float landPitch = 0.85f;

        [Header("좀비가 듣는 거리 (플레이어만, 0 = 안 들림)")]
        [Tooltip("한 걸음마다 이 거리(m) 안의 좀비가 듣는다")]
        [Min(0f)]
        [SerializeField] private float stepNoiseRadius;

        [Tooltip("착지할 때 이 거리(m) 안의 좀비가 듣는다")]
        [Min(0f)]
        [SerializeField] private float landNoiseRadius;

        [Header("소리")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.4f;

        [Tooltip("걸음마다 크기가 ± 이 비율 안에서 흔들린다")]
        [Range(0f, 0.5f)]
        [SerializeField] private float volumeVariation = 0.15f;

        [Tooltip("기본 음높이. 덩치는 낮게, 빠른 좀비는 높게")]
        [Range(0.3f, 2f)]
        [SerializeField] private float pitch = 1f;

        [Tooltip("걸음마다 음높이가 ± 이 비율 안에서 흔들린다")]
        [Range(0f, 0.3f)]
        [SerializeField] private float pitchVariation = 0.06f;

        [Header("들리는 거리")]
        [Tooltip("0 = 방향 없이 그대로 (내 발소리), 1 = 3D 위치에서 들림 (좀비)")]
        [Range(0f, 1f)]
        [SerializeField] private float spatialBlend = 1f;

        [Tooltip("이 거리(m) 안에서는 최대 크기")]
        [Min(0.1f)]
        [SerializeField] private float minDistance = 1.5f;

        [Tooltip("이 거리(m)까지 작아지고 그 너머는 더 작아지지 않는다 (로그 감쇠)")]
        [Min(0.2f)]
        [SerializeField] private float maxDistance = 30f;

        [Tooltip("소리 우선순위 (0 = 가장 중요, 256 = 가장 덜 중요). 총소리(32·64)보다 뒤로")]
        [Range(0, 256)]
        [SerializeField] private int priority = 128;

        public IReadOnlyList<AudioClip> StepSounds => stepSounds;
        public float StrideLength => strideLength;
        public float MinNormalizedSpeed => minNormalizedSpeed;
        public IReadOnlyList<AudioClip> LandSounds => landSounds;
        public float LandVolume => landVolume;
        public float LandPitch => landPitch;
        public float StepNoiseRadius => stepNoiseRadius;
        public float LandNoiseRadius => landNoiseRadius;
        public float Volume => volume;
        public float VolumeVariation => volumeVariation;
        public float Pitch => pitch;
        public float PitchVariation => pitchVariation;
        public float SpatialBlend => spatialBlend;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public int Priority => priority;
    }
}
