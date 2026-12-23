using System;
using System.IO;
using System.Linq;
using Allike.EditorTools.Mountain;
using UnityEditor;
using UnityEngine;

namespace Allike.EditorTools
{
    /// <summary>
    /// 좀비의 겉모습(메시·무늬·머티리얼)을 코드로 만들어 프리팹 셋에 입힌다.
    /// 몸 조각의 자리·크기·콜라이더는 건드리지 않는다 → 사격 판정과 움직임(EnemyBodyMotion)은 그대로다.
    /// </summary>
    public static class ZombieModelMaker
    {
        private const string MeshFolder = "Assets/Models/Zombie";
        private const string TextureFolder = "Assets/Textures/Zombie";
        private const string MaterialFolder = "Assets/Materials";
        private const int Size = 512;
        private const float Tau = Mathf.PI * 2f;

        // 머리는 정수리에서 목 아래까지 세로로 한 번에 그린다 (머리 가운데 기준 높이, m)
        private const float HeadTop = 0.15f, HeadLength = 0.47f;
        private const float EyeHeight = 0.018f, EyeAngle = 0.4f, MouthHeight = -0.07f;

        [MenuItem("Allike/Enemy/Rebuild Zombie Models")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(TextureFolder);
            BuildTextures();
            Material skin = Cloth("M_ZombieSkin", "Skin", new Color(0.82f, 0.82f, 0.82f), 0.32f), bruteSkin = Cloth("M_BruteSkin", "Skin", new Color(0.82f, 0.9f, 0.72f), 0.32f);
            Material head = Cloth("M_ZombieHead", "Head", new Color(0.88f, 0.88f, 0.88f), 0.32f), bruteHead = Cloth("M_BruteHead", "Head", new Color(0.82f, 0.9f, 0.72f), 0.32f);
            Material pants = Cloth("M_ZombiePants", "Cloth", new Color(0.26f, 0.21f, 0.18f), 0.08f);
            Dress("Grunt", 1f, head, skin, Cloth("M_ZombieShirt", "Cloth", new Color(0.3f, 0.34f, 0.4f), 0.08f), pants);
            Dress("Runner", 0.86f, head, skin, Cloth("M_RunnerShirt", "Cloth", new Color(0.46f, 0.13f, 0.11f), 0.08f), pants);
            Dress("Brute", 1.2f, bruteHead, bruteSkin, Cloth("M_BruteShirt", "Cloth", new Color(0.31f, 0.28f, 0.19f), 0.08f), pants);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- 프리팹

        private static void Dress(string kind, float bulk, Material head, Material skin, Material shirt, Material pants)
        {
            using var scope = new PrefabUtility.EditPrefabContentsScope($"Assets/Prefabs/Enemy_{kind}.prefab");
            Transform root = scope.prefabContentsRoot.transform, upper = root.Find("UpperBody");
            Put(upper.Find("Head"), t => Head(kind, bulk, t.localScale), head);
            Put(upper.Find("Body"), t => Torso(kind, bulk, t.localScale), shirt);
            Put(upper.Find("Arm_L"), t => Arm(kind, "L", -1f, bulk, t.localScale), skin, shirt);
            Put(upper.Find("Arm_R"), t => Arm(kind, "R", 1f, bulk, t.localScale), skin, shirt);
            Put(root.Find("Leg_L"), t => Leg(kind, "L", -1f, bulk, t.localScale), skin, pants);
            Put(root.Find("Leg_R"), t => Leg(kind, "R", 1f, bulk, t.localScale), skin, pants);
            Vector3 headAt = upper.Find("Head").localPosition;
            foreach (float side in new[] { -1f, 1f })
            {
                Transform eye = upper.Find(side < 0f ? "Eye_L" : "Eye_R");
                eye.localPosition = headAt + new Vector3(side * 0.037f, EyeHeight, 0.087f);
                eye.localScale = Vector3.one * 0.032f;

                // 팔은 어깨에 붙인다. 팔의 시작점은 가운데에서 뒤로 절반 길이.
                Transform arm = upper.Find(side < 0f ? "Arm_L" : "Arm_R");
                Vector3 shoulder = upper.Find("Body").localPosition + new Vector3(side * (0.176f * bulk + 0.012f), 0.262f, -0.012f);
                arm.localPosition = shoulder + arm.localRotation * (Vector3.forward * arm.localScale.z * 0.5f);
            }
        }

        private static void Put(Transform part, Func<Transform, Mesh> build, params Material[] materials)
        {
            part.GetComponent<MeshFilter>().sharedMesh = build(part);
            part.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }

        // ---------------------------------------------------------------- 메시 (m, 앞 = +z)

        private static string MeshPath(string kind, string part) => $"{MeshFolder}/Mesh_{kind}_{part}.asset";

        /// <summary>가로·앞뒤 반지름이 다른 고리의 모양 값. angle 0 = 앞.</summary>
        private static float Oval(float angle, float depth, float width)
        {
            float c = Mathf.Cos(angle) / depth, s = Mathf.Sin(angle) / width;
            return 1f / Mathf.Sqrt(c * c + s * s);
        }

        private static float Bump(float x, float center, float width) => Mathf.Exp(-(x - center) * (x - center) / (width * width));

        private static float Table(float x, params (float At, float Value)[] keys)
        {
            // keys는 큰 x부터
            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (x >= keys[i + 1].At) { return Mathf.Lerp(keys[i].Value, keys[i + 1].Value, Mathf.InverseLerp(keys[i].At, keys[i + 1].At, x)); }
            }

            return keys[keys.Length - 1].Value;
        }

