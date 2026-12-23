using System.Collections.Generic;
using Allike.Core;
using Allike.Player;
using UnityEngine;

namespace Allike.Audio
{
    /// <summary>맞는 소리·줍는 소리·손전등 딸깍·휘두르는 소리. 다른 컴포넌트의 이벤트에만 반응한다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public class PlayerBodyAudio : MonoBehaviour
    {
        private const int VoiceCount = 4;
        private const int Priority = 48;
        private const float PitchVariation = 0.05f;

        [SerializeField] private PlayerSoundSettings settings;

        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private int nextVoice;
        private Health health;
        private PlayerInteractor interactor;
        private PlayerFlashlight flashlight;
        private PlayerSkillCaster melee;
        private int lastHurt = -1, lastPickup = -1, lastSwing = -1;

        private void Awake()
        {
            health = GetComponent<Health>();
            interactor = GetComponent<PlayerInteractor>();
            flashlight = GetComponent<PlayerFlashlight>();
            melee = GetComponent<PlayerSkillCaster>();
            if (settings == null)
            {
                Debug.LogWarning($"[{nameof(PlayerBodyAudio)}] {name}: PlayerSoundSettings가 없어 소리를 내지 않습니다.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < VoiceCount; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].priority = Priority;
            }
        }

        private void OnEnable()
        {
            health.OnDamaged += HandleDamaged;
            if (interactor != null) { interactor.OnInteracted += HandleInteracted; }
            if (flashlight != null) { flashlight.OnToggled += HandleFlashlight; }
            if (melee != null) { melee.OnCast += HandleSwing; }
        }

        private void OnDisable()
        {
            health.OnDamaged -= HandleDamaged;
            if (interactor != null) { interactor.OnInteracted -= HandleInteracted; }
            if (flashlight != null) { flashlight.OnToggled -= HandleFlashlight; }
            if (melee != null) { melee.OnCast -= HandleSwing; }
        }

        private void HandleDamaged(float amount) => Play(settings.Hurt, ref lastHurt, settings.HurtVolume, settings.HurtPitch);
        private void HandleInteracted() => Play(settings.Pickup, ref lastPickup, settings.PickupVolume, 1f);
        private void HandleFlashlight(bool on) => Play(settings.Flashlight, settings.FlashlightVolume, settings.FlashlightPitch * (on ? 1f : 0.88f));
        private void HandleSwing() => Play(settings.Swing, ref lastSwing, settings.SwingVolume, 1f);

        private void Play(IReadOnlyList<AudioClip> clips, ref int last, float volume, float pitch)
        {
            Play(AudioClipPicker.Pick(clips, ref last), volume, pitch * (1f + Random.Range(-PitchVariation, PitchVariation)));
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) { return; }

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % VoiceCount;
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch;
            voice.Play();
        }
    }
}
