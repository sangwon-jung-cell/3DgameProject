using Allike.Core;
using Allike.Enemy;
using UnityEngine;

namespace Allike.Audio
{
    /// <summary>
    /// 밤 산의 소리: 바람·벌레가 늘 깔리고, 가끔 먼 데서 무언가 울고, 쫓기면 낮은 소리가 차오르고, 다치면 심장이 뛴다.
    /// 좀비가 몇 마리 쫓아오는지는 EnemyBrain.HuntingCount로만 안다.
    /// </summary>
    [DisallowMultipleComponent]
    public class NightAmbience : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const int LoopPriority = 16;

        /// <summary>한 마리가 쫓아올 때의 긴장도와, 한 마리 늘 때마다 더하는 값.</summary>
        private const float FirstHunterTension = 0.6f;
        private const float ExtraHunterTension = 0.15f;
        private const float FastestHeartbeat = 1.45f;

        /// <summary>먼 소리가 나는 곳까지의 거리 (m).</summary>
        private const float DistantRange = 26f;

        [SerializeField] private AmbienceSettings settings;

        private AudioSource night, chase, heartbeat, distant;
        private Health playerHealth;
        private float tension;
        private float distantRemaining;
        private int lastDistant = -1;

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogWarning($"[{nameof(NightAmbience)}] {name}: AmbienceSettings가 없어 배경 소리를 내지 않습니다.", this);
                enabled = false;
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            playerHealth = player != null ? player.GetComponent<Health>() : null;
            night = CreateLoop("Night", settings.Night, settings.NightVolume);
            chase = CreateLoop("Chase", settings.Chase, 0f);
            heartbeat = CreateLoop("Heartbeat", settings.Heartbeat, 0f);
            distant = CreateSource("Distant");
            distant.spatialBlend = 1f;
            distant.rolloffMode = AudioRolloffMode.Linear;
            distant.minDistance = DistantRange * 0.5f;
            distant.maxDistance = DistantRange * 3f;
            distantRemaining = settings.DistantInterval.x;
        }

        private AudioSource CreateLoop(string sourceName, AudioClip clip, float volume)
        {
            AudioSource source = CreateSource(sourceName);
            source.clip = clip;
            source.volume = volume;
            source.loop = true;
            source.priority = LoopPriority;
            if (clip != null) { source.Play(); }
            return source;
        }

        private AudioSource CreateSource(string sourceName)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            return source;
        }

        private void Update()
        {
            bool isAlive = playerHealth == null || playerHealth.IsAlive;
            int hunters = isAlive ? EnemyBrain.HuntingCount : 0;
            float target = hunters > 0 ? Mathf.Min(1f, FirstHunterTension + (hunters - 1) * ExtraHunterTension) : 0f;
            float fade = target > tension ? settings.ChaseFade.x : settings.ChaseFade.y;
            tension = Mathf.MoveTowards(tension, target, Time.deltaTime / Mathf.Max(0.05f, fade));
            chase.volume = settings.ChaseVolume * tension;

            float hurt = isAlive && playerHealth != null ? Mathf.InverseLerp(settings.HeartbeatBelow, 0.05f, playerHealth.NormalizedHealth) : 0f;
            heartbeat.volume = settings.HeartbeatVolume * Mathf.Sqrt(hurt);
            heartbeat.pitch = Mathf.Lerp(1f, FastestHeartbeat, hurt);

            TickDistant();
        }

        private void TickDistant()
        {
            distantRemaining -= Time.deltaTime;
            if (distantRemaining > 0f || playerHealth == null) { return; }

            distantRemaining = Random.Range(settings.DistantInterval.x, settings.DistantInterval.y);
            AudioClip clip = AudioClipPicker.Pick(settings.Distant, ref lastDistant);
            if (clip == null) { return; }

            Vector2 around = Random.insideUnitCircle.normalized * DistantRange;
            distant.transform.position = playerHealth.transform.position + new Vector3(around.x, 6f, around.y);
            distant.clip = clip;
            distant.volume = settings.DistantVolume;
            distant.pitch = Random.Range(0.92f, 1.06f);
            distant.Play();
        }
    }
}
