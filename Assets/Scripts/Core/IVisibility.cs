using UnityEngine;

namespace Allike.Core
{
    /// <summary>좀비가 쫓는 대상이 얼마나 눈에 띄는지. 플레이어는 손전등이 정한다.</summary>
    public interface IVisibility
    {
        /// <summary>발견 거리에 곱하는 값 (1 = 그대로, 불을 끄면 작아진다).</summary>
        float VisibilityMultiplier { get; }

        /// <summary>이 자리를 불빛으로 비추고 있는지 (벽에 가리는지는 보지 않는다).</summary>
        bool IsShiningOn(Vector3 position);
    }
}
