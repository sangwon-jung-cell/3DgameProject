using UnityEngine;

namespace Allike.Defense
{
    /// <summary>
    /// 지뢰가 터질 때의 연출: 불덩이(구)가 빠르게 커지며 옅어지고, 빛이 번쩍했다 꺼지고, 폭발음을 낸다.
    /// 애니메이터·VFX 없이 코드로 짧게 움직인다. 다 끝나면 스스로 지운다. 판정(데미지)은 LandMine이 한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ExplosionEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("커지는 불덩이 (구 메시, 투명 Unlit 머티리얼)")]
        [SerializeField] private Renderer fireball;

        [Tooltip("번쩍하는 빛")]
        [SerializeField] private Light flash;

        [Tooltip("폭발음 (3D)")]
        [SerializeField] private AudioSource audioSource;

        [Tooltip("불덩이가 다 커지고 사라지기까지 (초)")]
        [Min(0.05f)]
        [SerializeField] private float fireballDuration = 0.45f;

        [Tooltip("불덩이 최대 지름 = 폭발 반경 × 이 배수")]
        [Min(0.1f)]
        [SerializeField] private float fireballSizeRatio = 1.1f;

        [Tooltip("빛이 꺼지기까지 (초)")]
        [Min(0.05f)]
        [SerializeField] private float flashDuration = 0.35f;

        [Tooltip("이 시간이 지나면 오브젝트를 지운다 (폭발음 길이보다 길게)")]
        [Min(0.1f)]
        [SerializeField] private float lifetime = 3f;

        private MaterialPropertyBlock block;
        private Color fireballColor = Color.white;
        private float flashIntensity;
        private float maxDiameter = 1f;
        private float elapsed;
        private bool isPlaying;

        /// <summary>연출을 시작한다. radius = 폭발 반경 (m).</summary>
        public void Play(float radius)
        {
            maxDiameter = radius * 2f * fireballSizeRatio;
            elapsed = 0f;
            isPlaying = true;

            if (fireball != null)
            {
                block = new MaterialPropertyBlock();
                fireballColor = fireball.sharedMaterial != null && fireball.sharedMaterial.HasProperty(BaseColorId)
                    ? fireball.sharedMaterial.GetColor(BaseColorId)
                    : new Color(1f, 0.55f, 0.15f, 0.8f);
                fireball.transform.localScale = Vector3.zero;
            }

            if (flash != null) { flashIntensity = flash.intensity; }
            if (audioSource != null) { audioSource.Play(); }

            Destroy(gameObject, lifetime);
        }

        private void Update()
        {
            if (!isPlaying) { return; }

            elapsed += Time.deltaTime;

            if (fireball != null)
            {
                float t = Mathf.Clamp01(elapsed / fireballDuration);
                // 처음엔 확 커지고 끝에서 느려진다.
                float grow = 1f - (1f - t) * (1f - t) * (1f - t);
                fireball.transform.localScale = Vector3.one * (maxDiameter * grow);

                Color color = fireballColor;
                color.a *= 1f - t;
                block.SetColor(BaseColorId, color);
                fireball.SetPropertyBlock(block);
                fireball.enabled = t < 1f;
            }

            if (flash != null)
            {
                float t = Mathf.Clamp01(elapsed / flashDuration);
                flash.intensity = flashIntensity * (1f - t);
                flash.enabled = t < 1f;
            }
        }
    }
}
