using System;
using System.Collections.Generic;

namespace Allike.Economy
{
    /// <summary>
    /// 게임을 껐다 켜도 남는 것. JsonUtility로 그대로 파일에 쓴다 (필드 이름이 곧 JSON 키라 바꾸면 기존 저장이 안 읽힌다).
    /// 스테이지 진행은 저장하지 않는다 → 켜면 항상 타이틀 → 1스테이지부터.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>지금 저장 형식 번호. 형식을 바꾸면 올리고 Load에서 옮겨 준다.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>확정된 동전. 스테이지를 깰 때만 늘어난다 (스테이지 안에서 주운 건 Wallet의 미확정 몫).</summary>
        public int coins;

        /// <summary>상점에서 산 총의 고정 ID 목록 (GunShop.TryBuy가 채운다). 시작 권총은 넣지 않는다.</summary>
        public List<string> ownedGunIds = new List<string>();

        /// <summary>1번 칸(주무기)에 장착한 총 ID. 비어 있으면 주무기 없음 (Loadout.Equip이 쓴다).</summary>
        public string primaryGunId = string.Empty;

        /// <summary>2번 칸(권총류)에 장착한 총 ID. 비어 있으면 시작 권총 (Loadout.Equip이 쓴다).</summary>
        public string secondaryGunId = string.Empty;

        /// <summary>파일이 손으로 고쳐졌거나 예전 형식이어도 이상한 값이 남지 않게 맞춘다.</summary>
        public void Sanitize()
        {
            if (coins < 0) { coins = 0; }
            if (ownedGunIds == null) { ownedGunIds = new List<string>(); }
            if (primaryGunId == null) { primaryGunId = string.Empty; }
            if (secondaryGunId == null) { secondaryGunId = string.Empty; }
            version = CurrentVersion;
        }
    }
}
