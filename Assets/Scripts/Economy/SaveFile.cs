using System;
using System.IO;
using UnityEngine;

namespace Allike.Economy
{
    /// <summary>
    /// 저장 파일 하나(Application.persistentDataPath/save.json)를 읽고 쓴다.
    /// 처음 Current를 읽을 때 파일에서 불러오고, Save()를 부를 때만 쓴다.
    /// 쓰기는 임시 파일에 먼저 쓴 뒤 바꿔 끼워서, 쓰는 도중 꺼져도 이전 저장이 깨지지 않게 한다.
    /// </summary>
    public static class SaveFile
    {
        private const string FileName = "save.json";
        private const string TempSuffix = ".tmp";
        private const string CorruptSuffix = ".corrupt";

        private static SaveData current;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>지금 저장 내용. 처음 읽을 때 파일에서 불러온다 (없으면 새로 시작).</summary>
        public static SaveData Current => current ??= Load();

        public static bool Exists => File.Exists(FilePath);

        /// <summary>지금 내용을 파일에 쓴다. 실패해도 게임은 계속된다 (에러 로그만).</summary>
        public static void Save()
        {
            string path = FilePath;
            string tempPath = path + TempSuffix;

            try
            {
                File.WriteAllText(tempPath, JsonUtility.ToJson(Current, true));

                if (File.Exists(path)) { File.Replace(tempPath, path, null); }
                else { File.Move(tempPath, path); }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{nameof(SaveFile)}] 저장 실패 ({path}): {exception.Message}");
            }
        }

        /// <summary>저장 파일을 지우고 처음 상태로 되돌린다. 테스트용 에디터 메뉴에서 쓴다.</summary>
        public static void DeleteAndReset()
        {
            try
            {
                if (File.Exists(FilePath)) { File.Delete(FilePath); }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{nameof(SaveFile)}] 저장 파일 삭제 실패 ({FilePath}): {exception.Message}");
            }

            current = new SaveData();
        }

        private static SaveData Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) { return new SaveData(); }

            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null) { throw new InvalidDataException("내용이 비어 있습니다."); }

                data.Sanitize();
                return data;
            }
            catch (Exception exception)
            {
                // 깨진 파일은 지우지 않고 옆에 남겨 둔다 (원인을 볼 수 있게). 다음 저장 때 새 파일이 생긴다.
                string corruptPath = path + CorruptSuffix;
                try { File.Copy(path, corruptPath, true); } catch (Exception) { /* 백업 실패는 무시 */ }

                Debug.LogWarning($"[{nameof(SaveFile)}] 저장 파일을 읽지 못해 새로 시작합니다. 원본은 {corruptPath}에 남김: {exception.Message}");
                return new SaveData();
            }
        }

        /// <summary>
        /// 이 프로젝트는 Play 들어갈 때 도메인을 다시 불러오지 않아(Enter Play Mode Options) static 값이 남는다.
        /// Play를 시작할 때마다 비워서 파일에서 다시 읽게 한다 (껐다 켠 것과 같게).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearCacheForPlaySession()
        {
            current = null;
        }
    }
}
