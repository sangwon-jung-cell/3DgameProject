using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Allike.EditorTools.Mountain
{
    /// <summary>선으로 된 글자. 표지판의 페인트 글씨(메시)와 지도판의 손글씨(그림)에 같이 쓴다. 대문자·숫자만 있다.</summary>
    internal static class StrokeFont
    {
        private const float GlyphHeight = 6f, Advance = 5.7f, NarrowAdvance = 3.4f, SpaceAdvance = 3.6f;

        /// <summary>글자마다 획들. 획은 ';'로, 점은 빈칸으로 나눈다. 가로 0~4, 세로 0~6.</summary>
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['A'] = "0,0 2,6 4,0;0.8,2.2 3.2,2.2", ['B'] = "0,0 0,6 3,6 3.7,5 3,3.2 0,3.2;3,3.2 4,1.8 3.2,0 0,0",
            ['C'] = "4,5 3,6 1,6 0,4.5 0,1.5 1,0 3,0 4,1", ['D'] = "0,0 0,6 2.5,6 4,4.5 4,1.5 2.5,0 0,0",
            ['E'] = "4,6 0,6 0,0 4,0;0,3.1 3,3.1", ['F'] = "4,6 0,6 0,0;0,3.1 3,3.1",
            ['G'] = "4,5 3,6 1,6 0,4.5 0,1.5 1,0 3,0 4,1 4,2.8 2.4,2.8", ['H'] = "0,0 0,6;4,0 4,6;0,3 4,3", ['I'] = "1,0 1,6",
            ['J'] = "3.4,6 3.4,1.4 2.4,0 1,0 0.2,1.2", ['K'] = "0,0 0,6;4,6 0,2.6;1.3,3.7 4,0", ['L'] = "0,6 0,0 3.8,0",
            ['M'] = "0,0 0,6 2,2.5 4,6 4,0", ['N'] = "0,0 0,6 4,0 4,6", ['O'] = "1,0 0,1.5 0,4.5 1,6 3,6 4,4.5 4,1.5 3,0 1,0",
            ['P'] = "0,0 0,6 3,6 4,5 4,3.9 3,2.9 0,2.9", ['Q'] = "1,0 0,1.5 0,4.5 1,6 3,6 4,4.5 4,1.5 3,0 1,0;2.5,1.6 4.2,-0.4",
            ['R'] = "0,0 0,6 3,6 4,5 4,3.9 3,2.9 0,2.9;2,2.9 4,0", ['S'] = "3.9,5 3,6 1,6 0.1,5 0.1,4 1,3.2 3,2.8 3.9,2 3.9,1 3,0 1,0 0,1",
            ['T'] = "0,6 4,6;2,6 2,0", ['U'] = "0,6 0,1.5 1,0 3,0 4,1.5 4,6", ['V'] = "0,6 2,0 4,6", ['W'] = "0,6 1,0 2,4 3,0 4,6",
            ['X'] = "0,0 4,6;0,6 4,0", ['Y'] = "0,6 2,3 4,6;2,3 2,0", ['Z'] = "0,6 4,6 0,0 4,0",
            ['0'] = "1,0 0,1.5 0,4.5 1,6 3,6 4,4.5 4,1.5 3,0 1,0", ['1'] = "0.4,4.7 1.6,6 1.6,0", ['2'] = "0,4.8 1,6 3,6 4,4.8 4,3.8 0,0 4,0",
            ['3'] = "0.2,5.2 1,6 3,6 3.9,5 3.9,3.9 3,3.1 1.6,3.1;3,3.1 4,2.2 4,1 3,0 1,0 0,0.9", ['4'] = "3,0 3,6 0,1.8 4,1.8",
            ['5'] = "3.8,6 0.3,6 0.1,3.4 2.8,3.6 4,2.6 4,1.1 3,0 1,0 0,0.8", ['6'] = "3.6,5.4 2.6,6 1.2,5.6 0,3.4 0,1.4 1,0 3,0 4,1.2 4,2.4 3,3.4 1,3.4 0,2.2",
            ['7'] = "0,6 4,6 1.4,0", ['8'] = "1,3.2 0.2,4 0.2,5.2 1,6 3,6 3.8,5.2 3.8,4 3,3.2 1,3.2 0,2.2 0,1 1,0 3,0 4,1 4,2.2 3,3.2",
            ['9'] = "0.4,0.6 1.4,0 2.8,0.4 4,2.6 4,4.6 3,6 1,6 0,4.8 0,3.6 1,2.6 3,2.6 4,3.8", ['-'] = "0.8,3 3.2,3",
        };

        /// <summary>글을 가운데 맞춘 선분들로 바꾼다. 원점이 글 한가운데.</summary>
        public static List<(Vector2 From, Vector2 To)> Lines(string text, float height)
        {
            float scale = height / GlyphHeight, width = Width(text, height), x = -width * 0.5f;
            var lines = new List<(Vector2, Vector2)>();
            foreach (char c in text)
            {
                if (Glyphs.TryGetValue(c, out string glyph))
                {
                    foreach (string stroke in glyph.Split(';'))
                    {
                        Vector2? last = null;
                        foreach (string point in stroke.Split(' '))
                        {
                            string[] xy = point.Split(',');
                            var p = new Vector2(x + float.Parse(xy[0], CultureInfo.InvariantCulture) * scale,
                                (float.Parse(xy[1], CultureInfo.InvariantCulture) - GlyphHeight * 0.5f) * scale);
                            if (last.HasValue) { lines.Add((last.Value, p)); }
                            last = p;
                        }
                    }
                }

                x += AdvanceOf(c) * scale;
            }

            return lines;
        }

        /// <summary>글의 가로 길이.</summary>
        public static float Width(string text, float height)
        {
            float sum = 0f;
            foreach (char c in text) { sum += AdvanceOf(c); }
            return Mathf.Max(0f, sum - 1.7f) * height / GlyphHeight;
        }

        private static float AdvanceOf(char c) => c == ' ' ? SpaceAdvance : c == 'I' || c == '1' ? NarrowAdvance : Advance;
    }
}
