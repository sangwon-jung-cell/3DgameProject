using System.Collections.Generic;
using Allike.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 화면 위 가운데의 나침반 띠. 보는 방향이 가운데에 오고, 고개를 돌리면 방위 글자와 눈금이 옆으로 흐른다.
    /// 북쪽 = +Z. 출구 방향은 알려 주지 않는다 (표지판·지도판을 보고 스스로 찾는다).
    /// </summary>
    [DisallowMultipleComponent]
    public class CompassHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float FullTurn = 360f;
        private static readonly string[] Names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        [Tooltip("방위 글자 본보기 (꺼 둔 것). 시작할 때 8개로 복사한다")]
        [SerializeField] private TMP_Text letterTemplate;

        [Tooltip("눈금 본보기 (꺼 둔 것). 글자 사이마다 복사한다")]
        [SerializeField] private Image tickTemplate;

        [Tooltip("띠의 끝에서 끝까지가 몇 도인지")]
        [Range(60f, 300f)]
        [SerializeField] private float visibleAngle = 150f;

        [Tooltip("글자 사이 눈금 수")]
        [Range(0, 5)]
        [SerializeField] private int ticksBetween = 2;

        private readonly List<(RectTransform Item, Graphic Look, float Yaw, float Alpha)> marks = new List<(RectTransform, Graphic, float, float)>();
        private PlayerMover mover;
        private float pixelsPerDegree;

        private void Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            mover = player != null ? player.GetComponent<PlayerMover>() : null;
            if (mover == null || letterTemplate == null || tickTemplate == null)
            {
                Debug.LogError($"[{nameof(CompassHud)}] {name}: 플레이어 또는 글자·눈금 본보기가 없습니다.", this);
                enabled = false;
                return;
            }

            pixelsPerDegree = ((RectTransform)transform).rect.width / visibleAngle;
            float step = FullTurn / Names.Length;
            for (int i = 0; i < Names.Length; i++)
            {
                TMP_Text letter = Instantiate(letterTemplate, transform);
                letter.name = Names[i];
                letter.text = Names[i];
                bool isMain = Names[i].Length == 1;
                if (!isMain) { letter.fontSize *= 0.62f; }
                Add(letter, i * step, isMain ? 1f : 0.65f);
                for (int k = 1; k <= ticksBetween; k++) { Add(Instantiate(tickTemplate, transform), (i + k / (ticksBetween + 1f)) * step, 0.45f); }
            }

            letterTemplate.gameObject.SetActive(false);
            tickTemplate.gameObject.SetActive(false);
        }

        private void Add(Graphic graphic, float yaw, float alpha)
        {
            graphic.gameObject.SetActive(true);
            marks.Add((graphic.rectTransform, graphic, yaw, alpha));
        }

        private void LateUpdate()
        {
            float heading = mover.LookRotation.eulerAngles.y, half = visibleAngle * 0.5f;
            foreach ((RectTransform item, Graphic look, float yaw, float alpha) in marks)
            {
                float offset = Mathf.DeltaAngle(heading, yaw);
                bool visible = Mathf.Abs(offset) < half;
                if (look.enabled != visible) { look.enabled = visible; }
                if (!visible) { continue; }

                item.anchoredPosition = new Vector2(offset * pixelsPerDegree, item.anchoredPosition.y);

                // 띠의 양 끝으로 갈수록 흐려진다.
                Color color = look.color;
                color.a = alpha * Mathf.Clamp01((half - Mathf.Abs(offset)) / (half * 0.35f));
                look.color = color;
            }
        }
    }
}