        private static Mesh Head(string kind, float bulk, Vector3 scale)
        {
            const int Rings = 44;
            var mesh = new MeshBuilder();
            var path = Enumerable.Range(0, Rings).Select(i => new Vector3(0f, HeadTop - HeadLength * i / (Rings - 1f), 0f)).ToArray();
            float neck = 0.047f * Mathf.Lerp(1f, bulk, 0.8f);
            float RadiusAt(int i) => Table(path[i].y, (0.15f, 0.012f), (0.146f, 0.034f), (0.135f, 0.06f), (0.115f, 0.083f), (0.085f, 0.102f), (0.05f, 0.11f), (0f, 0.106f), (-0.05f, 0.095f), (-0.1f, 0.08f), (-0.125f, 0.064f), (-0.15f, neck), (-0.24f, neck), (-0.32f, neck * 1.35f));
            float ShapeAt(int i, float angle)
            {
                float y = path[i].y, side = Mathf.Abs(angle), face = Mathf.Clamp01((y + 0.15f) / 0.04f);
                float shape = Oval(angle, 1.06f, 0.84f);
                float dents = -0.3f * Bump(side, EyeAngle, 0.24f) * Bump(y, EyeHeight, 0.024f)      // 눈구멍
                    + 0.11f * Bump(side, 0f, 0.6f) * Bump(y, 0.055f, 0.016f)                          // 눈썹뼈
                    + 0.13f * Bump(side, 0f, 0.13f) * Bump(y, -0.012f, 0.026f)                        // 코
                    - 0.27f * Bump(side, 0f, 0.27f) * Bump(y, MouthHeight, 0.02f)                     // 벌어진 입
                    + 0.2f * Bump(side, 0f, 0.4f) * Bump(y, -0.112f, 0.02f)                           // 턱
                    + 0.1f * Bump(side, 0.85f, 0.3f) * Bump(y, -0.012f, 0.02f)                        // 광대
                    - 0.15f * Bump(side, 0.85f, 0.35f) * Bump(y, -0.06f, 0.026f)                      // 꺼진 볼
                    + 0.09f * Bump(side, 1.57f, 0.16f) * Bump(y, 0f, 0.03f);                          // 귀
                return shape * (1f + dents * face + (Noise3(angle, y * 14f, 3f) - 0.5f) * 0.05f);
            }

            mesh.Tube(path, RadiusAt, 40, null, ShapeAt, HeadLength);
            return MeshBuilder.SaveCombined(MeshPath(kind, "Head"), scale, mesh);
        }

