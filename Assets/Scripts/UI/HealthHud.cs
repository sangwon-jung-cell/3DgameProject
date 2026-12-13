using Allike.Core;
using Allike.Stage;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// HP를 숫자 + 막대로 보여준다. 우상단 플레이어 HP와 위쪽 가운데 지킬 집 HP가 같은 스크립트를 쓴다 (source로 고름).
    /// Health의 이벤트에만 반응하므로 매 프레임 갱신하지 않는다.
    /// 막대는 채움 RectTransform의 오른쪽 앵커를 HP 비율만큼 줄여 표현한다 (스프라이트 없이 동작).
    /// </summary>
    [DisallowMultipleComponent]
    public class HealthHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        /// <summary>누구의 HP를 보여줄지. health를 비워 두면 이걸로 찾는다.</summary>
        public enum Source
        {
            /// <summary>Player 태그 오브젝트의 Health.</summary>
            Player,
            /// <summary>씬의 지킬 집(DefenseBase)의 Health. 집이 없는 씬이면 이 HUD를 숨긴다.</summary>
            House,
        }

        private static readonly Color HighColor = new Color(0.45f, 0.9f, 0.45f);
        private static readonly Color LowColor = new Color(1f, 0.78f, 0.25f);
        private static readonly Color CriticalColor = new Color(1f, 0.35f, 0.3f);
        private static readonly Color LabelColor = new Color(0.95f, 0.95f, 0.92f);

        [Tooltip("health를 비워 두면 누구의 HP를 찾아 보여줄지")]
        [SerializeField] private Source source = Source.Player;

        [Tooltip("숫자 앞 글자 (HP / HOUSE)")]
        [SerializeField] private string labelPrefix = "HP";

        [Tooltip("비워두면 Awake에서 source에 따라 찾는다 (플레이어 = Player 태그, 집 = 씬의 DefenseBase). 프리팹에는 씬 참조를 저장할 수 없어 보통 비워둔다")]
        [SerializeField] private Health health;

        [Tooltip("\"HP 현재 / 최대\" 숫자")]
        [SerializeField] private TMP_Text label;

        [Tooltip("HP 비율만큼 가로로 줄어드는 막대. 부모(배경) 안에서 왼쪽 기준으로 늘어나야 한다")]
        [SerializeField] private RectTransform barFill;

        [Tooltip("막대 색을 바꾸려면 연결한다. 비워도 길이는 줄어든다")]
        [SerializeField] private UnityEngine.UI.Graphic barFillGraphic;

        [Tooltip("HP 비율이 이 값 이하면 노란색")]
        [Range(0f, 1f)]
        [SerializeField] private float lowThreshold = 0.5f;

        [Tooltip("HP 비율이 이 값 이하면 빨간색")]
        [Range(0f, 1f)]
        [SerializeField] private float criticalThreshold = 0.25f;

        private void Awake()
        {
            if (health == null) { TryResolveHealth(); }

            // 집이 없는 씬이면 집 HP 칸은 그냥 숨긴다 (오류 아님).
            if (health == null && source == Source.House)
            {
                gameObject.SetActive(false);
                return;
            }

            if (health == null || label == null || barFill == null)
            {
                Debug.LogError($"[{nameof(HealthHud)}] {name}: {source} Health 또는 표시 요소가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            if (barFillGraphic == null) { barFillGraphic = barFill.GetComponent<UnityEngine.UI.Graphic>(); }
        }

        private void OnEnable()
        {
            if (health == null) { return; }

            health.OnDamaged += HandleDamaged;
            health.OnHealed += HandleDamaged;
            health.OnDied += Refresh;
        }

        private void OnDisable()
        {
            if (health == null) { return; }

            health.OnDamaged -= HandleDamaged;
            health.OnHealed -= HandleDamaged;
            health.OnDied -= Refresh;
        }

        /// <summary>
        /// Awake 순서는 보장되지 않아 플레이어 스탯(PlayerMover가 Health.Initialize)이 아직 반영 전일 수 있다.
        /// Start는 모든 Awake 이후에 돌기 때문에 여기서 처음 표시한다.
        /// </summary>
        private void Start()
        {
            Refresh();
        }

        /// <summary>맞거나 회복했을 때. 양은 쓰지 않고 지금 HP로 다시 그린다.</summary>
        private void HandleDamaged(float amount) => Refresh();

        private void Refresh()
        {
            float ratio = Mathf.Clamp01(health.NormalizedHealth);

            // 0.4 같은 소수 HP가 '0'으로 보여 살아 있는데 죽은 것처럼 보이지 않도록 올림한다.
            int current = Mathf.CeilToInt(health.CurrentHealth);
            int max = Mathf.CeilToInt(health.MaxHealth);

            label.text = $"{labelPrefix} {current} / {max}";

            Vector2 anchorMax = barFill.anchorMax;
            anchorMax.x = ratio;
            barFill.anchorMax = anchorMax;

            Color color = ratio <= criticalThreshold ? CriticalColor
                        : ratio <= lowThreshold ? LowColor
                        : HighColor;

            if (barFillGraphic != null) { barFillGraphic.color = color; }
            label.color = ratio <= criticalThreshold ? CriticalColor : LabelColor;
        }

        private void TryResolveHealth()
        {
            if (source == Source.House)
            {
                DefenseBase house = FindAnyObjectByType<DefenseBase>();
                if (house != null) { health = house.Health; }
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            if (player != null) { health = player.GetComponent<Health>(); }
        }

        private void OnValidate()
        {
            // 빨강 구간이 노랑 구간보다 넓으면 노랑이 보이지 않는다.
            criticalThreshold = Mathf.Min(criticalThreshold, lowThreshold);
        }
    }
}
