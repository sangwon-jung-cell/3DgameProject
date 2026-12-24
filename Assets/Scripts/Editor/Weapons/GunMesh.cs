using System;
using System.Collections.Generic;
using System.Linq;
using Allike.EditorTools.Mountain;
using UnityEngine;

namespace Allike.EditorTools.Weapons
{
    /// <summary>총 겉면의 재질. 머티리얼은 GunModelMaker가 정한다.</summary>
    internal enum GunSkin { Steel, Worn, Magazine, Polymer, Grip, Wood, Dark, Glass, Brass, Hull, Dot }

    /// <summary>
    /// 총 부품 하나의 메시. 윤곽을 두께만큼 밀어낸 덩어리(Side·Cross)와 돌려 깎은 덩어리(Lathe)를 쌓는다.
    /// 좌표는 총 기준: x 오른쪽, y 위, z 총구 쪽 (m).
    /// 모서리는 깎아서 닳은 쇠(Worn)로 칠한다. 모서리에 빛이 걸려야 상자가 아니라 쇳덩이로 보인다.
    /// </summary>
    internal sealed class GunMesh
    {
        /// <summary>면이 이보다 덜 꺾이면 이어진 곡면으로 본다 (cos).</summary>
        private const float SmoothDot = 0.8f;

        /// <summary>이보다 좁게 깎은 모서리는 닳아서 밝다 (m).</summary>
        private const float WornEdge = 0.0018f;

        private readonly SortedDictionary<GunSkin, MeshBuilder> parts = new SortedDictionary<GunSkin, MeshBuilder>();

        /// <summary>다음에 쌓을 덩어리를 옮기고 돌린다.</summary>
        public Matrix4x4 Place = Matrix4x4.identity;

        /// <summary>다음에 쌓을 덩어리를 휘거나 좁힌다 (개머리판·탄창).</summary>
        public Func<Vector3, Vector3> Warp;

        public GunSkin[] Skins => parts.Keys.ToArray();

        public Mesh Save(string path) => MeshBuilder.SaveCombined(path, Vector3.one, parts.Values.ToArray());

        /// <summary>옆모습 (z, y)을 좌우로 두껍게.</summary>
        /// <param name="bevel">좌우 모서리를 깎는 크기</param>
        /// <param name="rounding">1이면 비스듬히 깎고, 크면 그만큼 나눠 둥글린다</param>
        public void Side(GunSkin skin, Outline outline, float width, float bevel = 0.0012f, int rounding = 1, float x = 0f, GunSkin? edge = null)
            => Extrude(skin, edge ?? EdgeOf(skin, bevel), outline.Points(rounding > 1 ? bevel * 1.02f : 0f), x - width * 0.5f, x + width * 0.5f, bevel, rounding, Vector3.forward, Vector3.up, Vector3.right, false);

        /// <summary>앞에서 본 단면 (x, y)을 앞뒤로 길게.</summary>
        public void Cross(GunSkin skin, Outline outline, float z0, float z1, float bevel = 0.0012f, int rounding = 1, GunSkin? edge = null)
            => Extrude(skin, edge ?? EdgeOf(skin, bevel), outline.Points(rounding > 1 ? bevel * 1.02f : 0f), z0, z1, bevel, rounding, Vector3.right, Vector3.up, Vector3.forward, true);

        /// <summary>모서리를 깎은 상자.</summary>
        public void Box(GunSkin skin, Vector3 center, Vector3 size, float bevel = 0.0008f)
        {
            float b = Mathf.Min(bevel, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.3f);
            Cross(skin, Outline.Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, center.x + size.x * 0.5f, center.y + size.y * 0.5f, b), center.z - size.z * 0.5f, center.z + size.z * 0.5f, b);
        }