        private static Mesh Torso(string kind, float bulk, Vector3 scale)
        {
            const int Rings = 26;
            const float Top = 0.36f, Hem = -0.44f;
            var mesh = new MeshBuilder();
            var path = Enumerable.Range(0, Rings).Select(i =>
            {
                float y = Mathf.Lerp(Top, Hem, i / (Rings - 1f));
                // 등이 굽어 가슴 위쪽이 뒤로 나오고 목은 앞으로 나온다.
                return new Vector3(0f, y, 0.03f * Bump(y, Top, 0.08f) - 0.028f * Bump(y, 0.2f, 0.14f));
            }).ToArray();
            float ShapeAt(int i, float angle)
            {
                float y = path[i].y;
                float depth = Table(y, (0.36f, 0.06f), (0.33f, 0.085f), (0.27f, 0.112f), (0.15f, 0.125f), (0.02f, 0.115f), (-0.12f, 0.1f), (-0.26f, 0.108f), (-0.44f, 0.128f));
                float width = Table(y, (0.36f, 0.062f), (0.33f, 0.13f), (0.27f, 0.195f), (0.15f, 0.2f), (0.02f, 0.178f), (-0.12f, 0.158f), (-0.26f, 0.166f), (-0.44f, 0.188f));
                float folds = (Mathf.Sin(angle * 9f + y * 11f + Noise3(angle, y * 5f, 1f) * 6f) * 0.5f + Noise3(angle, y * 9f, 7f) - 0.5f) * Mathf.Lerp(0.03f, 0.09f, Mathf.InverseLerp(0.1f, Hem, y));
                float belly = bulk > 1.1f ? 0.35f * Bump(angle, 0f, 1.1f) * Bump(y, -0.12f, 0.16f) : 0f;
                return Oval(angle, depth * bulk, width * bulk) * (1f + folds + belly);
            }

            mesh.Tube(path, _ => 1f, 32, null, ShapeAt, Top - Hem);

            // 밑단: 찢어진 천 조각이 들쭉날쭉 늘어진다.
            for (int k = 0; k < 15; k++)
            {
                float a = k / 15f * Tau, half = Tau / 15f * 0.62f, drop = 0.03f + 0.1f * Noise3(a, 2f, 5f);
                Vector3 At(float angle, float y, float grow) => new Vector3(Mathf.Sin(angle) * 0.188f * bulk * grow, y, Mathf.Cos(angle) * 0.128f * bulk * grow);
                Vector3[] corners = { At(a - half, Hem + 0.015f, 1.01f), At(a + half, Hem + 0.015f, 1.01f), At(a + half * 0.25f, Hem - drop, 1.07f) };
                Vector3 outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                mesh.Polygon(corners, outward, p => new Vector2(0.5f + a / Tau, 0.95f - (p.y - Hem)));
                mesh.Polygon(corners, -outward, p => new Vector2(0.5f + a / Tau, 0.95f - (p.y - Hem)));
            }

            return MeshBuilder.SaveCombined(MeshPath(kind, "Torso"), scale, mesh);
        }

