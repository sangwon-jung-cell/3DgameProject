using Allike.Economy;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 가진 동전 수를 보여준다. Wallet의 이벤트에만 반응하고, 늘어날 때 글자가 잠깐 커졌다 돌아온다.
    /// </summary>
    [DisallowMultipleComponent]
    public class CoinHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        [Tooltip("동전이 늘 때 글자가 커지는 배율")]
        [Min(1f)]
        [SerializeField] private float punchScale = 1.25f;

        [Tooltip("커진 글자가 원래 크기로 돌아오는 시간 (초)")]
        [Min(0.01f)]
        [SerializeField] private float punchDuration = 0.15f;

        private int shownCoins;
        private float punchRemaining;

        private void Awake()
        {
            if (label == null) { label = GetComponent<TMP_Text>(); }

            if (label == null)
            {
                Debug.LogError($"[{nameof(CoinHud)}] {name}: 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Wallet.OnCoinsChanged += HandleCoinsChanged;
        }

        private void Start()
        {
            shownCoins = Wallet.Coins;
            Refresh();
        }

        private void OnDisable()
        {
            Wallet.OnCoinsChanged -= HandleCoinsChanged;
            label.transform.localScale = Vector3.one;
        }

        /// <summary>숫자는 이벤트로만 바뀐다. Update는 커졌다 돌아오는 연출만 한다.</summary>
        private void Update()
        {
            if (punchRemaining <= 0f) { return; }

            punchRemaining = Mathf.Max(0f, punchRemaining - Time.deltaTime);
            float t = punchRemaining / punchDuration;
            label.transform.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, t);
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coins > shownCoins) { punchRemaining = punchDuration; }

            shownCoins = coins;
            Refresh();
        }

        private void Refresh()
        {
            // TMP 기본 폰트에 한글이 없어 영어로 표시한다.
            label.text = $"COINS {shownCoins}";
        }
    }
}
