using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Allike.EditorTools.Mountain
{
    /// <summary>산 맵의 무늬(나무껍질·이끼·바닥·잎·고사리·꽃·달빛)를 코드로 그려 PNG로 저장한다. 받는 파일이 없다.</summary>
    internal static class MountainTextures
    {
        public const string Folder = "Assets/Textures/Mountain";

        /// <summary>색 + 높이(노멀맵용) + 투명도를 담는 그림판.</summary>
        private sealed class Canvas
        {
            public readonly int Width, Height;
            public readonly Color[] Colors;
            public readonly float[] Heights;
            private readonly bool wrap;

            public Canvas(int width, int height, Color fill, bool wrap)
            {
                Width = width;
                Height = height;
                this.wrap = wrap;
                Colors = new Color[width * height];
                Heights = new float[width * height];
                for (int i = 0; i < Colors.Length; i++) { Colors[i] = fill; }
            }

            /// <summary>잎 하나를 찍는다. 양 끝이 뾰족하고 가운데 잎맥이 밝다. 단위는 픽셀, 각도는 라디안.</summary>
            public void Leaf(float centerX, float centerY, float halfLength, float halfWidth, float angle, Color color, float rise)
            {
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                int reach = Mathf.CeilToInt(halfLength + 1f);
                for (int oy = -reach; oy <= reach; oy++)
                {
                    for (int ox = -reach; ox <= reach; ox++)
                    {
                        float along = (ox * cos + oy * sin) / halfLength;
                        if (along < -1f || along > 1f) { continue; }

                        float across = -ox * sin + oy * cos;
                        float edge = halfWidth * Mathf.Pow(1f - along * along, 0.75f) * (1f - 0.25f * along);
                        float side = Mathf.Abs(across);
                        if (side > edge) { continue; }

                        int index = Index(Mathf.RoundToInt(centerX) + ox, Mathf.RoundToInt(centerY) + oy);
                        if (index < 0) { continue; }

                        float inner = edge > 0f ? 1f - side / edge : 1f;
                        float shade = 0.72f + 0.28f * inner + (side < halfWidth * 0.12f ? 0.18f : 0f) + (across > 0f ? 0.06f : 0f);
                        Colors[index] = new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
                        Heights[index] = rise * (0.4f + 0.6f * inner);
                    }
                }
            }

            /// <summary>가는 줄기. 시작에서 끝으로 가며 가늘어진다.</summary>
            public void Stem(Vector2 from, Vector2 to, float bend, float startRadius, float endRadius, Color color)
            {
                Vector2 normal = new Vector2(-(to - from).y, (to - from).x).normalized;
                int steps = Mathf.CeilToInt((to - from).magnitude * 1.5f);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Vector2 p = Vector2.Lerp(from, to, t) + normal * (Mathf.Sin(t * Mathf.PI) * bend);
                    float radius = Mathf.Lerp(startRadius, endRadius, t);
                    int reach = Mathf.CeilToInt(radius);
                    for (int oy = -reach; oy <= reach; oy++)
                    {
                        for (int ox = -reach; ox <= reach; ox++)
                        {
                            if (ox * ox + oy * oy > radius * radius) { continue; }

                            int index = Index(Mathf.RoundToInt(p.x) + ox, Mathf.RoundToInt(p.y) + oy);
                            if (index < 0) { continue; }

                            float shade = 0.8f + 0.3f * (ox + reach) / (2f * reach + 1f);
                            Colors[index] = new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
                        }
                    }
                }
            }

            /// <summary>보라색 다섯 꽃잎 꽃.</summary>
            public void Flower(float x, float y, float size, float spin, Color color)
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = spin + i * Mathf.PI * 2f / 5f;
                    Leaf(x + Mathf.Cos(angle) * size * 0.5f, y + Mathf.Sin(angle) * size * 0.5f, size * 0.55f, size * 0.34f, angle, color, 1f);
                }

                Leaf(x, y, size * 0.18f, size * 0.16f, 0f, new Color(0.95f, 0.85f, 0.65f), 1f);
            }

            private int Index(int x, int y)
            {
                if (wrap)
                {
                    x = ((x % Width) + Width) % Width;
                    y = ((y % Height) + Height) % Height;
                }
                else if (x < 0 || y < 0 || x >= Width || y >= Height) { return -1; }

                return y * Width + x;
            }
        }

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            Bark();
            MossRock("T_RockMoss", true);
            MossRock("T_RockGround", false);
            ForestFloor();
            MossGround();
            TrailDirt();
            LeafCluster("T_Leaves", 0);
            LeafCluster("T_LeavesFlower", 9);
            Fern();
            GrassTuft();
            MoonBeam();
            Planks();
            AssetDatabase.Refresh();
        }

        public static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

        /// <summary>
        /// 이끼 낀 나무껍질. 가로(u) 가운데가 이끼, 양 끝이 맨 껍질이고 좌우가 거울처럼 같다
        /// → 나뭇가지는 윗면이 가운데로 오게 감아서 위에만 이끼가 끼고, 이음매도 안 보인다.
        /// </summary>
        private static void Bark()
        {
            const int Size = 1024;
            var canvas = new Canvas(Size, Size, Color.black, true);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float mirrored = Mathf.Abs(x / (float)Size - 0.5f) * 2f;
                    float u = mirrored * 0.5f, v = y / (float)Size;

                    float warp = MapNoise.TileFbm(u, v, 6, 6, 3, 11) * 0.035f;
                    float ridge = 1f - Mathf.Abs(MapNoise.TileFbm(u + warp, v, 36, 5, 4, 21));
                    ridge = Mathf.Pow(Mathf.Clamp01(ridge), 3.5f);
                    float grain = MapNoise.TileFbm(u, v, 120, 24, 2, 33) * 0.5f + 0.5f;
                    float barkHeight = ridge * 0.75f + grain * 0.25f;
                    Color bark = Color.Lerp(new Color(0.075f, 0.055f, 0.042f), new Color(0.34f, 0.27f, 0.21f), barkHeight);

                    float patches = MapNoise.TileFbm(u, v, 7, 7, 5, 51);
                    float coverage = MapNoise.Smooth(-0.12f, 0.2f, patches * 1.5f + 0.42f - mirrored * 0.85f);
                    float fluff = MapNoise.TileFbm(u, v, 90, 90, 3, 71) * 0.5f + 0.5f;
                    float tone = MapNoise.TileFbm(u, v, 10, 10, 3, 91) * 0.5f + 0.5f;
                    Color moss = Color.Lerp(new Color(0.06f, 0.075f, 0.02f), Color.Lerp(new Color(0.24f, 0.25f, 0.08f), new Color(0.33f, 0.39f, 0.10f), tone), fluff);

                    int index = y * Size + x;
                    canvas.Colors[index] = Color.Lerp(bark, moss, coverage);
                    canvas.Heights[index] = Mathf.Lerp(barkHeight, 0.7f + fluff * 0.5f, coverage);
                }
            }

            Save(canvas, "T_BarkMoss", 5f, false, 1.65f);
        }

        /// <summary>낡은 판자. 나뭇결은 가로(u)를 따라가고 세로로 판자 네 장이 나뉜다.</summary>
        private static void Planks()
        {
            const int Size = 512, Boards = 4;
            var canvas = new Canvas(Size, Size, Color.black, true);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    int board = (int)(v * Boards);
                    float inside = v * Boards - board, gap = MapNoise.Smooth(0f, 0.045f, Mathf.Min(inside, 1f - inside));
                    float grain = MapNoise.TileFbm(u, v, 4, 70, 4, 301 + board) * 0.5f + 0.5f;
                    float stain = MapNoise.TileFbm(u, v, 3, 5, 4, 331) * 0.5f + 0.5f;
                    Color wood = Color.Lerp(new Color(0.11f, 0.085f, 0.062f), new Color(0.36f, 0.29f, 0.21f), grain * 0.75f + stain * 0.25f);
                    wood *= 0.8f + 0.35f * Mathf.Abs(Mathf.Sin(board * 2.3f + 0.7f));
                    float moss = MapNoise.Smooth(0.18f, 0.42f, MapNoise.TileFbm(u, v, 5, 5, 4, 361));
                    wood = Color.Lerp(wood, new Color(0.15f, 0.18f, 0.06f), moss * 0.55f);

                    int index = y * Size + x;
                    canvas.Colors[index] = wood * Mathf.Lerp(0.2f, 1f, gap);
                    canvas.Heights[index] = gap * (0.7f + grain * 0.3f);
                }
            }

            Save(canvas, "T_Planks", 3f, false, 1.3f);
        }

        /// <summary>출발점 지도판의 그림: 길·이름난 곳·출구·지금 있는 곳. 길 모양이 바뀌면 다시 그려진다.</summary>
        public static void TrailMapBoard(MountainLayout layout)
        {
            const int Width = 768, Height = 768, Margin = 54;
            var canvas = new Canvas(Width, Height, Color.black, false);
            float scale = (Width - Margin * 2f) / MountainLayout.Size;
            Vector2 Pixel(Vector2 world) => new Vector2(Margin + world.x * scale, Margin + world.y * scale);
            var ink = new Color(0.16f, 0.1f, 0.06f);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float u = x / (float)Width, v = y / (float)Height;
                    float stain = MapNoise.TileFbm(u, v, 5, 5, 5, 401) * 0.5f + 0.5f;
                    Color paper = Color.Lerp(new Color(0.5f, 0.42f, 0.28f), new Color(0.78f, 0.71f, 0.53f), stain);

                    // 등고선: 높이 6m마다 옅은 줄.
                    float wx = (x - Margin) / scale, wz = (y - Margin) / scale;
                    if (wx > 0f && wz > 0f && wx < MountainLayout.Size && wz < MountainLayout.Size)
                    {
                        float level = MountainLayout.MacroHeightAt(wx, wz) / 4f;
                        if (Mathf.Abs(level - Mathf.Round(level)) < 0.045f) { paper = Color.Lerp(paper, new Color(0.45f, 0.35f, 0.2f), 0.45f); }
                    }

                    bool frame = Mathf.Min(Mathf.Min(x, Width - 1 - x), Mathf.Min(y, Height - 1 - y)) is int edge && edge > 14 && edge < 20;
                    canvas.Colors[y * Width + x] = frame ? ink : paper;
                }
            }

            void Line(Vector2 from, Vector2 to, float radius, Color color) => canvas.Stem(from, to, 0f, radius, radius, color);
            void Text(string text, Vector2 center, float height, Color color, float weight)
            {
                foreach ((Vector2 a, Vector2 b) in StrokeFont.Lines(text, height)) { Line(center + a, center + b, weight, color); }
            }

            for (int t = 0; t < layout.Trails.Count; t++)
            {
                List<Vector2> points = layout.Trails[t].Points;
                for (int i = 0; i < points.Count - 1; i++)
                {
                    // 옛길은 점선.
                    if (t == MountainLayout.OldTrailIndex && i / 5 % 2 == 1) { continue; }
                    Line(Pixel(points[i]), Pixel(points[i + 1]), t == 0 ? 4.6f : 3f, ink);
                }
            }

            var red = new Color(0.62f, 0.1f, 0.06f);
            Vector2 here = Pixel(MountainLayout.Start), exit = Pixel(MountainLayout.Exit);
            canvas.Leaf(here.x, here.y, 13f, 13f, 0f, red, 0f);
            Text("YOU ARE HERE", here + new Vector2(0f, 30f), 20f, red, 1.7f);
            Line(exit + new Vector2(-12f, -12f), exit + new Vector2(12f, 12f), 3.4f, red);
            Line(exit + new Vector2(-12f, 12f), exit + new Vector2(12f, -12f), 3.4f, red);
            Text("EXIT", exit + new Vector2(-62f, 6f), 28f, red, 2.6f);
            Text("CAMPSITE", Pixel(MountainLayout.Camp) + new Vector2(66f, -6f), 19f, ink, 1.7f);
            Text("LOOKOUT", Pixel(MountainLayout.Lookout) + new Vector2(22f, 26f), 19f, ink, 1.7f);
            Text("RANGER HUT", Pixel(MountainLayout.Hut) + new Vector2(-24f, -26f), 19f, ink, 1.7f);
            Text("CAIRNS", Pixel(MountainLayout.Cairns) + new Vector2(66f, -2f), 19f, ink, 1.7f);
            Text("N", new Vector2(Width - 62f, 170f), 30f, ink, 2.6f);
            Line(new Vector2(Width - 62f, 90f), new Vector2(Width - 62f, 142f), 2.4f, ink);
            Line(new Vector2(Width - 62f, 142f), new Vector2(Width - 74f, 124f), 2.4f, ink);
            Line(new Vector2(Width - 62f, 142f), new Vector2(Width - 50f, 124f), 2.4f, ink);

            Directory.CreateDirectory(Folder);
            WritePng(canvas.Colors, Width, Height, "T_TrailMap");
            Import("T_TrailMap", false, false, false);
        }

        /// <summary>이끼 낀 바위. graded면 가로(u)가 0 = 아랫면(맨 바위), 1 = 윗면(이끼), 아니면 고르게 섞인 바닥용.</summary>
        private static void MossRock(string name, bool graded)
        {
            const int Size = 512;
            var canvas = new Canvas(Size, Size, Color.black, true);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float body = MapNoise.TileFbm(u, v, 6, 6, 5, 101) * 0.5f + 0.5f;
                    float crack = Mathf.Pow(1f - Mathf.Abs(MapNoise.TileFbm(u, v, 5, 5, 4, 121)), 9f);
                    Color rock = Color.Lerp(new Color(0.12f, 0.12f, 0.115f), new Color(0.36f, 0.35f, 0.32f), body) * (1f - crack * 0.6f);

                    float coverage = MapNoise.Smooth(-0.08f, 0.16f, MapNoise.TileFbm(u, v, 8, 8, 4, 141) + (graded ? (u - 0.62f) * 2.2f : -0.1f));
                    float fluff = MapNoise.TileFbm(u, v, 60, 60, 3, 161) * 0.5f + 0.5f;
                    Color moss = Color.Lerp(new Color(0.07f, 0.11f, 0.02f), new Color(0.34f, 0.42f, 0.09f), fluff);

                    int index = y * Size + x;
                    canvas.Colors[index] = Color.Lerp(rock, moss, coverage);
                    canvas.Heights[index] = Mathf.Lerp(body - crack * 0.5f, 0.6f + fluff * 0.4f, coverage);
                }
            }

            Save(canvas, name, 4f, false, 1.4f);
        }

        /// <summary>축축한 흙 위에 낙엽이 깔린 숲 바닥.</summary>
        private static void ForestFloor()
        {
            Canvas canvas = Soil(new Color(0.055f, 0.042f, 0.03f), new Color(0.17f, 0.13f, 0.09f), 201);
            var random = new System.Random(211);
            for (int i = 0; i < 900; i++)
            {
                float tone = Next(random, 0.45f, 1.1f);
                Color dry = Color.Lerp(new Color(0.24f, 0.15f, 0.08f), new Color(0.36f, 0.27f, 0.13f), Next(random, 0f, 1f)) * tone;
                canvas.Leaf(Next(random, 0f, 512f), Next(random, 0f, 512f), Next(random, 7f, 15f), Next(random, 3f, 6.5f),
                    Next(random, 0f, 6.28f), dry, Next(random, 0.6f, 1.2f));
            }

            Save(canvas, "T_ForestFloor", 2.5f, false, 1.9f);
        }

        /// <summary>폭신한 이끼 바닥.</summary>
        private static void MossGround()
        {
            const int Size = 512;
            var canvas = new Canvas(Size, Size, Color.black, true);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float clump = MapNoise.TileFbm(u, v, 9, 9, 3, 301) * 0.5f + 0.5f;
                    float fluff = MapNoise.TileFbm(u, v, 64, 64, 3, 321) * 0.5f + 0.5f;
                    int index = y * Size + x;
                    canvas.Colors[index] = Color.Lerp(new Color(0.05f, 0.06f, 0.02f), new Color(0.24f, 0.28f, 0.08f), clump * 0.55f + fluff * 0.45f);
                    canvas.Heights[index] = clump * 0.9f + fluff * 0.5f;
                }
            }

            var random = new System.Random(331);
            for (int i = 0; i < 70; i++)
            {
                canvas.Leaf(Next(random, 0f, 512f), Next(random, 0f, 512f), Next(random, 6f, 11f), Next(random, 3f, 5f),
                    Next(random, 0f, 6.28f), new Color(0.27f, 0.18f, 0.09f), 1.3f);
            }

            Save(canvas, "T_MossGround", 3f, false, 1.6f);
        }

        /// <summary>밟혀 다져진 흙길. 잔돌과 낙엽이 조금 있다.</summary>
        private static void TrailDirt()
        {
            Canvas canvas = Soil(new Color(0.085f, 0.06f, 0.042f), new Color(0.25f, 0.185f, 0.13f), 401);
            var random = new System.Random(411);
            for (int i = 0; i < 150; i++)
            {
                float size = Next(random, 2.5f, 7f);
                Color stone = Color.Lerp(new Color(0.18f, 0.16f, 0.14f), new Color(0.33f, 0.3f, 0.26f), Next(random, 0f, 1f));
                canvas.Leaf(Next(random, 0f, 512f), Next(random, 0f, 512f), size, size * 0.8f, Next(random, 0f, 6.28f), stone, 1.5f);
            }

            for (int i = 0; i < 90; i++)
            {
                canvas.Leaf(Next(random, 0f, 512f), Next(random, 0f, 512f), Next(random, 6f, 12f), Next(random, 3f, 5f),
                    Next(random, 0f, 6.28f), new Color(0.25f, 0.16f, 0.08f), 1f);
            }

            Save(canvas, "T_TrailDirt", 2.5f, false, 2f);
        }

        /// <summary>나뭇가지 끝의 잎 뭉치. flowerGroups가 있으면 보라색 꽃송이가 섞인다.</summary>
        private static void LeafCluster(string name, int flowerGroups)
        {
            const int Size = 512;
            var canvas = new Canvas(Size, Size, new Color(0.06f, 0.09f, 0.03f, 0f), false);
            var random = new System.Random(501 + flowerGroups);
            var center = new Vector2(Size * 0.5f, Size * 0.5f);

            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 9f + Next(random, -0.3f, 0.3f);
                Vector2 tip = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Next(random, 150f, 215f);
                canvas.Stem(center, tip, Next(random, -22f, 22f), 4f, 1.4f, new Color(0.13f, 0.1f, 0.07f));
            }

            const int LeafCount = 120;
            for (int i = 0; i < LeafCount; i++)
            {
                float angle = Next(random, 0f, Mathf.PI * 2f);
                float distance = Mathf.Sqrt(Next(random, 0.02f, 1f)) * 205f;
                float brightness = Mathf.Lerp(0.55f, 1.15f, i / (float)LeafCount) * Next(random, 0.85f, 1.15f);
                Color green = Color.Lerp(new Color(0.10f, 0.19f, 0.05f), new Color(0.24f, 0.36f, 0.09f), Next(random, 0f, 1f)) * brightness;
                canvas.Leaf(center.x + Mathf.Cos(angle) * distance, center.y + Mathf.Sin(angle) * distance,
                    Next(random, 24f, 40f), Next(random, 8f, 13f), angle + Next(random, -0.8f, 0.8f), green, 1f);
            }

            for (int g = 0; g < flowerGroups; g++)
            {
                float angle = Next(random, 0f, Mathf.PI * 2f);
                float distance = Next(random, 60f, 185f);
                for (int i = 0; i < 7; i++)
                {
                    Color purple = Color.Lerp(new Color(0.36f, 0.22f, 0.66f), new Color(0.62f, 0.46f, 0.9f), Next(random, 0f, 1f));
                    canvas.Flower(center.x + Mathf.Cos(angle) * distance + Next(random, -26f, 26f),
                        center.y + Mathf.Sin(angle) * distance + Next(random, -26f, 26f), Next(random, 13f, 19f), Next(random, 0f, 6f), purple);
                }
            }

            Save(canvas, name, 0f, true, 1.45f);
        }

        /// <summary>고사리 잎 한 줄기. 아래(v 0)가 뿌리 쪽이고 위로 갈수록 좁아진다.</summary>
        private static void Fern()
        {
            const int Width = 256, Height = 512;
            var canvas = new Canvas(Width, Height, new Color(0.07f, 0.12f, 0.03f, 0f), false);
            var random = new System.Random(601);
            const int PairCount = 25;
            for (int i = 0; i < PairCount; i++)
            {
                float t = i / (float)(PairCount - 1);
                float y = Mathf.Lerp(46f, 496f, t);
                float length = 118f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.2f, 0.985f, Mathf.Pow(t, 0.8f))), 0.8f);
                float lift = Mathf.Lerp(0.25f, 0.75f, t);
                Color green = Color.Lerp(new Color(0.14f, 0.26f, 0.06f), new Color(0.30f, 0.44f, 0.11f), t) * Next(random, 0.88f, 1.1f);

                for (int side = -1; side <= 1; side += 2)
                {
                    float angle = side > 0 ? lift : Mathf.PI - lift;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    int leaflets = Mathf.Max(2, Mathf.RoundToInt(length / 8f));
                    for (int j = 1; j <= leaflets; j++)
                    {
                        float s = j / (float)leaflets;
                        Vector2 p = new Vector2(Width * 0.5f, y) + direction * (length * s);
                        float size = Mathf.Lerp(9.5f, 3.5f, s);
                        canvas.Leaf(p.x, p.y, size, size * 0.42f, angle + 0.75f, green, 1f);
                        canvas.Leaf(p.x, p.y, size, size * 0.42f, angle - 0.75f, green * 0.92f, 1f);
                    }

                    canvas.Stem(new Vector2(Width * 0.5f, y), new Vector2(Width * 0.5f, y) + direction * length, 0f, 1.6f, 1f, green * 0.8f);
                }
            }

            canvas.Stem(new Vector2(Width * 0.5f, 0f), new Vector2(Width * 0.5f, 500f), 0f, 3.4f, 1.2f, new Color(0.2f, 0.23f, 0.08f));
            Save(canvas, "T_Fern", 0f, true, 1.35f);
        }

        private static void GrassTuft()
        {
            const int Size = 256;
            var canvas = new Canvas(Size, Size, new Color(0.07f, 0.11f, 0.03f, 0f), false);
            var random = new System.Random(701);
            for (int i = 0; i < 34; i++)
            {
                float root = Size * 0.5f + Next(random, -42f, 42f);
                var tip = new Vector2(root + Next(random, -78f, 78f), Next(random, 110f, 244f));
                Color green = Color.Lerp(new Color(0.12f, 0.2f, 0.05f), new Color(0.30f, 0.40f, 0.11f), Next(random, 0f, 1f));
                canvas.Stem(new Vector2(root, 0f), tip, Next(random, -14f, 14f), 3.6f, 1f, green);
            }

            for (int i = 0; i < 5; i++)
            {
                canvas.Flower(Size * 0.5f + Next(random, -70f, 70f), Next(random, 130f, 225f), Next(random, 11f, 15f), Next(random, 0f, 6f),
                    Color.Lerp(new Color(0.38f, 0.24f, 0.68f), new Color(0.6f, 0.45f, 0.9f), Next(random, 0f, 1f)));
            }

            Save(canvas, "T_GrassTuft", 0f, true, 1.35f);
        }

        /// <summary>달빛 줄기. 가운데가 밝고 옆과 위아래로 사라진다.</summary>
        private static void MoonBeam()
        {
            const int Width = 128, Height = 256;
            var canvas = new Canvas(Width, Height, Color.clear, false);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float u = x / (float)(Width - 1), v = y / (float)(Height - 1);
                    float side = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2.2f);
                    float streak = 0.8f + 0.2f * MapNoise.TileFbm(u, v, 5, 1, 2, 801);
                    float ends = MapNoise.Smooth(0f, 0.22f, v) * MapNoise.Smooth(1f, 0.55f, v);
                    canvas.Colors[y * Width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(side * streak * ends));
                }
            }

            Save(canvas, "T_MoonBeam", 0f, true, 1f, false);
        }

        private static Canvas Soil(Color dark, Color light, int seed)
        {
            const int Size = 512;
            var canvas = new Canvas(Size, Size, Color.black, true);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float lump = MapNoise.TileFbm(u, v, 7, 7, 5, seed) * 0.5f + 0.5f;
                    float grain = MapNoise.TileFbm(u, v, 80, 80, 2, seed + 7) * 0.5f + 0.5f;
                    int index = y * Size + x;
                    canvas.Colors[index] = Color.Lerp(dark, light, lump * 0.65f + grain * 0.35f);
                    canvas.Heights[index] = lump * 0.8f + grain * 0.2f;
                }
            }

            return canvas;
        }

        private static float Next(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        /// <summary>색(brightness배)을 PNG로 저장하고, normalStrength가 있으면 높이로 노멀맵(이름_N)도 만든다.</summary>
        private static void Save(Canvas canvas, string name, float normalStrength, bool transparent, float brightness, bool cutout = true)
        {
            for (int i = 0; i < canvas.Colors.Length; i++)
            {
                Color c = canvas.Colors[i];
                canvas.Colors[i] = new Color(Mathf.Min(1f, c.r * brightness), Mathf.Min(1f, c.g * brightness), Mathf.Min(1f, c.b * brightness), c.a);
            }

            WritePng(canvas.Colors, canvas.Width, canvas.Height, name);
            Import(name, false, transparent, cutout);
            if (normalStrength <= 0f) { return; }

            var normals = new Color[canvas.Colors.Length];
            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < canvas.Width; x++)
                {
                    float left = canvas.Heights[y * canvas.Width + (x + canvas.Width - 1) % canvas.Width];
                    float right = canvas.Heights[y * canvas.Width + (x + 1) % canvas.Width];
                    float down = canvas.Heights[(y + canvas.Height - 1) % canvas.Height * canvas.Width + x];
                    float up = canvas.Heights[(y + 1) % canvas.Height * canvas.Width + x];
                    Vector3 n = new Vector3((left - right) * normalStrength, (down - up) * normalStrength, 1f).normalized;
                    normals[y * canvas.Width + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            WritePng(normals, canvas.Width, canvas.Height, name + "_N");
            Import(name + "_N", true, false, false);
        }

        private static void WritePng(Color[] colors, int width, int height, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(colors);
            File.WriteAllBytes($"{Folder}/{name}.png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static void Import(string name, bool normalMap, bool transparent, bool cutout)
        {
            string path = $"{Folder}/{name}.png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.alphaIsTransparency = transparent;
            importer.wrapMode = transparent ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            // 멀어질 때 잎이 사라지지 않게 밉맵마다 잎이 차지하는 넓이를 지킨다.
            importer.mipMapsPreserveCoverage = transparent && cutout;
            importer.alphaTestReferenceValue = MountainMaterials.LeafCutoff;
            importer.anisoLevel = transparent ? 1 : 4;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}
