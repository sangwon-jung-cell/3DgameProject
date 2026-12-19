using Allike.Combat;
using Allike.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 조준점 둘레의 X 표시 (히트마커). 내 공격이 적을 맞히면(PlayerHitFeedback.OnHitConfirmed) 잠깐 뜨고 옅어진다.
    /// 몸통 = 흰색, 머리 = 빨강, 처치 = 빨강·조금 크게·조금 오래. 강한 표시가 떠 있는 동안 약한 표시는 색을 덮지 않고 다시 튀기만 한다.
    /// 색·시간·크기는 HitFeedbackSettings (플레이어의 PlayerHitFeedback이 가진 것).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class HitMarkerHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("X를 이루는 선 4개")]
        [SerializeField] private Graphic[] lines;

        private PlayerHitFeedback feedback;
        private HitFeedbackSettings settings;
        private CanvasGroup group;

        private float elapsed;
        private float duration;
        private float baseScale = 1f;
        private int shownRank = -1;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        /// <summary>플레이어는 씬에 있어 UI 프리팹에 저장할 수 없으니 태그로 찾는다 (모든 Awake 뒤).</summary>
        private void Start()
        {
            GameObject player = GameObject.FindWithTag(PlayerTag);
            feedback = player != null ? player.GetComponent<PlayerHitFeedback>() : null;
            settings = feedback != null ? feedback.Settings : null;

            if (feedback == null || settings == null || lines == null || lines.Length == 0)
            {
                Debug.LogWarning($"[{nameof(HitMarkerHud)}] {name}: PlayerHitFeedback·설정·선이 없어 히트마커를 띄우지 않습니다.", this);
                enabled = false;
                return;
            }

            feedback.OnHitConfirmed += Show;
        }

        private void OnDestroy()
        {
            if (feedback != null) { feedback.OnHitConfirmed -= Show; }
        }

        private void Show(HitConfirm confirm)
        {
            int rank = confirm.Killed ? 2 : confirm.Headshot ? 1 : 0;
            bool stillShowing = shownRank >= 0 && elapsed < duration;

            // 더 강한 표시가 아직 떠 있으면 색·길이는 그대로 두고 다시 튀기만 한다.
            if (!stillShowing || rank >= shownRank)
            {
                shownRank = rank;
                duration = confirm.Killed ? settings.KillDuration : settings.HitDuration;
                baseScale = confirm.Killed ? settings.KillScale : 1f;

                Color color = confirm.Killed ? settings.KillColor : confirm.Headshot ? settings.HeadHitColor : settings.BodyHitColor;
                foreach (Graphic line in lines)
                {
                    if (line != null) { line.color = color; }
                }
            }

            elapsed = 0f;
            Apply();
        }

        private void Update()
        {
            if (shownRank < 0) { return; }

            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= duration)
            {
                shownRank = -1;
                group.alpha = 0f;
                return;
            }

            Apply();
        }

        /// <summary>처음엔 popScale배로 튀었다가 제 크기로, 뒤쪽 절반 동안 옅어진다.</summary>
        private void Apply()
        {
            float pop = Mathf.Clamp01(elapsed / settings.PopDuration);
            float scale = baseScale * Mathf.Lerp(settings.PopScale, 1f, 1f - (1f - pop) * (1f - pop));
            transform.localScale = new Vector3(scale, scale, 1f);

            float fadeStart = duration * 0.5f;
            group.alpha = elapsed <= fadeStart ? 1f : 1f - Mathf.InverseLerp(fadeStart, duration, elapsed);
        }
    }
}
