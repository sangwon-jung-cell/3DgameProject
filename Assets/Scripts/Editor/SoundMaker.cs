using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Allike.EditorTools
{
    /// <summary>
    /// 밤·좀비 소리를 코드로 만든다 (Assets/Audio/Generated). 내려받은 소리가 없는 것만 여기서 채운다. 총소리는 실제 녹음을 쓴다.
    /// 더 좋은 녹음을 구하면 같은 자리의 파일을 바꾸거나, Assets/Data/Audio의 연결만 바꾸면 된다.
    /// </summary>
    public static class SoundMaker
    {
        private const string Folder = "Assets/Audio/Generated";
        private const int Rate = 44100;
        private const float Tau = Mathf.PI * 2f;

        [MenuItem("Allike/Audio/Rebuild Generated Sounds")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            for (int i = 0; i < 4; i++) { Save($"zombie_idle_{i}", Voice(100 + i, 1.5f + i * 0.25f, new[] { 74f + i * 6f, 88f + i * 5f, 66f }, 0.45f, 0.3f, 0.35f), 0.8f); }
            for (int i = 0; i < 3; i++) { Save($"zombie_alert_{i}", Voice(200 + i, 1.15f + i * 0.12f, new[] { 95f + i * 8f, 190f + i * 14f, 120f }, 0.95f, 0.06f, 0.45f), 0.95f); }
            for (int i = 0; i < 3; i++) { Save($"zombie_attack_{i}", Voice(300 + i, 0.55f + i * 0.05f, new[] { 165f + i * 12f, 140f, 92f }, 1f, 0.025f, 0.5f), 0.95f); }
            for (int i = 0; i < 3; i++) { Save($"zombie_death_{i}", Voice(400 + i, 1.5f + i * 0.2f, new[] { 150f - i * 8f, 96f, 44f }, 0.8f, 0.03f, 0.55f), 0.9f); }
            for (int i = 0; i < 2; i++) { Save($"distant_moan_{i}", Echo(LowPass(Voice(500 + i, 2.6f, new[] { 92f, 128f - i * 20f, 70f }, 0.35f, 0.5f, 0.2f), 620f), 0.19f, 0.5f, 6), 0.7f); }
            Save("distant_owl", Echo(Owl(), 0.23f, 0.4f, 5), 0.6f);
            Save("distant_twig", Echo(Twig(), 0.13f, 0.3f, 4), 0.7f);
            for (int i = 0; i < 2; i++) { Save($"swing_{i}", Swing(700 + i), 0.7f); }
            Save("heartbeat_loop", Heartbeat(), 0.95f);
            Save("chase_loop", ChaseDrone(), 0.8f);
            Save("night_loop", Night(1), Night(2), 0.6f);
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Folder, "*.wav")) { SetUpImport(path); }
        }

        // ---------------------------------------------------------------- 좀비 목소리

        /// <summary>
        /// 목구멍 소리(거친 톱니파 + 숨소리)를 입 모양(공명 셋)에 통과시킨다.
        /// pitches = 처음·가운데·끝 높이(Hz), rough = 거칢, attack = 커지는 시간, breath = 숨소리 비율.
        /// </summary>
        private static float[] Voice(int seed, float seconds, float[] pitches, float rough, float attack, float breath)
        {
            var random = new Random(seed);
            int count = (int)(seconds * Rate);
            var throat = new float[count];
            float phase = 0f, jitter = 0f, flutter = 0f, fold = 1f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float pitch = t < 0.4f ? Mathf.Lerp(pitches[0], pitches[1], Mathf.SmoothStep(0f, 1f, t / 0.4f)) : Mathf.Lerp(pitches[1], pitches[2], (t - 0.4f) / 0.6f);
                jitter = jitter * 0.9992f + Noise(random) * 0.0035f;
                phase += pitch * (1f + jitter * (0.5f + rough)) / Rate;
                if (phase >= 1f)
                {
                    phase -= 1f;
                    // 성대가 한 번 걸러 한 번 약하게 떨리면 그르렁거린다.
                    fold = fold > 0.8f ? Mathf.Lerp(1f, 0.25f, rough) + (float)random.NextDouble() * 0.15f : 1f;
                }

                flutter = flutter * 0.999f + Noise(random) * 0.02f;
                float pulse = (Mathf.Pow(1f - phase, 2.2f) * 2f - 0.62f) * fold;
                float air = Noise(random) * (0.35f + 0.65f * (1f - phase));
                throat[i] = (pulse * (1f - breath) + air * breath) * (1f + flutter * rough);
            }

            // 입 모양: 닫힌 '으'에서 열린 '아'로 갔다가 돌아온다.
            float open = 0.75f + (float)random.NextDouble() * 0.5f;
            float[] low = Resonate(throat, t => Mathf.Lerp(340f, 640f * open, Mathf.Sin(t * Mathf.PI)), 5f);
            float[] mid = Resonate(throat, t => Mathf.Lerp(820f, 1180f * open, Mathf.Sin(t * Mathf.PI)), 7f);
            float[] high = Resonate(throat, t => 2350f + 250f * Mathf.Sin(t * 9f), 8f);
            var result = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count, time = i / (float)Rate;
                float envelope = Mathf.Clamp01(time / attack) * Mathf.Pow(Mathf.Clamp01((1f - t) / 0.55f), 1.3f);
                float gargle = 1f - rough * 0.35f * (0.5f + 0.5f * Mathf.Sin(time * Tau * (23f + 5f * Mathf.Sin(time * 3f))));
                float mix = low[i] * 1f + mid[i] * 0.62f + high[i] * 0.28f + throat[i] * 0.06f;
                result[i] = (float)Math.Tanh(mix * (1.6f + rough * 2.2f)) * envelope * gargle;
            }

            return Echo(result, 0.043f, 0.22f, 3);
        }

        // ---------------------------------------------------------------- 그 밖의 소리

        private static float[] Owl()
        {
            var result = new float[(int)(2.3f * Rate)];
            (float At, float Length, float Pitch)[] hoots = { (0f, 0.28f, 372f), (0.52f, 0.2f, 380f), (0.8f, 0.2f, 376f), (1.18f, 0.55f, 366f) };
            foreach ((float at, float length, float pitch) in hoots)
            {
                float phase = 0f;
                for (int i = 0; i < length * Rate; i++)
                {
                    float t = i / (length * Rate);
                    phase += pitch * (1f + 0.045f * Mathf.Sin(t * Mathf.PI)) / Rate;
                    result[(int)(at * Rate) + i] += (Mathf.Sin(phase * Tau) + 0.18f * Mathf.Sin(phase * Tau * 2f)) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.8f);
                }
            }

            return result;
        }

        private static float[] Twig()
        {
            var random = new Random(610);
            var result = new float[(int)(0.9f * Rate)];
            foreach ((float at, float strength) in new[] { (0f, 1f), (0.028f, 0.6f), (0.07f, 0.35f), (0.31f, 0.4f), (0.335f, 0.22f) })
            {
                for (int i = 0; i < 0.05f * Rate; i++) { result[(int)(at * Rate) + i] += Noise(random) * strength * Mathf.Exp(-i / (0.0045f * Rate)); }
            }

            return Resonate(result, _ => 1450f, 1.6f);
        }

        private static float[] Swing(int seed)
        {
            var random = new Random(seed);
            var noise = new float[(int)(0.3f * Rate)];
            for (int i = 0; i < noise.Length; i++) { noise[i] = Noise(random); }

            float[] result = Resonate(noise, t => 320f + 1150f * Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI), 2.4f);
            for (int i = 0; i < result.Length; i++) { result[i] *= Mathf.Pow(Mathf.Max(0f, Mathf.Sin(i / (float)result.Length * Mathf.PI)), 1.6f); }
            return result;
        }

        private static float[] Heartbeat()
        {
            var result = new float[(int)(0.95f * Rate)];
            foreach ((float at, float strength, float pitch) in new[] { (0.01f, 1f, 58f), (0.27f, 0.72f, 50f) })
            {
                float phase = 0f;
                for (int i = 0; i < 0.3f * Rate; i++)
                {
                    float time = i / (float)Rate;
                    phase += pitch * (1f + 0.7f * Mathf.Exp(-time * 38f)) / Rate;
                    result[(int)(at * Rate) + i] += Mathf.Sin(phase * Tau) * strength * Mathf.Clamp01(time / 0.006f) * Mathf.Exp(-time * 17f);
                }
            }

            return result;
        }

        /// <summary>쫓길 때: 살짝 어긋난 낮은 음들이 서로 부딪히며 울렁인다. 길이의 정수배로 떨게 해 이어 붙는 자리가 없다.</summary>
        private static float[] ChaseDrone()
        {
            const float Seconds = 12f;
            var random = new Random(800);
            var result = new float[(int)(Seconds * Rate)];
            (float Pitch, float Level)[] tones = { (49f, 1f), (49.5f, 0.8f), (52f, 0.55f), (73.5f, 0.35f), (98.25f, 0.2f), (103.75f, 0.22f), (311f, 0.035f), (329.5f, 0.035f) };
            for (int i = 0; i < result.Length; i++)
            {
                float time = i / (float)Rate, sum = 0f;
                for (int k = 0; k < tones.Length; k++)
                {
                    double phase = Math.Round(tones[k].Pitch * Seconds) / Seconds * time;
                    float wobble = 0.75f + 0.25f * Mathf.Sin(time * Tau * (k + 2) / Seconds + k);
                    float x = (float)(phase - Math.Floor(phase));
                    sum += (Mathf.Sin(x * Tau) + 0.35f * Mathf.Sin(x * Tau * 2f) + 0.18f * Mathf.Sin(x * Tau * 3f)) * tones[k].Level * wobble;
                }

                // 심장처럼 다가오는 둔한 박동
                float beat = Mathf.Repeat(time, 0.75f);
                result[i] = (float)Math.Tanh(sum * 0.5f) * (0.72f + 0.28f * Mathf.Exp(-beat * 7f));
            }

            float[] rumble = LoopNoise(random, result.Length, 95f, 1.2f);
            for (int i = 0; i < result.Length; i++) { result[i] += rumble[i] * 0.5f; }
            return result;
        }

        /// <summary>나무 사이 바람 + 멀리서 우는 벌레. 왼쪽·오른쪽을 다른 seed로 만들어 넓게 들린다.</summary>
        private static float[] Night(int seed)
        {
            const float Seconds = 24f;
            int count = (int)(Seconds * Rate);
            var random = new Random(900 + seed);
            float[] deep = LoopNoise(random, count, 210f, 0.9f), leaves = LoopNoise(random, count, 950f, 0.8f);
            var result = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = i / (float)Rate, turn = time / Seconds * Tau;
                float gust = 0.55f + 0.25f * Mathf.Sin(turn * 2f + seed) + 0.2f * Mathf.Sin(turn * 5f + seed * 2f);
                float cricketRate = Mathf.Max(0f, Mathf.Sin(turn * 24f * 2f)) * (0.5f + 0.5f * Mathf.Sin(turn * 3f + seed * 1.7f));
                float chirp = Mathf.Sin((float)(time * 4180.0 % 1.0) * Tau) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(turn * 24f * 17f)), 2f);
                result[i] = deep[i] * gust + leaves[i] * 0.4f * gust * gust + chirp * cricketRate * 0.028f;
            }

            return result;
        }

        // ---------------------------------------------------------------- 도구

        private static float Noise(Random random) => (float)random.NextDouble() * 2f - 1f;

        /// <summary>끝과 처음을 겹쳐 이어 붙인 자리가 안 들리는 울림 있는 잡음. 크기는 1쯤으로 맞춘다.</summary>
        private static float[] LoopNoise(Random random, int count, float center, float sharpness)
        {
            int overlap = Rate * 2;
            var noise = new float[count + overlap];
            for (int i = 0; i < noise.Length; i++) { noise[i] = Noise(random); }

            float[] filtered = Resonate(noise, _ => center, sharpness);
            var result = new float[count];
            for (int i = 0; i < count; i++)
            {
                float blend = Mathf.Clamp01(i / (float)overlap);
                result[i] = filtered[i] * Mathf.Sqrt(blend) + (i < overlap ? filtered[count + i] * Mathf.Sqrt(1f - blend) : 0f);
            }

            Normalize(result, 1f);
            return result;
        }

        /// <summary>한 높이만 울리게 거른다. center는 진행도(0~1)에 따른 높이(Hz), q가 클수록 좁다.</summary>
        private static float[] Resonate(float[] input, Func<float, float> center, float q)
        {
            var output = new float[input.Length];
            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f, b0 = 0f, a1 = 0f, a2 = 0f;
            for (int i = 0; i < input.Length; i++)
            {
                if (i % 64 == 0)
                {
                    float w = Tau * Mathf.Clamp(center(i / (float)input.Length), 20f, Rate * 0.45f) / Rate, alpha = Mathf.Sin(w) / (2f * q), a0 = 1f + alpha;
                    b0 = alpha / a0;
                    a1 = -2f * Mathf.Cos(w) / a0;
                    a2 = (1f - alpha) / a0;
                }

                float y = b0 * (input[i] - x2) - a1 * y1 - a2 * y2;
                x2 = x1; x1 = input[i]; y2 = y1; y1 = y;
                output[i] = y * Mathf.Sqrt(q) * 1.6f;
            }

            return output;
        }

        private static float[] LowPass(float[] input, float cutoff)
        {
            float k = 1f - Mathf.Exp(-Tau * cutoff / Rate), a = 0f, b = 0f;
            var output = new float[input.Length];
            for (int i = 0; i < input.Length; i++)
            {
                a += (input[i] - a) * k;
                b += (a - b) * k;
                output[i] = b;
            }

            return output;
        }

        private static float[] Echo(float[] input, float delay, float decay, int repeats)
        {
            int step = (int)(delay * Rate);
            var output = new float[input.Length + step * repeats];
            float level = 1f;
            for (int r = 0; r <= repeats; r++, level *= decay)
            {
                // 메아리마다 조금씩 어긋나게 해 금속성 울림을 막는다.
                int shift = r * step - (r > 0 ? r * r * 37 % (step / 3) : 0);
                for (int i = 0; i < input.Length; i++) { output[i + shift] += input[i] * level; }
            }

            return output;
        }

        private static void Normalize(float[] samples, float peak)
        {
            float max = 0.0001f;
            foreach (float s in samples) { max = Mathf.Max(max, Mathf.Abs(s)); }
            for (int i = 0; i < samples.Length; i++) { samples[i] *= peak / max; }
        }

        private static void Save(string name, float[] mono, float peak) => Save(name, mono, null, peak);

        private static void Save(string name, float[] left, float[] right, float peak)
        {
            Normalize(left, peak);
            if (right != null) { Normalize(right, peak); }

            int channels = right != null ? 2 : 1, bytes = left.Length * channels * 2;
            using var writer = new BinaryWriter(File.Create($"{Folder}/{name}.wav"));
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(Rate);
            writer.Write(Rate * channels * 2);
            writer.Write((short)(channels * 2));
            writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(bytes);
            for (int i = 0; i < left.Length; i++)
            {
                writer.Write((short)(Mathf.Clamp(left[i], -1f, 1f) * short.MaxValue));
                if (right != null) { writer.Write((short)(Mathf.Clamp(right[i], -1f, 1f) * short.MaxValue)); }
            }
        }

        private static void SetUpImport(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = path.Contains("night_loop") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
