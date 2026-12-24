using System.Collections.Generic;
using UnityEngine;

namespace Allike.EditorTools.Weapons
{
    /// <summary>총 부품의 윤곽 (닫힌 다각형, m). 꼭짓점마다 둥글리는 반지름을 줄 수 있다. 안으로 파인 모양도 된다.</summary>
    internal sealed class Outline
    {
        private const float DegreesPerStep = 15f;

        /// <summary>둥근 모서리를 이보다 잘게 나누지 않는다 (m). 작은 부품에 꼭짓점을 낭비하지 않게.</summary>
        private const float ShortestStep = 0.0008f;

        private readonly List<(Vector2 Point, float Radius)> corners = new List<(Vector2, float)>();

        /// <summary>꼭짓점 하나. radius만큼 둥글린다 (이웃 변보다 크면 되는 만큼만).</summary>
        public Outline P(float a, float b, float radius = 0f)
        {
            corners.Add((new Vector2(a, b), radius));
            return this;
        }

        public Outline P(Vector2 point, float radius = 0f) => P(point.x, point.y, radius);

        public static Outline Rect(float a0, float b0, float a1, float b1, float radius = 0f)
            => new Outline().P(a0, b0, radius).P(a1, b0, radius).P(a1, b1, radius).P(a0, b1, radius);

        /// <summary>좌우가 똑같은 단면. 오른쪽 절반만 아래에서 위로 준다.</summary>
        public static Outline Mirrored(params (float A, float B, float Radius)[] rightSide)
        {
            var outline = new Outline();
            foreach ((float a, float b, float radius) in rightSide) { outline.P(a, b, radius); }
            for (int i = rightSide.Length - 1; i >= 0; i--)
            {
                if (rightSide[i].A > 0f) { outline.P(-rightSide[i].A, rightSide[i].B, rightSide[i].Radius); }
            }

            return outline;
        }

        /// <summary>길을 따라가는 띠 (방아쇠울·방아쇠).</summary>
        public static Outline Band(float thickness, params (float A, float B, float Radius)[] path)
        {
            var open = new Outline();
            foreach ((float a, float b, float radius) in path) { open.P(a, b, radius); }
            List<Vector2> line = open.Expand(false);

            var band = new Outline();
            for (int side = 1; side >= -1; side -= 2)
            {
                for (int i = 0; i < line.Count; i++)
                {
                    int at = side > 0 ? i : line.Count - 1 - i;
                    Vector2 along = (line[Mathf.Min(at + 1, line.Count - 1)] - line[Mathf.Max(at - 1, 0)]).normalized;
                    band.P(line[at] + new Vector2(-along.y, along.x) * (side * thickness * 0.5f));
                }
            }

            return band;
        }

        /// <summary>둥글린 결과. 늘 반시계 방향이다.</summary>
        /// <param name="minConvexRadius">튀어나온 모서리는 적어도 이만큼 둥글린다. 옆면 모서리를 깎는 크기보다 작으면 안쪽 윤곽이 꼬인다</param>
        public List<Vector2> Points(float minConvexRadius = 0f)
        {
            float area = 0f;
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 p = corners[i].Point, q = corners[(i + 1) % corners.Count].Point;
                area += p.x * q.y - q.x * p.y;
            }

            if (area < 0f) { corners.Reverse(); }
            return Expand(true, minConvexRadius);
        }

        private List<Vector2> Expand(bool closed, float minConvexRadius = 0f)
        {
            var points = new List<Vector2>();
            int count = corners.Count;
            for (int i = 0; i < count; i++)
            {
                (Vector2 p, float radius) = corners[i];
                bool isEnd = !closed && (i == 0 || i == count - 1);
                Vector2 toLast = corners[(i + count - 1) % count].Point - p, toNext = corners[(i + 1) % count].Point - p;
                if (closed && toNext.x * toLast.y - toNext.y * toLast.x > 0f) { radius = Mathf.Max(radius, minConvexRadius); }
                if (isEnd || radius <= 0f) { points.Add(p); continue; }

                float half = Vector2.Angle(toLast, toNext) * 0.5f * Mathf.Deg2Rad;
                if (half > Mathf.PI * 0.49f || half < 0.02f) { points.Add(p); continue; }

                float reach = Mathf.Min(radius / Mathf.Tan(half), Mathf.Min(toLast.magnitude, toNext.magnitude) * 0.48f);
                Vector2 center = p + (toLast.normalized + toNext.normalized).normalized * (reach / Mathf.Cos(half));
                Vector2 from = p + toLast.normalized * reach - center, to = p + toNext.normalized * reach - center;
                float turn = Vector2.SignedAngle(from, to);
                float arc = Mathf.Abs(turn) * Mathf.Deg2Rad * from.magnitude;
                int steps = Mathf.Max(1, Mathf.Min(Mathf.CeilToInt(Mathf.Abs(turn) / DegreesPerStep), Mathf.CeilToInt(arc / ShortestStep)));
                for (int k = 0; k <= steps; k++)
                {
                    float angle = turn * k / steps * Mathf.Deg2Rad;
                    points.Add(center + new Vector2(from.x * Mathf.Cos(angle) - from.y * Mathf.Sin(angle), from.x * Mathf.Sin(angle) + from.y * Mathf.Cos(angle)));
                }
            }

            return points;
        }
    }
}