        /// <summary>돌려 깎은 모양. 윤곽은 뒤에서 앞으로 (축을 따라간 거리, 반지름). 반대로 되돌아오면 안쪽 벽(구멍)이 된다.</summary>
        public void Lathe(GunSkin skin, Vector3 origin, Vector3 axis, int sides, params (float At, float Radius)[] profile)
        {
            MeshBuilder mesh = Of(skin);
            axis.Normalize();
            Vector3 right = Vector3.Cross(Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up, axis).normalized, up = Vector3.Cross(axis, right);
            float tile = TileOf(skin);

            var slopes = new Vector2[profile.Length - 1];
            for (int i = 0; i < slopes.Length; i++) { slopes[i] = new Vector2(profile[i].Radius - profile[i + 1].Radius, profile[i + 1].At - profile[i].At).normalized; }

            float along = 0f;
            for (int i = 0; i < slopes.Length; i++)
            {
                float length = new Vector2(profile[i + 1].At - profile[i].At, profile[i + 1].Radius - profile[i].Radius).magnitude;
                if (length < 1e-6f) { continue; }

                Vector2 first = i > 0 && Vector2.Dot(slopes[i - 1], slopes[i]) > SmoothDot ? (slopes[i - 1] + slopes[i]).normalized : slopes[i];
                Vector2 last = i < slopes.Length - 1 && Vector2.Dot(slopes[i + 1], slopes[i]) > SmoothDot ? (slopes[i + 1] + slopes[i]).normalized : slopes[i];
                float around = Mathf.Max(1f, Mathf.Round(Mathf.PI * 2f * Mathf.Max(profile[i].Radius, profile[i + 1].Radius) / tile));
                int start = mesh.VertexCount;
                for (int end = 0; end < 2; end++)
                {
                    (float at, float radius) = profile[i + end];
                    Vector2 slope = end == 0 ? first : last;
                    for (int j = 0; j <= sides; j++)
                    {
                        float angle = j / (float)sides * Mathf.PI * 2f;
                        Vector3 outward = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                        Add(mesh, origin + axis * at + outward * radius, axis * slope.x + outward * slope.y, new Vector2((along + end * length) / tile, j / (float)sides * around));
                    }
                }

                for (int j = 0; j < sides; j++)
                {
                    int a = start + j, b = a + sides + 1;
                    if (profile[i].Radius > 1e-6f) { mesh.AddTriangle(a, a + 1, b); }
                    if (profile[i + 1].Radius > 1e-6f) { mesh.AddTriangle(a + 1, b + 1, b); }
                }

                along += length;
            }
        }

        /// <summary>z축을 따라가는 관 (총열). 앞 끝에 어두운 구멍을 낸다.</summary>
        public void Barrel(GunSkin skin, float y, float z0, float z1, float radius, float bore, int sides = 24)
        {
            const float Chamfer = 0.0012f;
            Lathe(skin, new Vector3(0f, y, 0f), Vector3.forward, sides, (z0, 0f), (z0, radius), (z1 - Chamfer, radius));
            Lathe(GunSkin.Worn, new Vector3(0f, y, 0f), Vector3.forward, sides, (z1 - Chamfer, radius), (z1, radius - Chamfer), (z1, bore));
            Lathe(GunSkin.Dark, new Vector3(0f, y, 0f), Vector3.forward, sides, (z1, bore), (z1 - 0.012f, bore), (z1 - 0.012f, 0f));
        }

        /// <summary>옆면의 핀·나사 머리. side는 -1이 왼쪽, 1이 오른쪽.</summary>
        public void Pin(float side, float x, float y, float z, float radius, bool slotted = false)
        {
            const float Height = 0.0006f;
            Lathe(GunSkin.Worn, new Vector3(side * x, y, z), Vector3.right * side, 14, (-0.001f, radius), (Height * 0.5f, radius), (Height, radius * 0.8f), (Height, 0f));
            if (slotted) { Box(GunSkin.Dark, new Vector3(side * (x + Height), y, z), new Vector3(0.0003f, radius * 0.35f, radius * 1.5f), 0f); }
        }

        /// <summary>옆면에 붙는 얇은 판. 옆모습 (z, y)과 튀어나온 높이.</summary>
        public void Plate(GunSkin skin, float side, float x, Outline outline, float height, float bevel = 0.0003f)
            => Side(skin, outline, height + 0.001f, Mathf.Min(bevel, height), 1, side * (x + (height - 0.001f) * 0.5f));

        /// <summary>미끄럼 방지 홈: 어두운 바닥 위에 비스듬한 줄을 세운다.</summary>
        public void Serrations(float side, float x, float z0, float y0, float y1, int count, float pitch, float lean)
        {
            float width = pitch * 0.52f, end = z0 + pitch * (count - 1) + width;
            Plate(GunSkin.Dark, side, x, new Outline().P(z0 - 0.001f, y0).P(end + 0.001f, y0).P(end + 0.001f + lean, y1).P(z0 - 0.001f + lean, y1), 0.0001f, 0f);
            for (int i = 0; i < count; i++)
            {
                float z = z0 + pitch * i;
                Plate(GunSkin.Steel, side, x, new Outline().P(z, y0).P(z + width, y0).P(z + width + lean, y1).P(z + lean, y1), 0.0007f, 0.0003f);
            }
        }

