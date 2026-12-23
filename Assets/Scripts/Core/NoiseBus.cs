using System;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 세상에 난 소리(총·발·착지·폭발)를 좀비에게 전한다. 소리를 낸 쪽은 누가 듣는지 모르고, 듣는 쪽은 누가 냈는지 모른다.
    /// 귀로 듣는 소리(AudioSource)와는 따로다: 여기는 '좀비가 알아채는 거리'만 다룬다.
    /// </summary>
    public static class NoiseBus
    {
        /// <summary>소리가 난 자리와 들리는 거리 (m).</summary>
        public static event Action<Vector3, float> OnNoise;

        public static void Emit(Vector3 position, float radius)
        {
            if (radius > 0f) { OnNoise?.Invoke(position, radius); }
        }

        /// <summary>Enter Play Mode에서 도메인 리로드를 꺼 두면 static 이벤트가 남으므로 비운다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() => OnNoise = null;
    }
}
