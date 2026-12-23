using UnityEngine;

namespace Allike.Stage
{
    /// <summary>등불·모닥불 빛이 살짝 흔들리게 한다. 밝기만 바꾸고 다른 것은 건드리지 않는다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [Tooltip("원래 밝기에서 줄어들 수 있는 비율 (0 = 안 흔들림)")]
        [Range(0f, 1f)]
        [SerializeField] private float strength = 0.15f;

        [Tooltip("흔들리는 빠르기")]
        [Min(0.1f)]
        [SerializeField] private float speed = 5f;

        private Light source;
        private float baseIntensity;
        private float offset;

        private void Awake()
        {
            source = GetComponent<Light>();
            baseIntensity = source.intensity;
            offset = Random.value * 100f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(offset + Time.time * speed, offset);
            source.intensity = baseIntensity * (1f - strength * noise);
        }

        /// <summary>맵 생성 도구가 부른다.</summary>
        public void SetUp(float newStrength) => strength = newStrength;
    }
}
