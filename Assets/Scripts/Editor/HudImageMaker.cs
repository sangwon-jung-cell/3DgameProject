using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Allike.EditorTools
{
    /// <summary>화면에 쓰는 그림(피격 가장자리·맞은 방향·조준경·총구 불꽃)을 코드로 그린다 (Assets/Textures/Hud).</summary>
    public static class HudImageMaker
    {
        public const string Folder = "Assets/Textures/Hud";

        [MenuItem("Allike/UI/Rebuild HUD Images")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);

            // 가장자리로 갈수록 진해지는 붉은 테두리 (얼룩을 조금 섞는다)
            Draw("Vignette", 512, 512, (x, y) =>
            {
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) * 0.55f + Mathf.Sqrt(x * x + y * y) * 0.45f;
                float blot = Mathf.PerlinNoise(x * 3f + 7f, y * 3f + 3f) * 0.22f;
                return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01((edge + blot - 0.62f) / 0.6f), 1.7f));
            });

            // 위쪽에만 있는 호
            Draw("HitDirection", 512, 512, (x, y) =>
            {
                float radius = Mathf.Sqrt(x * x + y * y), angle = Mathf.Abs(Mathf.Atan2(x, y)) * Mathf.Rad2Deg;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(radius - 0.86f) / 0.055f), arc = Mathf.Clamp01((26f - angle) / 14f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(ring * 2.2f) * arc);
            });

            // 조준경: 동그란 구멍 밖은 검정, 안에는 가는 십자선과 눈금
            Draw("Scope", 1024, 1024, (x, y) =>
            {
                const float Pixel = 2f / 1024f;
                float radius = Mathf.Sqrt(x * x + y * y), ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                float dark = Mathf.Clamp01((radius - 0.9f) / 0.035f);
                float shade = Mathf.Pow(Mathf.Clamp01((radius - 0.55f) / 0.4f), 2f) * 0.6f;
                bool thin = (ax < Pixel * 0.9f || ay < Pixel * 0.9f) && radius > 0.012f;
                bool thick = (ax < Pixel * 3.5f && ay > 0.42f) || (ay < Pixel * 3.5f && ax > 0.42f);
                bool tick = (ay < 0.016f && Mathf.Abs(Mathf.Repeat(ax + 0.05f, 0.1f) - 0.05f) < Pixel && ax < 0.42f && ax > 0.05f)
                    || (ax < 0.016f && y < 0f && Mathf.Abs(Mathf.Repeat(ay + 0.05f, 0.1f) - 0.05f) < Pixel && ay < 0.42f && ay > 0.05f);
                float line = thick ? 1f : thin || tick ? 0.85f : 0f;
                return new Color(0f, 0f, 0f, Mathf.Max(dark, Mathf.Max(shade, line)));
            });

            // 총구 불꽃: 들쭉날쭉한 별 모양
            Draw("MuzzleFlame", 128, 128, (x, y) =>
            {
                float radius = Mathf.Sqrt(x * x + y * y), angle = Mathf.Atan2(y, x);
                float spike = 0.34f + 0.3f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 2.5f + 0.4f)), 5f) + 0.13f * Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 4f)), 3f);
                float glow = Mathf.Clamp01(1f - radius / spike), core = Mathf.Clamp01(1f - radius / 0.24f);
                float level = Mathf.Clamp01(glow * 1.3f + core);
                return new Color(level, level * Mathf.Lerp(0.55f, 0.95f, core), level * Mathf.Lerp(0.16f, 0.75f, core), level);
            });

            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Folder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                importer.textureType = path.Contains("MuzzleFlame") ? TextureImporterType.Default : TextureImporterType.Sprite;
                if (importer.textureType == TextureImporterType.Sprite) { importer.spriteImportMode = SpriteImportMode.Single; }
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        /// <summary>x·y는 가운데가 0, 끝이 ±1.</summary>
        private static void Draw(string name, int width, int height, Func<float, float, Color> pixelAt)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) { pixels[y * width + x] = pixelAt((x + 0.5f) / width * 2f - 1f, (y + 0.5f) / height * 2f - 1f); }
            }

            texture.SetPixels(pixels);
            File.WriteAllBytes($"{Folder}/{name}.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
