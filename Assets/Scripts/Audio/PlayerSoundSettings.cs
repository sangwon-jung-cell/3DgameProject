using System.Collections.Generic;
using UnityEngine;

namespace Allike.Audio
{
    /// <summary>총·발소리 말고 플레이어가 내는 소리들. PlayerBodyAudio가 읽는다.</summary>
    [CreateAssetMenu(fileName = "PlayerSoundSettings", menuName = "Allike/Player Sound Settings")]
    public class PlayerSoundSettings : ScriptableObject
    {
        [Tooltip("좀비에게 맞았을 때")]
        [SerializeField] private AudioClip[] hurt;
        [Range(0f, 1f)]
        [SerializeField] private float hurtVolume = 0.9f;
        [Range(0.3f, 2f)]
        [SerializeField] private float hurtPitch = 0.72f;

        [Tooltip("물건을 주웠을 때")]
        [SerializeField] private AudioClip[] pickup;
        [Range(0f, 1f)]
        [SerializeField] private float pickupVolume = 0.8f;

        [Tooltip("손전등을 켜고 끌 때")]
        [SerializeField] private AudioClip flashlight;
        [Range(0f, 1f)]
        [SerializeField] private float flashlightVolume = 0.5f;
        [Range(0.3f, 3f)]
        [SerializeField] private float flashlightPitch = 1.7f;

        [Tooltip("총으로 휘두를 때")]
        [SerializeField] private AudioClip[] swing;
        [Range(0f, 1f)]
        [SerializeField] private float swingVolume = 0.6f;

        public IReadOnlyList<AudioClip> Hurt => hurt;
        public float HurtVolume => hurtVolume;
        public float HurtPitch => hurtPitch;
        public IReadOnlyList<AudioClip> Pickup => pickup;
        public float PickupVolume => pickupVolume;
        public AudioClip Flashlight => flashlight;
        public float FlashlightVolume => flashlightVolume;
        public float FlashlightPitch => flashlightPitch;
        public IReadOnlyList<AudioClip> Swing => swing;
        public float SwingVolume => swingVolume;
    }
}
