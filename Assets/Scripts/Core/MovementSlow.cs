using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 맞으면 잠깐 느려지는 감속 하나 (발로란트의 '태깅'). 일반 C# 클래스라 몬스터가 들고 매 프레임 Tick만 부른다.
    /// 맞은 순간 감속이 꽉 걸리고, 지속 시간 동안 부드러운 곡선(SmoothStep)으로 원래 속도로 돌아온다.
    /// 여러 발을 맞아도 쌓이지 않는다: 새 감속이 지금 남은 감속 이상이면 처음부터 다시 걸고, 약하면 무시한다.
    /// </summary>
    public sealed class MovementSlow
    {
        private float strength;
        private float duration;
        private float elapsed;

        /// <summary>지금 줄어든 비율 (0 = 그대로, 0.725 = 72.5% 느림).</summary>
        public float CurrentSlow
        {
            get
            {
                if (duration <= 0f || elapsed >= duration) { return 0f; }
                return Mathf.SmoothStep(strength, 0f, elapsed / duration);
            }
        }

        /// <summary>최고 속도에 곱할 값 (1 = 그대로).</summary>
        public float SpeedMultiplier => 1f - CurrentSlow;

        /// <summary>감속을 건다. slow = 줄이는 비율 (0~1), seconds = 원래 속도로 돌아오기까지 걸리는 시간.</summary>
        public void Apply(float slow, float seconds)
        {
            slow = Mathf.Clamp01(slow);
            if (slow <= 0f || seconds <= 0f) { return; }
            if (slow < CurrentSlow) { return; }

            strength = slow;
            duration = seconds;
            elapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (elapsed < duration) { elapsed += deltaTime; }
        }
    }
}
