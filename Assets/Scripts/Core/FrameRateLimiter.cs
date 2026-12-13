using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 게임이 시작될 때 프레임 상한을 건다. 씬에 오브젝트를 둘 필요 없이 자동으로 실행된다.
    /// 상한이 없으면 단순한 씬에서도 수십~수백 fps로 돌면서 노트북을 불필요하게 달군다.
    /// </summary>
    public static class FrameRateLimiter
    {
        /// <summary>
        /// 목표 프레임. 개발 기기(맥북 에어) 화면이 60Hz라 그 이상은 화면에 나오지 않는 낭비다.
        /// 발열이 계속 신경 쓰이면 30으로 낮춰도 된다 (대신 조작감이 눈에 띄게 둔해진다).
        /// </summary>
        public const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // 웹에선 브라우저가 화면 주사율에 맞춰 프레임을 준다 (-1 = 브라우저에 맡김). 숫자를 넣으면 오히려 끊긴다.
            Application.targetFrameRate = -1;
#else
            // 품질 설정의 VSync가 켜져 있으면 그쪽이 우선한다. 그 경우에도 화면 주사율로 제한되므로 문제없다.
            Application.targetFrameRate = TargetFrameRate;
#endif
        }
    }
}