        /// <summary>조준기를 다는 톱니 레일. y는 밑면.</summary>
        public void Rail(GunSkin skin, float y, float z0, float z1, float pitch = 0.01f)
        {
            Cross(skin, Outline.Rect(-0.0078f, y, 0.0078f, y + 0.0045f), z0, z1, 0.0004f);
            for (float z = z0 + 0.001f; z + pitch * 0.5f < z1; z += pitch)
            {
                Cross(skin, Outline.Mirrored((0.0078f, y + 0.0028f, 0f), (0.0106f, y + 0.0055f, 0.0003f), (0.0078f, y + 0.0086f, 0.0003f)), z, z + pitch * 0.52f, 0.0004f);
            }
        }

        /// <summary>방아쇠울과 방아쇠.</summary>
        public void Trigger(GunSkin guard, float front, float back, float top, float drop, float width)
        {
            float length = front - back;
            Side(guard, Outline.Band(0.0036f, (front, top + 0.004f, 0f), (front - length * 0.03f, top - drop, length * 0.24f), (back + length * 0.12f, top - drop, length * 0.24f), (back, top + 0.004f, 0f)), width, 0.0009f);
            float at = back + length * 0.42f;
            Side(GunSkin.Dark, Outline.Band(0.0036f, (at + 0.001f, top + 0.004f, 0f), (at - 0.0035f, top - drop * 0.42f, 0.02f), (at + 0.004f, top - drop * 0.82f, 0f)), 0.0065f, 0.001f, 2);
        }

        /// <summary>쇠의 좁은 모서리만 닳은 색으로 칠한다. 크게 둥글린 곳까지 칠하면 은색 테를 두른 것처럼 보인다.</summary>
        private static GunSkin EdgeOf(GunSkin skin, float bevel) => bevel <= WornEdge && (skin == GunSkin.Steel || skin == GunSkin.Magazine) ? GunSkin.Worn : skin;

        /// <summary>무늬 한 장이 덮는 길이 (m).</summary>
        private static float TileOf(GunSkin skin) => skin == GunSkin.Wood ? 0.22f : skin == GunSkin.Grip ? 0.03f : skin == GunSkin.Polymer ? 0.06f : 0.16f;

        private MeshBuilder Of(GunSkin skin)
        {
            if (!parts.TryGetValue(skin, out MeshBuilder mesh)) { parts[skin] = mesh = new MeshBuilder(); }
            return mesh;
        }

        private void Add(MeshBuilder mesh, Vector3 position, Vector3 normal, Vector2 uv)
        {
            position = Place.MultiplyPoint3x4(position);
            mesh.AddVertex(Warp != null ? Warp(position) : position, Place.MultiplyVector(normal).normalized, uv);
        }

        private void Extrude(GunSkin skin, GunSkin edge, List<Vector2> ring, float from, float to, float bevel, int rounding, Vector3 axisA, Vector3 axisB, Vector3 axisW, bool grainAlongW)
        {
            int count = ring.Count;
            float tile = TileOf(skin);
            var outward = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 along = (ring[(i + 1) % count] - ring[i]).normalized;
                outward[i] = new Vector2(along.y, -along.x);
            }

