using System.Collections.Generic;
using UnityEngine;

namespace Allike.Stage
{
    /// <summary>후보 자리 중에서 이번 판에 쓸 곳(좀비·줍는 물건)을 무작위로 고른다. 판마다 달라서 외울 수 없다.</summary>
    public static class SpotPicker
    {
        /// <summary>자리가 모자랄 때 간격을 이만큼씩 줄여 다시 고른다.</summary>
        private const float SpacingStep = 0.75f;
        private const float MinSpacing = 2f;

        /// <summary>
        /// count곳을 고른다. start에서 safeRadius 안은 쓰지 않고, 고른 자리끼리는 되도록 spacing 이상 떨어뜨린다.
        /// 후보가 모자라면 적게 돌려줄 수 있다.
        /// </summary>
        public static List<Vector3> Pick(IReadOnlyList<Vector3> candidates, int count, Vector3 start, float safeRadius, float spacing)
        {
            var open = new List<Vector3>();
            foreach (Vector3 candidate in candidates)
            {
                if (FlatDistance(candidate, start) >= safeRadius) { open.Add(candidate); }
            }

            Shuffle(open);

            var picked = new List<Vector3>();
            for (float gap = spacing; picked.Count < count && gap >= MinSpacing; gap *= SpacingStep)
            {
                for (int i = open.Count - 1; i >= 0 && picked.Count < count; i--)
                {
                    if (!IsFarFromAll(open[i], picked, gap)) { continue; }

                    picked.Add(open[i]);
                    open.RemoveAt(i);
                }
            }

            return picked;
        }

        private static bool IsFarFromAll(Vector3 point, List<Vector3> others, float distance)
        {
            foreach (Vector3 other in others)
            {
                if (FlatDistance(point, other) < distance) { return false; }
            }

            return true;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        private static void Shuffle(List<Vector3> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
