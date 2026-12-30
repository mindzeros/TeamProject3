using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>글 줄바꿈. 낱말 사이에서만 끊고, 마지막 줄에 한 낱말만 덩그러니 남지 않게 줄 길이를 고르게 나눈다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DotText
    {
        static readonly Regex Tag = new Regex("<[^>]*>");

        /// <summary>색 표시를 뺀 글.</summary>
        public static string Plain(string value) => Tag.Replace(value, "");

        /// <summary>글을 넣고 줄 수를 돌려준다.</summary>
        public static int Fit(this Text text, string value, float width)
        {
            var sb = new System.Text.StringBuilder();
            int lines = 0;
            foreach (string paragraph in value.Split('\n'))
            {
                if (lines > 0) sb.Append('\n');
                lines += Break(text, paragraph, width, sb);
            }
            text.text = sb.ToString();
            return lines;
        }

        /// <summary>색 표시가 없는 글 한 줄의 폭 (도트).</summary>
        public static float WidthOf(Text text, string plain) =>
            text.cachedTextGeneratorForLayout.GetPreferredWidth(plain, text.GetGenerationSettings(Vector2.zero)) / text.pixelsPerUnit;

        static int Break(Text text, string value, float width, System.Text.StringBuilder sb)
        {
            string[] words = value.Split(' ');
            var wide = new float[words.Length];
            float space = WidthOf(text, "가 가") - WidthOf(text, "가가"), total = 0f;
            for (int i = 0; i < words.Length; i++) { wide[i] = WidthOf(text, Tag.Replace(words[i], "")); total += wide[i] + (i > 0 ? space : 0f); }
            int need = Count(wide, space, width);
            // 같은 줄 수를 지키는 가장 좁은 폭을 찾으면 줄 길이가 고르게 된다
            float limit = width;
            for (float w = Mathf.Max(20f, total / need); w < width; w += 3f) if (Count(wide, space, w) == need) { limit = w; break; }
            float line = 0f;
            for (int i = 0; i < words.Length; i++)
            {
                if (i > 0)
                {
                    bool turn = line + space + wide[i] > limit + 0.5f;
                    sb.Append(turn ? '\n' : ' ');
                    line = turn ? 0f : line + space;
                }
                sb.Append(words[i]);
                line += wide[i];
            }
            return need;
        }

        static int Count(float[] wide, float space, float limit)
        {
            int lines = 1;
            float line = 0f;
            for (int i = 0; i < wide.Length; i++)
            {
                if (i > 0 && line + space + wide[i] > limit + 0.5f) { lines++; line = wide[i]; }
                else line += wide[i] + (i > 0 ? space : 0f);
            }
            return lines;
        }
    }
}
