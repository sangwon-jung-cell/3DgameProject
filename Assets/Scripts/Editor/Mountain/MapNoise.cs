using UnityEngine;

namespace Allike.EditorTools.Mountain
{
    /// <summary>맵 생성용 노이즈. 주기가 있어 타일 무늬의 이음매가 안 보이고, 같은 seed면 늘 같은 값이 나온다.</summary>
    internal static class MapNoise
    {
        /// <summary>주기(periodX, periodY)마다 반복되는 그래디언트 노이즈. 약 -1~1.</summary>
        public static float Perlin(float x, float y, int periodX, int periodY, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float sx = Fade(fx), sy = Fade(fy);

            float a = Corner(x0, y0, fx, fy, periodX, periodY, seed);
            float b = Corner(x0 + 1, y0, fx - 1f, fy, periodX, periodY, seed);
            float c = Corner(x0, y0 + 1, fx, fy - 1f, periodX, periodY, seed);
            float d = Corner(x0 + 1, y0 + 1, fx - 1f, fy - 1f, periodX, periodY, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy) * 1.5f;
        }

        /// <summary>u·v(0~1) 타일 안에서 반복되는 겹친 노이즈. 약 -1~1.</summary>
        public static float TileFbm(float u, float v, int frequencyX, int frequencyY, int octaves, int seed)
        {
            float sum = 0f, amplitude = 1f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Perlin(u * frequencyX, v * frequencyY, frequencyX, frequencyY, seed + i * 17) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                frequencyX *= 2;
                frequencyY *= 2;
            }

            return sum / total;
        }

        /// <summary>월드 좌표용 겹친 노이즈 (반복 없음). scale = 굴곡 하나의 크기 (m). 약 -1~1.</summary>
        public static float WorldFbm(float x, float z, float scale, int octaves, int seed)
        {
            const int NoRepeat = 1 << 20;
            float sum = 0f, amplitude = 1f, total = 0f, frequency = 1f / scale;
            for (int i = 0; i < octaves; i++)
            {
                sum += Perlin(x * frequency, z * frequency, NoRepeat, NoRepeat, seed + i * 31) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                frequency *= 2f;
            }

            return sum / total;
        }

        /// <summary>start~end에서 0→1로 부드럽게 바뀌는 값.</summary>
        public static float Smooth(float start, float end, float value)
        {
            float t = Mathf.Clamp01((value - start) / (end - start));
            return t * t * (3f - 2f * t);
        }

        private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        private static float Corner(int x, int y, float dx, float dy, int periodX, int periodY, int seed)
        {
            x = ((x % periodX) + periodX) % periodX;
            y = ((y % periodY) + periodY) % periodY;
            uint h = unchecked((uint)(x * 374761393 + y * 668265263 + seed * 1103515245));
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            h ^= h >> 16;
            float angle = (h & 0xffff) / 65536f * Mathf.PI * 2f;
            return Mathf.Cos(angle) * dx + Mathf.Sin(angle) * dy;
        }
    }
}
