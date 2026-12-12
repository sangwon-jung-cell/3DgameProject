using System.Collections.Generic;
using Allike.Combat;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 플레이어가 한 발 쏠 때마다(PlayerGunner.OnFired) 지금 든 총의 총소리(GunData.fireSounds 중 하나)와
    /// 먼 울림(fireTailSounds 중 하나)을 낸다. 내 총소리는 귀 바로 옆이라 방향 없는 2D 소리로 낸다.
    /// 총소리 칸(AudioSource)은 여러 개를 돌려 쓴다 → 연사로 겹쳐도 앞 발이 끊기지 않고, 발마다 음높이를 따로 줄 수 있다
    /// (한 AudioSource의 PlayOneShot은 음높이를 바꾸면 이미 울리는 소리까지 같이 바뀐다).
    /// 꼬리는 칸 하나로 쏠 때마다 처음부터 다시 튼다 → 연사 중엔 쌓이지 않고, 마지막 발 뒤에만 끝까지 울린다.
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

        private PlayerGunner gunner;
        private AudioSource[] shotVoices;
        private AudioSource tailVoice;
        private int nextShotVoice;
        private int lastShotIndex = -1;
        private int lastTailIndex = -1;

        private void Awake()
        {
            gunner = GetComponent<PlayerGunner>();

            shotVoices = new AudioSource[ShotVoiceCount];
            for (int i = 0; i < ShotVoiceCount; i++)
            {
                shotVoices[i] = CreateVoice(ShotPriority);
            }

            tailVoice = CreateVoice(TailPriority);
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
        }

        private void OnDisable()
        {
            gunner.OnFired -= HandleFired;
        }

        private void HandleFired()
        {
            GunData gun = gunner.CurrentGun;
            if (gun == null) { return; }

            float variation = gun.FirePitchVariation;
            float pitch = 1f + Random.Range(-variation, variation);

            AudioClip shot = PickClip(gun.FireSounds, ref lastShotIndex);
            if (shot != null)
            {
                AudioSource voice = shotVoices[nextShotVoice];
                nextShotVoice = (nextShotVoice + 1) % ShotVoiceCount;
                PlayOn(voice, shot, gun.FireVolume, pitch);
            }

            AudioClip tail = PickClip(gun.FireTailSounds, ref lastTailIndex);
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

        /// <summary>목록에서 무작위로 하나 고른다. 둘 이상이면 바로 전에 고른 것은 피한다. 비었으면 null.</summary>
        private static AudioClip PickClip(IReadOnlyList<AudioClip> clips, ref int lastIndex)
        {
            if (clips == null || clips.Count == 0) { return null; }

            int index = Random.Range(0, clips.Count);
            if (clips.Count > 1 && index == lastIndex)
            {
                index = (index + 1 + Random.Range(0, clips.Count - 1)) % clips.Count;
            }

            lastIndex = index;
            return clips[index];
        }
    }
}
