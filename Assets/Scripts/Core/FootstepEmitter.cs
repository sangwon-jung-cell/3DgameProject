using System.Collections.Generic;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 움직일 때 발자국 소리를 낸다. 플레이어와 좀비가 같이 쓴다 (설정은 FootstepData, 이동 상태는 같은 오브젝트의 IFootstepMotion).
    /// - 걸은 거리로 걸음 시점을 정한다 (FootstepCadence): 빠를수록 자주, 멈추면 조용
    /// - 최고 속도에 비해 느리면(플레이어의 걷기) 소리를 내지 않는다
    /// - 공중에서 땅에 닿으면 착지 소리 (설정에 있을 때만)
    /// - 발이 FootstepSurfaceArea(집 안 나무 마루 등) 안이면 그 바닥 소리를 쓴다
    /// 소리는 발 높이에 만든 AudioSource 2개로 번갈아 낸다 (빠른 걸음이 앞 소리를 끊지 않게).
    /// </summary>
    [DisallowMultipleComponent]
    public class FootstepEmitter : MonoBehaviour
    {
        private const int VoiceCount = 2;
        private const string VoiceObjectName = "Footsteps";

        [SerializeField] private FootstepData data;

        [Tooltip("소리가 나는 곳 = 이 오브젝트 기준 아래로 이 거리 (발 높이, m)")]
        [SerializeField] private float feetOffset = 0.9f;

        private IFootstepMotion motion;
        private readonly FootstepCadence cadence = new FootstepCadence();
        private AudioSource[] voices;
        private int nextVoice;
        private AudioClip lastClip;

        private void Awake()
        {
            motion = GetComponent<IFootstepMotion>();
            if (data == null || motion == null)
            {
                Debug.LogWarning($"[{nameof(FootstepEmitter)}] {name}: FootstepData 또는 이동 상태(IFootstepMotion)가 없어 발소리를 내지 않습니다.", this);
                enabled = false;
                return;
            }

            var voiceObject = new GameObject(VoiceObjectName).transform;
            voiceObject.SetParent(transform, false);
            voiceObject.localPosition = Vector3.down * feetOffset;

            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                AudioSource voice = voiceObject.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = data.SpatialBlend;
                voice.rolloffMode = AudioRolloffMode.Logarithmic;
                voice.minDistance = data.MinDistance;
                voice.maxDistance = data.MaxDistance;
                voice.dopplerLevel = 0f;
                voice.priority = data.Priority;
                voices[i] = voice;
            }
        }

        private void Update()
        {
            bool audible = motion.NormalizedSpeed >= data.MinNormalizedSpeed;
            FootstepEvent step = cadence.Tick(motion.IsGrounded, motion.GroundSpeed, audible, data.StrideLength, Time.deltaTime);

            if (step == FootstepEvent.Step) { PlayStep(); }
            else if (step == FootstepEvent.Land) { PlayLanding(); }
        }

        private void PlayStep()
        {
            FootstepSurfaceArea area = FootstepSurfaceArea.Find(transform.position);
            if (area != null) { Play(area.StepSounds, data.Volume * area.VolumeScale, 1f); }
            else { Play(data.StepSounds, data.Volume, 1f); }
        }

        private void PlayLanding()
        {
            Play(data.LandSounds, data.LandVolume, data.LandPitch);
        }

        private void Play(IReadOnlyList<AudioClip> clips, float volume, float pitchScale)
        {
            AudioClip clip = PickClip(clips);
            if (clip == null) { return; }

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % VoiceCount;

            voice.clip = clip;
            voice.volume = volume * (1f + Random.Range(-data.VolumeVariation, data.VolumeVariation));
            voice.pitch = data.Pitch * pitchScale * (1f + Random.Range(-data.PitchVariation, data.PitchVariation));
            voice.Play();
        }

        /// <summary>무작위로 고르되 바로 전 소리는 피한다 (2개 이상일 때).</summary>
        private AudioClip PickClip(IReadOnlyList<AudioClip> clips)
        {
            if (clips == null || clips.Count == 0) { return null; }
            if (clips.Count == 1) { return lastClip = clips[0]; }

            int index = Random.Range(0, clips.Count);
            if (clips[index] == lastClip)
            {
                // 다른 칸 중에서 고른다 (반복 없이 한 번에).
                index = (index + 1 + Random.Range(0, clips.Count - 1)) % clips.Count;
            }

            return lastClip = clips[index];
        }
    }
}
