namespace Allike.Core
{
    /// <summary>이번 프레임에 낼 발소리.</summary>
    public enum FootstepEvent
    {
        None,
        Step,
        Land
    }

    /// <summary>
    /// 걸은 거리로 발걸음 시점을 정하는 일반 C# 클래스. 빨리 움직일수록 자주, 멈추면 소리가 없다.
    /// - 소리가 나는 빠르기로 땅 위를 움직이면 거리를 쌓고, 보폭만큼 쌓일 때마다 한 걸음(Step)
    /// - 멈추거나 조용히 걸으면 거리를 보폭의 절반으로 맞춰 둔다 → 다시 달리기 시작하면 반 걸음 만에 첫 소리
    /// - 공중에 떴다가 땅에 닿는 순간 한 번 착지(Land)
    /// </summary>
    public sealed class FootstepCadence
    {
        /// <summary>멈췄다 출발할 때 첫 걸음까지 남은 보폭 비율.</summary>
        private const float RestartStrideFraction = 0.5f;

        private float travelled;
        private bool wasGrounded = true;

        /// <summary>한 프레임 진행한다. audible = 소리가 날 만큼 빠른지 (조용히 걷기면 false).</summary>
        public FootstepEvent Tick(bool grounded, float groundSpeed, bool audible, float strideLength, float deltaTime)
        {
            if (!grounded)
            {
                wasGrounded = false;
                travelled = strideLength * RestartStrideFraction;
                return FootstepEvent.None;
            }

            if (!wasGrounded)
            {
                wasGrounded = true;
                travelled = strideLength * RestartStrideFraction;
                return FootstepEvent.Land;
            }

            if (!audible || strideLength <= 0f)
            {
                travelled = strideLength * RestartStrideFraction;
                return FootstepEvent.None;
            }

            travelled += groundSpeed * deltaTime;
            if (travelled < strideLength) { return FootstepEvent.None; }

            // 한 프레임이 길어도 소리는 한 번만 낸다 (남은 거리는 보폭 한 번 안으로).
            travelled %= strideLength;
            return FootstepEvent.Step;
        }
    }
}
