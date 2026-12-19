using System.Collections.Generic;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 소리 목록에서 하나를 무작위로 고른다. 둘 이상이면 바로 전에 고른 칸은 피해서 같은 소리가 연달아 나지 않는다.
    /// 총소리(PlayerGunAudio)·발소리(FootstepEmitter)·맞힌 소리(PlayerHitFeedback)가 같이 쓴다.
    /// </summary>
    public static class AudioClipPicker
    {
        /// <summary>목록에서 하나 고르고 lastIndex를 그 칸으로 바꾼다. 목록이 비었으면 null.</summary>
        public static AudioClip Pick(IReadOnlyList<AudioClip> clips, ref int lastIndex)
        {
            if (clips == null || clips.Count == 0) { return null; }

            int index = Random.Range(0, clips.Count);
            if (clips.Count > 1 && index == lastIndex)
            {
                // 다른 칸 중에서 고른다 (반복 없이 한 번에).
                index = (index + 1 + Random.Range(0, clips.Count - 1)) % clips.Count;
            }

            lastIndex = index;
            return clips[index];
        }
    }
}
