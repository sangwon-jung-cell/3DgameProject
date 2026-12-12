using System;
using UnityEngine;

namespace Allike.Combat
{
    /// <summary>어떤 동작(재장전 등)의 진행 중 정해진 지점에서 내는 소리 하나.</summary>
    [Serializable]
    public struct TimedSound
    {
        [Tooltip("낼 소리")]
        public AudioClip clip;

        [Tooltip("동작 시간의 몇 % 지점에서 낼지 (0 = 시작, 1 = 끝). 재장전 시간을 바꿔도 같은 비율로 따라간다")]
        [Range(0f, 1f)]
        public float at;
    }
}
