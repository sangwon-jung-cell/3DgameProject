using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.EditorTools.Mountain
{
    /// <summary>꼭짓점을 모아 메시 하나로 만든다. 관(줄기·가지·뿌리)과 카드(잎)를 이어 붙일 수 있다.</summary>
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public int VertexCount => vertices.Count;

        /// <summary>
        /// 휜 관. 무늬의 가로 가운데(u 0.5)가 윗면으로 온다 → 이끼가 위에만 낀다.
        /// mossSpread가 1보다 작으면 무늬의 가운데(이끼)만 써서 둘레 전체가 이끼로 덮인다 (굵은 줄기 밑동).
        /// </summary>
        /// <param name="shape">(고리 번호, 각도) → 반지름에 곱할 값. 밑동의 울퉁불퉁한 모양용. 없으면 둥글다</param>
        public void Tube(IReadOnlyList<Vector3> path, System.Func<int, float> radius, int sides,
            System.Func<int, float> mossSpread = null, System.Func<int, float, float> shape = null, float metersPerTile = 2f)
        {
            int rings = path.Count;
            var grid = new Vector3[rings, sides + 1];
            var along = new float[rings];
            Vector3 lastSide = Vector3.right;

            for (int i = 0; i < rings; i++)
            {
                Vector3 tangent = (path[Mathf.Min(i + 1, rings - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i > 0) { along[i] = along[i - 1] + Vector3.Distance(path[i], path[i - 1]); }

                // 거의 곧게 선 줄기는 '위'가 없으니 앞 고리의 방향을 이어받는다 (꼬이지 않게).
                Vector3 side = Mathf.Abs(tangent.y) > 0.8f ? Vector3.ProjectOnPlane(lastSide, tangent) : Vector3.Cross(Vector3.up, tangent);
                side.Normalize();
                if (i > 0 && Mathf.Abs(tangent.y) <= 0.8f && Vector3.Dot(side, lastSide) < 0f && Mathf.Abs(tangent.y) > 0.6f) { side = -side; }
                lastSide = side;
                Vector3 top = Vector3.Cross(tangent, side);
                if (Mathf.Abs(tangent.y) <= 0.8f && top.y < 0f) { top = -top; }

                for (int j = 0; j <= sides; j++)
                {
                    float angle = (j / (float)sides * 2f - 1f) * Mathf.PI;
                    float r = radius(i) * (shape != null ? shape(i, angle) : 1f);
                    grid[i, j] = path[i] + (top * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * r;
                }
            }

            int start = vertices.Count;
            for (int i = 0; i < rings; i++)
            {
                float spread = mossSpread != null ? mossSpread(i) : 1f;
                for (int j = 0; j <= sides; j++)
                {
                    Vector3 around = grid[i, j == sides ? 1 : j + 1] - grid[i, j == 0 ? sides - 1 : j - 1];
                    Vector3 up = grid[Mathf.Min(i + 1, rings - 1), j] - grid[Mathf.Max(i - 1, 0), j];
                    Vector3 normal = Vector3.Cross(up, around).normalized;
                    if (Vector3.Dot(normal, grid[i, j] - path[i]) < 0f) { normal = -normal; }

                    vertices.Add(grid[i, j]);
                    normals.Add(normal);
                    uvs.Add(new Vector2(0.5f + (j / (float)sides - 0.5f) * spread, along[i] / metersPerTile));
                }
            }

            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a = start + i * (sides + 1) + j, b = a + 1, c = a + sides + 1, d = c + 1;
                    AddFacing(a, c, b);
                    AddFacing(b, c, d);
                }
            }
        }

        /// <summary>네모 카드. 법선은 호출하는 쪽이 정한다 (잎은 실제 면 방향이 아니라 빛을 고르게 받을 방향을 쓴다).</summary>
        public void Card(Vector3 center, Vector3 halfRight, Vector3 halfUp, System.Func<Vector3, Vector3> normalAt)
        {
            int start = vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1f : 1f, y = i < 2 ? -1f : 1f;
                Vector3 p = center + halfRight * x + halfUp * y;
                vertices.Add(p);
                normals.Add(normalAt(p));
                uvs.Add(new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f));
            }

            triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
        }

        /// <summary>가운데가 접힌 긴 잎 (고사리). 뿌리에서 끝으로 가는 길을 따라 휜다.</summary>
        public void Frond(IReadOnlyList<Vector3> path, float halfWidth, float fold)
        {
            int start = vertices.Count;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                Vector3 top = Vector3.Cross(tangent, side).normalized;
                Vector3 outward = new Vector3(path[i].x, 0f, path[i].z).normalized;
                for (int j = -1; j <= 1; j++)
                {
                    vertices.Add(path[i] + side * (j * halfWidth) - top * (Mathf.Abs(j) * fold));
                    normals.Add((top * 0.7f + outward * 0.5f + side * (j * 0.35f)).normalized);
                    uvs.Add(new Vector2(0.5f + j * 0.5f, i / (float)(path.Count - 1)));
                }
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int a = start + i * 3 + j;
                    triangles.AddRange(new[] { a, a + 3, a + 1, a + 1, a + 3, a + 4 });
                }
            }
        }

        /// <summary>상자 (판자·기둥). 무늬의 가로(나뭇결)가 상자의 가장 긴 쪽을 따라간다.</summary>
        /// <param name="place">상자 가운데의 자리와 회전</param>
        public void Box(Matrix4x4 place, Vector3 size, float metersPerTile = 1f)
        {
            Vector3 half = size * 0.5f;
            int longest = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            float shift = (vertices.Count * 0.137f) % 1f;
            for (int axis = 0; axis < 3; axis++)
            {
                int first = (axis + 1) % 3, second = (axis + 2) % 3;
                int along = second == longest ? second : first, across = along == first ? second : first;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int start = vertices.Count;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        Vector3 p = Vector3.zero, n = Vector3.zero;
                        p[axis] = half[axis] * sign;
                        n[axis] = sign;
                        p[along] = half[along] * (corner % 2 == 0 ? -1f : 1f);
                        p[across] = half[across] * (corner < 2 ? -1f : 1f);
                        vertices.Add(place.MultiplyPoint3x4(p));
                        normals.Add(place.MultiplyVector(n).normalized);
                        uvs.Add(new Vector2(p[along] / metersPerTile + shift, p[across] / metersPerTile + shift));
                    }

                    AddFacing(start, start + 1, start + 2);
                    AddFacing(start + 1, start + 3, start + 2);
                }
            }
        }

        /// <summary>꼭짓점을 직접 정한 평평한 다각형 (볼록). 천막·지붕 옆면·화살표 판처럼 네모가 아닌 면용.</summary>
        public void Polygon(IReadOnlyList<Vector3> corners, Vector3 normal, System.Func<Vector3, Vector2> uvAt)
        {
            int start = vertices.Count;
            foreach (Vector3 corner in corners)
            {
                vertices.Add(corner);
                normals.Add(normal);
                uvs.Add(uvAt(corner));
            }

            for (int i = 1; i < corners.Count - 1; i++) { AddFacing(start, start + i, start + i + 1); }
        }

        public void AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            vertices.Add(position);
            normals.Add(normal);
            uvs.Add(uv);
        }

        public void AddTriangle(int a, int b, int c) => AddFacing(a, b, c);

        /// <summary>법선 쪽에서 보이도록 도는 방향을 맞춰 삼각형을 넣는다.</summary>
        private void AddFacing(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            bool flip = Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f;
            triangles.Add(a);
            triangles.Add(flip ? c : b);
            triangles.Add(flip ? b : c);
        }

        /// <summary>메시 에셋으로 저장한다. 같은 이름이 있으면 내용만 바꿔 참조가 안 끊긴다.</summary>
        /// <param name="whiteColors">파티클 셰이더용. 색이 없는 메시를 검게 그리는 플랫폼이 있어 흰색을 넣는다</param>
        public Mesh Save(string path, bool tangents, bool whiteColors = false) => Write(path, Vector3.one, tangents, whiteColors, this);

        /// <summary>
        /// 여러 조각을 한 메시로 저장한다 (조각마다 머티리얼 하나).
        /// scale은 메시를 붙일 물체의 크기. 미터로 그린 모양이 그 물체에 붙었을 때 그대로 나오게 나눠 둔다.
        /// </summary>
        public static Mesh SaveCombined(string path, Vector3 scale, params MeshBuilder[] parts) => Write(path, scale, true, false, parts);

        private static Mesh Write(string path, Vector3 scale, bool tangents, bool whiteColors, params MeshBuilder[] parts)
        {
            // 있던 메시를 비우고 다시 채운다. CopySerialized로 덮으면 화면에는 옛 모양이 남는다.
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) { mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) }; }
            else { mesh.Clear(); }

            var allVertices = new List<Vector3>();
            var allNormals = new List<Vector3>();
            var allUvs = new List<Vector2>();
            foreach (MeshBuilder part in parts)
            {
                foreach (Vector3 v in part.vertices) { allVertices.Add(new Vector3(v.x / scale.x, v.y / scale.y, v.z / scale.z)); }
                foreach (Vector3 n in part.normals) { allNormals.Add(Vector3.Scale(n, scale).normalized); }
                allUvs.AddRange(part.uvs);
            }

            mesh.indexFormat = allVertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(allVertices);
            mesh.SetNormals(allNormals);
            mesh.SetUVs(0, allUvs);
            if (whiteColors)
            {
                var colors = new Color32[allVertices.Count];
                for (int i = 0; i < colors.Length; i++) { colors[i] = new Color32(255, 255, 255, 255); }
                mesh.colors32 = colors;
            }

            mesh.subMeshCount = parts.Length;
            int first = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                mesh.SetTriangles(parts[i].triangles, i, false, first);
                first += parts[i].vertices.Count;
            }

            if (tangents) { mesh.RecalculateTangents(); }
            mesh.RecalculateBounds();
            if (isNew) { AssetDatabase.CreateAsset(mesh, path); }
            else { EditorUtility.SetDirty(mesh); }
            return mesh;
        }
    }
}
