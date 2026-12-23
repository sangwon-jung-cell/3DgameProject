using UnityEngine;

namespace Allike.Stage
{
    /// <summary>가장 빨리 탈출한 기록 (초). PlayerPrefs에 저장한다.</summary>
    public static class EscapeRecord
    {
        private const string BestTimeKey = "BestEscapeSeconds";
        private const int SecondsPerMinute = 60;

        public static bool HasBest => PlayerPrefs.HasKey(BestTimeKey);
        public static float Best => PlayerPrefs.GetFloat(BestTimeKey);

        /// <summary>탈출 시간을 견줘 더 빠르면 저장한다. 새 기록이면 true.</summary>
        public static bool Submit(float seconds)
        {
            if (HasBest && seconds >= Best) { return false; }

            PlayerPrefs.SetFloat(BestTimeKey, seconds);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>"4:07" 꼴.</summary>
        public static string Format(float seconds)
        {
            int whole = Mathf.FloorToInt(seconds);
            return $"{whole / SecondsPerMinute}:{whole % SecondsPerMinute:00}";
        }
    }
}
