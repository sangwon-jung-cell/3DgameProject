using System;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 내 총·근접이 적을 맞혔을 때(PlayerGunner·PlayerSkillCaster의 OnHitConfirmed) 맞힌 소리를 내고,
    /// 히트마커(HitMarkerHud)가 듣도록 OnHitConfirmed를 한 곳에서 다시 알린다. 포탑·지뢰가 맞힌 건 알리지 않는다.
    /// 소리는 귀 옆에서 나는 2D 소리. AudioSource 여러 칸을 돌려 써서 연사에도 앞 소리가 끊기지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerHitFeedback : MonoBehaviour
    {
        /// <summary>연사(최대 12.5발/초)에 몸통 + 처치 소리가 겹쳐도 남는 칸 수.</summary>
        private const int VoiceCount = 4;

        /// <summary>총소리(32·64)보다 뒤, 발소리(96)보다 앞.</summary>
        private const int VoicePriority = 48;

        [SerializeField] private HitFeedbackSettings settings;

        private PlayerGunner gunner;
        private PlayerSkillCaster skillCaster;
        private AudioSource[] voices;
        private int nextVoice;
        private int lastBodyIndex = -1;
        private int lastHeadIndex = -1;
        private int lastKillIndex = -1;

        /// <summary>내 공격이 적을 맞혔을 때. 히트마커가 듣는다.</summary>
        public event Action<HitConfirm> OnHitConfirmed;

        public HitFeedbackSettings Settings => settings;

        private void Awake()
        {
            gunner = GetComponent<PlayerGunner>();
            skillCaster = GetComponent<PlayerSkillCaster>();

            if (settings == null)
            {
                Debug.LogWarning($"[{nameof(PlayerHitFeedback)}] {name}: HitFeedbackSettings가 없어 맞힌 소리·표시를 내지 않습니다.", this);
                enabled = false;
                return;
            }

            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                AudioSource voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.priority = VoicePriority;
                voices[i] = voice;
            }
        }

        private void OnEnable()
        {
            if (gunner != null) { gunner.OnHitConfirmed += HandleHit; }
            if (skillCaster != null) { skillCaster.OnHitConfirmed += HandleHit; }
        }

        private void OnDisable()
        {
            if (gunner != null) { gunner.OnHitConfirmed -= HandleHit; }
            if (skillCaster != null) { skillCaster.OnHitConfirmed -= HandleHit; }
        }

        private void HandleHit(HitConfirm confirm)
        {
            if (!confirm.Hit) { return; }

            if (confirm.Headshot) { Play(AudioClipPicker.Pick(settings.HeadHitSounds, ref lastHeadIndex), settings.HeadHitVolume); }
            else { Play(AudioClipPicker.Pick(settings.BodyHitSounds, ref lastBodyIndex), settings.BodyHitVolume); }

            if (confirm.Killed) { Play(AudioClipPicker.Pick(settings.KillSounds, ref lastKillIndex), settings.KillVolume); }

            OnHitConfirmed?.Invoke(confirm);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null) { return; }

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % VoiceCount;

            float variation = settings.PitchVariation;
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = 1f + UnityEngine.Random.Range(-variation, variation);
            voice.Play();
        }
    }
}