        private static Mesh Arm(string kind, string name, float side, float bulk, Vector3 scale)
        {
            var skin = new MeshBuilder();
            var sleeve = new MeshBuilder();
            Vector3[] path =
            {
                new Vector3(0f, 0f, -0.31f), new Vector3(0f, -0.005f, -0.29f), new Vector3(0.004f * side, -0.02f, -0.2f), new Vector3(0.012f * side, -0.045f, -0.1f),
                new Vector3(0.02f * side, -0.066f, -0.02f), new Vector3(0.018f * side, -0.066f, 0.04f), new Vector3(0.008f * side, -0.052f, 0.13f), new Vector3(0f, -0.04f, 0.21f),
                new Vector3(0f, -0.036f, 0.25f), new Vector3(0f, -0.036f, 0.29f), new Vector3(0f, -0.04f, 0.33f), new Vector3(0f, -0.042f, 0.345f),
            };
            float[] radius = { 0.02f, 0.05f, 0.046f, 0.038f, 0.037f, 0.038f, 0.034f, 0.024f, 0.026f, 0.036f, 0.034f, 0.012f };
            float thick = Mathf.Lerp(1f, bulk, 1.2f);
            skin.Tube(path, i => radius[i] * thick, 12, null, (i, a) =>
            {
                float palm = Mathf.Clamp01((i - 7f) / 2f);
                return Mathf.Lerp(1f, Oval(a, 0.5f, 1.05f), palm) * (1f + (Noise3(a, i * 0.9f, side + 4f) - 0.5f) * 0.16f);
            }, 0.7f);

            for (int k = 0; k < 4; k++)
            {
                float x = (-0.026f + k * 0.0175f) * thick, length = 1f - Mathf.Abs(k - 1.4f) * 0.12f, curl = 0.7f + 0.5f * Noise3(k * 1.7f, side, 2f);
                Finger(skin, new Vector3(x, -0.04f, 0.328f), new Vector3(x * 1.15f, -0.046f, 0.37f), new Vector3(x * 1.3f, -0.046f - 0.022f * curl, 0.37f + 0.03f * length), new Vector3(x * 1.35f, -0.046f - 0.056f * curl, 0.378f + 0.034f * length), thick);
            }

            Finger(skin, new Vector3(-0.026f * side, -0.042f, 0.268f), new Vector3(-0.05f * side, -0.05f, 0.29f), new Vector3(-0.058f * side, -0.062f, 0.318f), new Vector3(-0.055f * side, -0.076f, 0.342f), thick * 1.1f);

            // 소매: 팔꿈치 위에서 뜯겨 있다.
            Vector3[] cloth = { path[0] + Vector3.back * 0.02f, path[1] + Vector3.back * 0.012f, path[2], Vector3.Lerp(path[2], path[3], 0.6f), Vector3.Lerp(path[3], path[4], side > 0f ? 0.1f : 0.6f) };
            float[] clothRadius = { 0.03f, 0.066f, 0.061f, 0.056f, 0.06f };
            sleeve.Tube(cloth, i => clothRadius[i] * thick, 14, null, (i, a) => 1f + (Noise3(a * 2f, i * 1.3f, side + 9f) - 0.5f) * (0.14f + 0.1f * i), 0.7f);
            return MeshBuilder.SaveCombined(MeshPath(kind, "Arm" + name), scale, skin, sleeve);
        }

        private static void Finger(MeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thick)
        {
            Vector3[] path = { a, b, c, d };
            float[] radius = { 0.0095f, 0.009f, 0.0078f, 0.0018f };
            mesh.Tube(path, i => radius[i] * thick, 6, null, null, 0.7f);
        }

        private static Mesh Leg(string kind, string name, float side, float bulk, Vector3 scale)
        {
            var skin = new MeshBuilder();
            var pants = new MeshBuilder();
            float hem = side > 0f ? -0.3f : -0.17f, thick = Mathf.Lerp(1f, bulk, 0.7f);
            Vector3 Center(float y) => new Vector3(0f, y, 0.022f * Bump(y, 0f, 0.14f) - 0.018f * Bump(y, -0.3f, 0.14f));

            const int Rings = 16;
            var path = Enumerable.Range(0, Rings).Select(i => Center(Mathf.Lerp(0.45f, hem, i / (Rings - 1f)))).ToArray();
            pants.Tube(path, i => thick * Table(path[i].y, (0.45f, 0.03f), (0.43f, 0.078f), (0.36f, 0.092f), (0.2f, 0.084f), (0.02f, 0.066f), (-0.1f, 0.062f), (-0.3f, 0.068f)), 16, null,
                (i, a) => 1f + (Mathf.Sin(a * 5f + path[i].y * 26f) * 0.35f + Noise3(a, path[i].y * 8f, side + 12f) - 0.5f) * (path[i].y < hem + 0.08f ? 0.16f : 0.08f), 0.8f);

            Vector3[] shin = { Center(hem + 0.06f), Center(-0.22f), Center(-0.3f), Center(-0.36f), new Vector3(0f, -0.395f, -0.012f) };
            float[] shinRadius = { 0.046f, 0.045f, 0.037f, 0.033f, 0.036f };
            skin.Tube(shin, i => shinRadius[i] * thick, 12, null, (i, a) => 1f + (Noise3(a, i * 1.1f, side + 20f) - 0.5f) * 0.14f, 0.7f);
            Vector3[] foot = { new Vector3(0f, -0.388f, -0.066f), new Vector3(0f, -0.386f, -0.045f), new Vector3(0f, -0.384f, 0.01f), new Vector3(0.006f * side, -0.394f, 0.08f), new Vector3(0.01f * side, -0.404f, 0.135f), new Vector3(0.01f * side, -0.408f, 0.158f) };
            float[] footRadius = { 0.012f, 0.036f, 0.042f, 0.041f, 0.036f, 0.01f };
            skin.Tube(foot, i => footRadius[i] * thick, 12, null, (i, a) => Oval(a, 0.72f - i * 0.05f, 1.02f), 0.7f);
            return MeshBuilder.SaveCombined(MeshPath(kind, "Leg" + name), scale, skin, pants);
        }

