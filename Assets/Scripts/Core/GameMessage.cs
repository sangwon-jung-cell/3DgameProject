using System;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 화면 아래쪽에 잠깐 띄우는 짧은 알림 (예: "NOT ENOUGH COINS", "MINE PLACED").
    /// 누가 보내든 UI(MessageHud)가 받아 보여준다. 보내는 쪽이 UI를 몰라도 되게 static 이벤트 하나로 둔다.
    /// 문구는 영어로 쓴다 — TMP 기본 폰트에 한글 글리프가 없다.
    /// </summary>
    public static class GameMessage
    {
        /// <summary>알림의 색 구분.</summary>
        public enum Tone
        {
            Info,
            Good,
            Warning
        }

        /// <summary>알림이 왔다. 인자는 문구와 색 구분.</summary>
        public static event Action<string, Tone> OnPosted;

        public static void Post(string text, Tone tone = Tone.Info)
        {
            if (string.IsNullOrEmpty(text)) { return; }
            OnPosted?.Invoke(text, tone);
        }

        /// <summary>Play를 시작할 때마다 지난 Play의 구독자를 비운다 (도메인 리로드를 끈 프로젝트).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            OnPosted = null;
        }
    }
}
