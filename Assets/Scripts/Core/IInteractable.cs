using UnityEngine;

namespace Allike.Core
{
    /// <summary>다가가서 E로 쓸 수 있는 것 (줍는 물건 등). Pickup 레이어의 트리거 콜라이더가 있어야 찾아진다.</summary>
    public interface IInteractable
    {
        /// <summary>화면에 띄울 안내. canUse가 false면 왜 못 쓰는지를 적는다 (예: 탄이 가득).</summary>
        string GetPrompt(GameObject user, out bool canUse);

        /// <summary>쓴다. 못 쓰는 상태면 아무 일도 하지 않고 false.</summary>
        bool TryInteract(GameObject user);
    }
}
