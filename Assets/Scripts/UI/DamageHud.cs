using Allike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 맞으면 화면 가장자리가 붉게 번쩍이고, 어느 쪽에서 맞았는지 가운데 둘레에 붉은 호로 알려 준다.
    /// HP가 낮으면 가장자리가 계속 붉게 맥박친다.
    /// </summary>
    [DisallowMultipleComponent]
    public class DamageHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("화면 가장자리의 붉은 그림")]
        [SerializeField] private Graphic vignette;

        [Tooltip("맞은 쪽을 가리키는 호. 가운데를 축으로 돌린다 (위 = 앞)")]
        [SerializeField] private Graphic direction;

        [Tooltip("번쩍임이 사라지는 시간 (초)")]
        [Min(0.05f)]
        [SerializeField] private float flashDuration = 0.7f;

        [Tooltip("방향 표시가 사라지는 시간 (초)")]
        [Min(0.05f)]
        [SerializeField] private float directionDuration = 1.3f;

        [Tooltip("HP가 이 비율 아래면 가장자리가 계속 붉다")]
        [Range(0f, 1f)]
        [SerializeField] private float lowHealth = 0.4f;

        private Health health;
        private Transform player;
        private float flash;
        private float directionRemaining;
        private Vector3 source;

        private void Awake()
        {
            GameObject found = GameObject.FindGameObjectWithTag(PlayerTag);
            player = found != null ? found.transform : null;
            health = found != null ? found.GetComponent<Health>() : null;
            if (health == null || vignette == null || direction == null)
            {
                Debug.LogError($"[{nameof(DamageHud)}] {name}: 플레이어 Health 또는 그림이 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            SetAlpha(vignette, 0f);
            SetAlpha(direction, 0f);
        }

        private void OnEnable()
        {
            if (health != null) { health.OnDamaged += HandleDamaged; }
        }

        private void OnDisable()
        {
            if (health != null) { health.OnDamaged -= HandleDamaged; }
        }

        private void HandleDamaged(float amount)
        {
            flash = 1f;
            Vector3? from = health.LastHit.Source;
            if (!from.HasValue) { return; }

            source = from.Value;
            directionRemaining = directionDuration;
        }

        private void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / flashDuration);
            float low = health.IsAlive ? Mathf.InverseLerp(lowHealth, 0f, health.NormalizedHealth) : 1f;
            float pulse = low * (0.55f + 0.2f * Mathf.Sin(Time.time * 6f));
            SetAlpha(vignette, Mathf.Max(flash * 0.6f, pulse));

            if (directionRemaining <= 0f) { return; }

            directionRemaining -= Time.deltaTime;
            Vector3 to = source - player.position;
            to.y = 0f;
            float angle = Vector3.SignedAngle(player.forward, to, Vector3.up);
            direction.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            SetAlpha(direction, Mathf.Clamp01(directionRemaining / directionDuration));
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
            graphic.enabled = alpha > 0.001f;
        }
    }
}
