using System.Collections.Generic;
using Allike.Core;
using Allike.Enemy;
using UnityEngine;

namespace Allike.Audio
{
    /// <summary>
    /// 좀비 목소리. 보이기 전에 먼저 들려서 어디쯤 있는지 짐작하게 한다 (3D 소리).
    /// 어슬렁거릴 땐 가끔 신음, 알아채면 으르렁, 휘두를 때와 죽을 때 한 번씩.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyVoice : MonoBehaviour
    {
        private const string VoiceObjectName = "Voice";
        private const int Priority = 110;
        private const float MouthHeight = 0.7f;

        /// <summary>쫓는 동안엔 신음을 이 배수만큼 자주 낸다.</summary>
        private const float HuntingIntervalScale = 0.4f;

        [SerializeField] private EnemyVoiceData data;

        private EnemyBrain brain;
        private EnemyAttacker attacker;
        private AudioSource source;
        private float idleRemaining;
        private bool wasHunting;
        private int lastIdle = -1, lastAlert = -1, lastAttack = -1, lastDeath = -1;

        private void Awake()
        {
            brain = GetComponent<EnemyBrain>();
            attacker = GetComponent<EnemyAttacker>();
            if (data == null)
            {
                Debug.LogWarning($"[{nameof(EnemyVoice)}] {name}: EnemyVoiceData가 없어 소리를 내지 않습니다.", this);
                enabled = false;
                return;
            }

            var mouth = new GameObject(VoiceObjectName);
            mouth.transform.SetParent(transform, false);
            mouth.transform.localPosition = Vector3.up * MouthHeight;
            source = mouth.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = data.MinDistance;
            source.maxDistance = data.MaxDistance;
            source.priority = Priority;
            idleRemaining = Random.Range(0f, data.IdleInterval.y);
        }

        private void OnEnable()
        {
            brain.OnStateChanged += HandleStateChanged;
            if (attacker != null) { attacker.OnAttacked += HandleAttacked; }
        }

        private void OnDisable()
        {
            brain.OnStateChanged -= HandleStateChanged;
            if (attacker != null) { attacker.OnAttacked -= HandleAttacked; }
        }

        private void Update()
        {
            if (brain.State == EnemyState.Dead) { return; }

            idleRemaining -= Time.deltaTime;
            if (idleRemaining > 0f || source.isPlaying) { return; }

            idleRemaining = Random.Range(data.IdleInterval.x, data.IdleInterval.y) * (wasHunting ? HuntingIntervalScale : 1f);
            Play(data.Idle, ref lastIdle, 0.75f);
        }

        private void HandleStateChanged(EnemyState state)
        {
            if (state == EnemyState.Dead)
            {
                Play(data.Death, ref lastDeath, 1f);
                return;
            }

            // 쫓기와 때리기를 오갈 때마다 으르렁거리지 않게, 새로 알아챘을 때만.
            bool isHunting = state == EnemyState.Chase || state == EnemyState.Attack;
            if (isHunting && !wasHunting) { Play(data.Alert, ref lastAlert, 1f); }
            wasHunting = isHunting;
        }

        private void HandleAttacked() => Play(data.Attack, ref lastAttack, 1f);

        private void Play(IReadOnlyList<AudioClip> clips, ref int last, float volumeScale)
        {
            AudioClip clip = AudioClipPicker.Pick(clips, ref last);
            if (clip == null) { return; }

            source.clip = clip;
            source.volume = data.Volume * volumeScale;
            source.pitch = data.Pitch * (1f + Random.Range(-data.PitchVariation, data.PitchVariation));
            source.Play();
        }
    }
}
