using System;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 손전등을 F로 켜고 끈다. 켜면 앞이 보이지만 좀비 눈에 잘 띄고, 비춘 좀비는 곧 알아챈다.
    /// 끄면 거의 안 보이는 대신 좀비가 훨씬 가까이 와야 알아챈다 (EnemyBrain이 IVisibility로 물어본다).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerFlashlight : MonoBehaviour, IVisibility
    {
        [Tooltip("켜고 끌 손전등 (Weapon/Flashlight)")]
        [SerializeField] private Light beam;

        [Tooltip("손에 든 총을 비추는 은은한 빛. 손전등을 끄면 같이 어두워진다")]
        [SerializeField] private Light viewModelLight;

        [Tooltip("손전등을 껐을 때 총을 비추는 빛에 곱하는 값")]
        [Range(0f, 1f)]
        [SerializeField] private float darkViewModelLight = 0.25f;

        [Tooltip("비워두면 같은 오브젝트의 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("손전등을 껐을 때 좀비가 알아채는 거리에 곱하는 값")]
        [Range(0.1f, 1f)]
        [SerializeField] private float darkVisibility = 0.45f;

        [Tooltip("비춘 것으로 치는 거리 (m). 안개 때문에 실제로 밝게 보이는 거리")]
        [Min(1f)]
        [SerializeField] private float shineRange = 14f;

        [Tooltip("비춘 것으로 치는 각도 (빛 원뿔의 가운데에서, °)")]
        [Range(1f, 60f)]
        [SerializeField] private float shineAngle = 15f;

        private Health health;
        private float viewModelIntensity;

        public bool IsOn => beam != null && beam.enabled;
        public float VisibilityMultiplier => IsOn ? 1f : darkVisibility;

        /// <summary>켜거나 껐다 (소리·HUD).</summary>
        public event Action<bool> OnToggled;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (viewModelLight != null) { viewModelIntensity = viewModelLight.intensity; }
            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }
            if (beam == null || inputReader == null)
            {
                Debug.LogError($"[{nameof(PlayerFlashlight)}] {name}: 손전등 또는 PlayerInputReader가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (inputReader.WasFlashlightPressedThisFrame && (health == null || health.IsAlive)) { SetOn(!IsOn); }
        }

        public void SetOn(bool on)
        {
            if (beam == null || on == beam.enabled) { return; }

            beam.enabled = on;
            if (viewModelLight != null) { viewModelLight.intensity = viewModelIntensity * (on ? 1f : darkViewModelLight); }
            OnToggled?.Invoke(on);
        }

        public bool IsShiningOn(Vector3 position)
        {
            if (!IsOn) { return false; }

            Vector3 to = position - beam.transform.position;
            return to.sqrMagnitude <= shineRange * shineRange && Vector3.Angle(beam.transform.forward, to) <= shineAngle;
        }
    }
}
