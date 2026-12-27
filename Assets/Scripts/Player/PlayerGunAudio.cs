using System.Collections.Generic;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 플레이어가 한 발 쏠 때마다(PlayerGunner.OnFired) 지금 든 총의 총소리(GunData.fireSounds 중 하나)와
    /// 먼 울림(fireTailSounds 중 하나)을 낸다. 내 총소리는 귀 바로 옆이라 방향 없는 2D 소리로 낸다.
    /// 총소리 칸(AudioSource)은 여러 개를 돌려 쓴다 → 연사로 겹쳐도 앞 발이 끊기지 않고, 발마다 음높이를 따로 줄 수 있다
    /// (한 AudioSource의 PlayOneShot은 음높이를 바꾸면 이미 울리는 소리까지 같이 바뀐다).
    /// 꼬리는 칸 하나로 쏠 때마다 처음부터 다시 튼다 → 연사 중엔 쌓이지 않고, 마지막 발 뒤에만 끝까지 울린다.
    /// 재장전 소리(GunData.reloadSounds)는 재장전 시간의 정해진 지점마다 내고, 재장전이 취소되면 남은 소리를 버리고 울리던 소리도 끊는다.
    /// 한 발씩 넣는 총(산탄총)은 넣는 구간의 소리를 넣는 발 수만큼 다시 낸다.
    /// 바꿔 들면(PlayerGunner.OnWeaponChanged) 새 총의 꺼내는 소리(GunData.equipSounds 중 하나)를 낸다. 빨리 연달아 바꾸면 앞 소리는 끊는다.
    /// 빈 탄창으로 방아쇠를 당기면(PlayerGunner.OnDryFire) 딸깍 소리(GunData.dryFireSound)를 낸다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerGunner))]
    public class PlayerGunAudio : MonoBehaviour
    {
        /// <summary>
        /// 동시에 울릴 수 있는 총소리 수. 소총(9.75발/초)의 총소리는 약 0.4초 들리므로 4~5발이 겹친다.
        /// 다 차면 가장 오래된 소리를 끊고 새로 낸다 (8칸이면 0.8초 지난 소리라 이미 거의 안 들림).
        /// </summary>
        private const int ShotVoiceCount = 8;

        /// <summary>내 총소리는 다른 소리보다 먼저 들려야 한다 (0 = 가장 중요, 기본 128).</summary>
        private const int ShotPriority = 32;

        /// <summary>꼬리는 총소리보다 덜 중요하다.</summary>
        private const int TailPriority = 64;

        /// <summary>재장전 소리 칸 수. 앞 소리가 끝나기 전에 다음 소리가 나도 끊기지 않게 둘을 번갈아 쓴다.</summary>
        private const int ReloadVoiceCount = 2;

        private const int ReloadPriority = 64;

        private const int EquipPriority = 64;

        private const int DryFirePriority = 64;

        private PlayerGunner gunner;
        private AudioSource[] shotVoices;
        private AudioSource tailVoice;
        private int nextShotVoice;
        private int lastShotIndex = -1;
        private int lastTailIndex = -1;

        private AudioSource[] reloadVoices;
        private int nextReloadVoice;

        private AudioSource equipVoice;
        private AudioSource dryFireVoice;

        /// <summary>총마다 지난번에 고른 꺼내는 소리. 총을 번갈아 들기 때문에 총별로 따로 기억해야 같은 총의 같은 소리가 연달아 나지 않는다.</summary>
        private readonly Dictionary<GunData, int> lastEquipIndexByGun = new Dictionary<GunData, int>();

        /// <summary>지금 재장전 중인 총 (재장전 중이 아니면 null)과 다음에 낼 소리 순번.</summary>
        private GunData reloadingGun;
        private int nextReloadCue;

        private void Awake()
        {
            gunner = GetComponent<PlayerGunner>();

            shotVoices = new AudioSource[ShotVoiceCount];
            for (int i = 0; i < ShotVoiceCount; i++)
            {
                shotVoices[i] = CreateVoice(ShotPriority);
            }

            tailVoice = CreateVoice(TailPriority);

            reloadVoices = new AudioSource[ReloadVoiceCount];
            for (int i = 0; i < ReloadVoiceCount; i++)
            {
                reloadVoices[i] = CreateVoice(ReloadPriority);
            }

            equipVoice = CreateVoice(EquipPriority);
            dryFireVoice = CreateVoice(DryFirePriority);
        }

        private AudioSource CreateVoice(int priority)
        {
            AudioSource voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 0f;
            voice.priority = priority;
            return voice;
        }

        private void OnEnable()
        {
            gunner.OnFired += HandleFired;
            gunner.OnReloadStarted += HandleReloadStarted;
            gunner.OnReloadRepeated += HandleReloadRepeated;
            gunner.OnReloadEnded += HandleReloadEnded;
            gunner.OnWeaponChanged += HandleWeaponChanged;
            gunner.OnDryFire += HandleDryFire;
        }

        private void OnDisable()
        {
            gunner.OnFired -= HandleFired;
            gunner.OnReloadStarted -= HandleReloadStarted;
            gunner.OnReloadRepeated -= HandleReloadRepeated;
            gunner.OnReloadEnded -= HandleReloadEnded;
            gunner.OnWeaponChanged -= HandleWeaponChanged;
            gunner.OnDryFire -= HandleDryFire;
        }

        private void Update()
        {
            if (reloadingGun == null) { return; }

            PlayReloadCuesUpTo(gunner.ReloadProgress);
        }

        private void HandleWeaponChanged(GunData gun)
        {
            if (gun == null) { return; }

            if (!lastEquipIndexByGun.TryGetValue(gun, out int lastEquipIndex)) { lastEquipIndex = -1; }
            AudioClip clip = AudioClipPicker.Pick(gun.EquipSounds, ref lastEquipIndex);
            lastEquipIndexByGun[gun] = lastEquipIndex;
            if (clip == null)
            {
                // 꺼내는 소리가 없는 총으로 바꿨으면 앞 총의 꺼내는 소리도 멈춘다.
                equipVoice.Stop();
                return;
            }

            PlayOn(equipVoice, clip, gun.EquipVolume, 1f);
        }

        private void HandleDryFire()
        {
            GunData gun = gunner.CurrentGun;
            if (gun == null || gun.DryFireSound == null) { return; }

            PlayOn(dryFireVoice, gun.DryFireSound, gun.DryFireVolume, 1f);
        }

        private void HandleReloadStarted()
        {
            reloadingGun = gunner.CurrentGun;
            nextReloadCue = 0;

            // 0% 지점 소리는 누른 그 순간에 낸다.
            if (reloadingGun != null) { PlayReloadCuesUpTo(0f); }
        }

        /// <summary>다음 발을 넣으러 되돌아간다 → 아직 안 낸 소리를 마저 내고, 넣는 구간의 첫 소리부터 다시 낸다.</summary>
        private void HandleReloadRepeated()
        {
            if (reloadingGun == null) { return; }

            PlayReloadCuesUpTo(reloadingGun.RoundInsertEnd);

            IReadOnlyList<TimedSound> cues = reloadingGun.ReloadSounds;
            nextReloadCue = 0;
            while (nextReloadCue < cues.Count && cues[nextReloadCue].at < reloadingGun.RoundInsertStart) { nextReloadCue++; }
        }

        private void HandleReloadEnded(bool completed)
        {
            if (reloadingGun == null) { return; }

            if (completed)
            {
                // 이 스크립트의 Update보다 재장전이 먼저 끝난 프레임에도 마지막 소리를 빠뜨리지 않는다.
                PlayReloadCuesUpTo(1f);
            }
            else
            {
                foreach (AudioSource voice in reloadVoices) { voice.Stop(); }
            }

            reloadingGun = null;
        }

        /// <summary>재장전 진행률(0~1)까지 지난 소리 중 아직 안 낸 것을 낸다.</summary>
        private void PlayReloadCuesUpTo(float progress)
        {
            IReadOnlyList<TimedSound> cues = reloadingGun.ReloadSounds;
            while (nextReloadCue < cues.Count && cues[nextReloadCue].at <= progress)
            {
                TimedSound cue = cues[nextReloadCue];
                nextReloadCue++;
                if (cue.clip == null) { continue; }

                AudioSource voice = reloadVoices[nextReloadVoice];
                nextReloadVoice = (nextReloadVoice + 1) % ReloadVoiceCount;
                PlayOn(voice, cue.clip, reloadingGun.ReloadVolume, 1f);
            }
        }

        private void HandleFired()
        {
            GunData gun = gunner.CurrentGun;
            if (gun == null) { return; }

            float variation = gun.FirePitchVariation;
            float pitch = gun.FirePitch * (1f + Random.Range(-variation, variation));

            AudioClip shot = AudioClipPicker.Pick(gun.FireSounds, ref lastShotIndex);
            if (shot != null)
            {
                AudioSource voice = shotVoices[nextShotVoice];
                nextShotVoice = (nextShotVoice + 1) % ShotVoiceCount;
                PlayOn(voice, shot, gun.FireVolume, pitch);
            }

            AudioClip tail = AudioClipPicker.Pick(gun.FireTailSounds, ref lastTailIndex);
            if (tail != null)
            {
                PlayOn(tailVoice, tail, gun.FireTailVolume, pitch);
            }
        }

        private static void PlayOn(AudioSource voice, AudioClip clip, float volume, float pitch)
        {
            voice.Stop();
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch;
            voice.Play();
        }
    }
}