            // 모서리를 깎을 때 꼭짓점이 안으로 들어갈 방향 (두 변에서 똑같이 멀어지게)
            var inward = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 a = outward[(i + count - 1) % count], b = outward[i];
                inward[i] = -(a + b) / Mathf.Max(0.35f, 1f + Vector2.Dot(a, b));
            }

            // 한쪽 면에서 반대쪽 면까지의 줄: 안으로 들어간 정도, 두께 방향 자리, 면이 기운 각도
            var rows = new List<(float Inset, float W, float Angle)>();
            if (bevel <= 0f) { rows.Add((0f, from, 0f)); rows.Add((0f, to, 0f)); }
            else
            {
                for (int k = rounding; k >= 0; k--) { Row(-1f, k); }
                for (int k = 0; k <= rounding; k++) { Row(1f, k); }

                void Row(float sign, int k)
                {
                    float angle = k / (float)rounding * Mathf.PI * 0.5f, depth = bevel * (1f - Mathf.Sin(angle));
                    rows.Add((bevel * (1f - Mathf.Cos(angle)), sign < 0f ? from + depth : to - depth, sign * angle));
                }
            }

            Vector2 At(int i, float inset) => ring[i % count] + inward[i % count] * inset;
            Vector3 Point(Vector2 p, float w) => axisA * p.x + axisB * p.y + axisW * w;

            // 무늬가 늘어나지 않게 둥근 모서리를 따라 잰 거리를 무늬 좌표로 쓴다.
            var crossed = new float[rows.Count];
            for (int r = 1; r < rows.Count; r++) { crossed[r] = crossed[r - 1] + new Vector2(rows[r].Inset - rows[r - 1].Inset, rows[r].W - rows[r - 1].W).magnitude; }

            float walked = 0f;
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                float length = Vector2.Distance(ring[i], ring[next]);
                Vector2 before = outward[(i + count - 1) % count], after = outward[next];
                Vector2 n0 = Vector2.Dot(before, outward[i]) > SmoothDot ? (before + outward[i]).normalized : outward[i];
                Vector2 n1 = Vector2.Dot(after, outward[i]) > SmoothDot ? (after + outward[i]).normalized : outward[i];
                for (int r = 0; r < rows.Count - 1; r++)
                {
                    bool isFlat = bevel <= 0f || r == rounding;
                    MeshBuilder mesh = Of(isFlat ? skin : edge);
                    int start = mesh.VertexCount;
                    for (int k = 0; k < 4; k++)
                    {
                        (float inset, float w, float angle) = rows[r + k / 2];
                        bool isEnd = k % 2 == 1;
                        Vector2 n = isEnd ? n1 : n0;
                        float around = (walked + (isEnd ? length : 0f)) / tile, across = (from + crossed[r + k / 2]) / tile;
                        Add(mesh, Point(At(isEnd ? next : i, inset), w), Point(n * Mathf.Cos(angle), Mathf.Sin(angle)), grainAlongW ? new Vector2(across, around) : new Vector2(around, across));
                    }

                    mesh.AddTriangle(start, start + 1, start + 2);
                    mesh.AddTriangle(start + 1, start + 3, start + 2);
                }

                walked += length;
            }

            var face = new List<Vector2>();
            for (int i = 0; i < count; i++) { face.Add(At(i, rows[0].Inset)); }
            List<int> triangles = Triangulate(face);
            MeshBuilder flat = Of(skin);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int start = flat.VertexCount;
                foreach (Vector2 p in face) { Add(flat, Point(p, sign < 0 ? from : to), axisW * sign, p / tile); }
                for (int i = 0; i < triangles.Count; i += 3) { flat.AddTriangle(start + triangles[i], start + triangles[i + 1], start + triangles[i + 2]); }
            }
        }

        /// <summary>반시계 방향 다각형을 삼각형으로 나눈다 (귀 자르기). 안으로 파인 모양도 된다.</summary>
        private static List<int> Triangulate(IReadOnlyList<Vector2> points)
        {
            var left = Enumerable.Range(0, points.Count).ToList();
            var triangles = new List<int>();
            while (left.Count > 2)
            {
                int best = -1;
                float bestShape = float.NegativeInfinity;
                for (int i = 0; i < left.Count; i++)
                {
                    int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                    Vector2 a = points[ia], b = points[ib], c = points[ic];
                    float area = Turn(a, b, c);
                    if (area < -1e-12f) { continue; }
                    if (left.Any(k => k != ia && k != ib && k != ic && Turn(a, b, points[k]) > 1e-12f && Turn(b, c, points[k]) > 1e-12f && Turn(c, a, points[k]) > 1e-12f)) { continue; }

                    // 가는 조각보다 통통한 조각을 먼저 잘라 낸다.
                    float longest = Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude));
                    float shape = area / Mathf.Max(longest, 1e-12f);
                    if (shape > bestShape) { bestShape = shape; best = i; }
                }

                if (best < 0) { best = 0; }
                triangles.Add(left[(best + left.Count - 1) % left.Count]);
                triangles.Add(left[best]);
                triangles.Add(left[(best + 1) % left.Count]);
                left.RemoveAt(best);
            }

            return triangles;
        }

        private static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