        // ---------------------------------------------------------------- 무늬

        private static void BuildTextures()
        {
            Color pale = Rgb(98, 106, 84), dark = Rgb(58, 60, 50), bruise = Rgb(70, 48, 60), sore = Rgb(74, 26, 20), vein = Rgb(40, 52, 52), black = Rgb(9, 6, 6), blood = Rgb(62, 9, 7);

            Color SkinAt(float u, float v, out float height)
            {
                float blotch = Fbm(u, v, 5, 1), fine = Fbm(u, v, 28, 2), deep = Fbm(u, v, 7, 3), line = Mathf.Abs(Fbm(u, v, 6, 4) - 0.5f);
                Color color = Color.Lerp(dark, pale, Step(0.25f, 0.75f, blotch) * 0.8f + fine * 0.3f);
                color = Color.Lerp(color, bruise, Step(0.56f, 0.72f, deep) * 0.75f);
                color = Color.Lerp(color, vein, Mathf.Clamp01(1f - line / 0.012f) * 0.55f);
                float wound = Step(0.66f, 0.72f, Fbm(u, v, 9, 5));
                color = Color.Lerp(color, sore, wound * 0.9f);
                height = blotch * 0.5f + fine * 0.4f - wound * 0.35f;
                return color;
            }

            Paint("Skin", 2.4f, SkinAt);

            Paint("Head", 2.4f, (float u, float v, out float height) =>
            {
                Color color = SkinAt(u, v, out height);
                float angle = (u - 0.5f) * Tau, side = Mathf.Abs(angle), y = HeadTop - v * HeadLength, ragged = (Fbm(u, v, 22, 8) - 0.5f);

                // 듬성듬성 남은 머리카락
                float hair = Step(0.44f, 0.56f, Fbm(u, v, 12, 6)) * Step(0.035f, 0.075f, y + (side > 1.3f ? 0.05f : 0f) + ragged * 0.04f);
                color = Color.Lerp(color, Rgb(20, 17, 15) * (0.7f + Fbm(u * 6f, v, 30, 7) * 0.8f), hair * 0.92f);

                float socket = Mathf.Exp(-(Mathf.Pow((side - EyeAngle) / 0.25f, 2f) + Mathf.Pow((y - EyeHeight) / 0.024f, 2f)));
                color = Color.Lerp(color, black, Mathf.Clamp01(socket * 1.7f));

                // 입: 검은 구멍 안쪽 위아래로 이빨
                float mx = angle / 0.34f, my = (y - MouthHeight + 0.004f * Mathf.Cos(angle * 7f)) / 0.021f, mouth = mx * mx + my * my + ragged * 0.35f;
                if (mouth < 1f)
                {
                    color = Color.Lerp(black, blood, 0.25f);
                    float gap = Mathf.Abs(Mathf.Repeat(angle * 13f, 1f) - 0.5f);
                    if (Mathf.Abs(my) > 0.38f + 0.2f * Noise3(Mathf.Floor(angle * 13f), my > 0f ? 1f : 2f, 1f) && gap < 0.4f && Mathf.Abs(mx) < 0.8f) { color = Rgb(112, 100, 70); }
                }
                else
                {
                    // 입가에서 턱·목으로 흘러내린 피
                    float run = Step(0.52f, 0.62f, Fbm(u * 3f, v * 0.22f, 14, 9)) * Mathf.Clamp01(1f - side / 0.55f) * Mathf.Clamp01((MouthHeight + 0.012f - y) / 0.02f);
                    float smear = Mathf.Clamp01(1.9f - mouth) * 0.8f;
                    color = Color.Lerp(color, blood, Mathf.Clamp01(run + smear) * 0.9f);
                }

                height -= socket * 0.4f;
                return color;
            });

            Paint("Cloth", 3f, (float u, float v, out float height) =>
            {
                float weave = Mathf.Sin(u * Tau * 80f) * Mathf.Sin(v * Tau * 80f) * 0.5f + 0.5f, fold = Fbm(u, v, 6, 11), dirt = Fbm(u, v, 9, 12);
                Color color = Color.white * (0.42f + 0.16f * fold + 0.03f * weave);
                color = Color.Lerp(color, new Color(0.17f, 0.13f, 0.09f), Step(0.45f, 0.75f, dirt) * 0.8f + Step(0.7f, 1f, v) * 0.35f);

                // 목 아래로 번진 피와 튄 자국
                float front = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.13f, 2f) - Mathf.Pow((v - 0.16f) / 0.2f, 2f));
                float stain = Step(0.55f, 0.66f, Fbm(u, v * 0.7f, 10, 13) * 0.62f + front * 0.52f);
                color = Color.Lerp(color, new Color(0.3f, 0.035f, 0.03f), stain * 0.92f);

                // 찢어진 곳
                float tear = Step(0.71f, 0.735f, Fbm(u, v * 1.6f, 11, 14));
                color = Color.Lerp(color, new Color(0.05f, 0.04f, 0.04f), tear);
                height = fold * 0.8f + weave * 0.012f - tear * 0.5f;
                color.a = 1f;
                return color;
            });
            AssetDatabase.Refresh();
            foreach (string name in new[] { "Skin", "Head", "Cloth" })
            {
                Import(name, false);
                Import(name + "_Normal", true);
            }
        }

        private delegate Color PixelAt(float u, float v, out float height);

        private static void Paint(string name, float relief, PixelAt pixelAt)
        {
            var colors = new Color[Size * Size];
            var heights = new float[Size * Size];
            for (int i = 0; i < colors.Length; i++) { colors[i] = pixelAt((i % Size + 0.5f) / Size, (i / Size + 0.5f) / Size, out heights[i]); }

            var normals = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = heights[y * Size + (x + 1) % Size] - heights[y * Size + (x + Size - 1) % Size], dy = heights[(y + 1) % Size * Size + x] - heights[(y + Size - 1) % Size * Size + x];
                    Vector3 n = new Vector3(-dx * relief * 4f, -dy * relief * 4f, 1f).normalized;
                    normals[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
            }

            WritePng(name, colors);
            WritePng(name + "_Normal", normals);
        }

        private static void WritePng(string name, Color[] colors)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            texture.SetPixels(colors);
            File.WriteAllBytes($"{TextureFolder}/{name}.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void Import(string name, bool normalMap)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{TextureFolder}/{name}.png");
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 2;
            importer.SaveAndReimport();
        }

        /// <summary>머티리얼을 만들거나 고친다. 있던 머티리얼은 파일을 그대로 써서 연결이 안 끊긴다.</summary>
        private static Material Cloth(string name, string texture, Color tint, float smoothness)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{texture}.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{texture}_Normal.png"));
            material.EnableKeyword("_NORMALMAP");
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>x가 from 아래면 0, to 위면 1, 그 사이는 부드럽게.</summary>
        private static float Step(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        /// <summary>가로로 한 바퀴 돌아도 이어지는 잡음 (0~1).</summary>
        private static float Noise3(float angle, float y, float seed) => Mathf.PerlinNoise(Mathf.Cos(angle) * 1.6f + seed * 13.7f + 50f, Mathf.Sin(angle) * 1.6f + y * 1.9f + 50f);

        /// <summary>네 겹 겹친 잡음 (0~1쯤). 가로세로 모두 이어진다.</summary>
        private static float Fbm(float u, float v, int cells, int seed)
        {
            float sum = 0f, weight = 0.5f;
            for (int i = 0; i < 4; i++, cells *= 2, weight *= 0.5f) { sum += Lattice(u * cells, v * cells, cells, seed + i * 57) * weight; }
            return sum / 0.9375f;
        }

        private static float Lattice(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, period, seed), Hash(x0 + 1, y0, period, seed), fx), Mathf.Lerp(Hash(x0, y0 + 1, period, seed), Hash(x0 + 1, y0 + 1, period, seed), fx), fy);
        }

        private static float Hash(int x, int y, int period, int seed)
        {
            unchecked
            {
                uint h = (uint)(((x % period + period) % period) * 374761393 + ((y % period + period) % period) * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
