using System.Text;

namespace CellGame
{
    /// <summary>
    /// 한글 검색. 띄어쓰기와 대소문자는 보지 않고, 낱말을 여러 개 적으면 전부 들어 있어야 맞는다.
    /// "ㅂㄱ"처럼 초성만 적어도 찾고, 아직 다 쓰지 않은 글자("버")도 이어질 수 있는 말("번개")을 찾는다.
    /// </summary>
    public static class HangulSearch
    {
        const string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        static readonly string[] Medials = { "ㅏ", "ㅐ", "ㅑ", "ㅒ", "ㅓ", "ㅔ", "ㅕ", "ㅖ", "ㅗ", "ㅗㅏ", "ㅗㅐ", "ㅗㅣ", "ㅛ", "ㅜ", "ㅜㅓ", "ㅜㅔ", "ㅜㅣ", "ㅠ", "ㅡ", "ㅡㅣ", "ㅣ" };
        static readonly string[] Finals = { "", "ㄱ", "ㄲ", "ㄱㅅ", "ㄴ", "ㄴㅈ", "ㄴㅎ", "ㄷ", "ㄹ", "ㄹㄱ", "ㄹㅁ", "ㄹㅂ", "ㄹㅅ", "ㄹㅌ", "ㄹㅍ", "ㄹㅎ", "ㅁ", "ㅂ", "ㅂㅅ", "ㅅ", "ㅆ", "ㅇ", "ㅈ", "ㅊ", "ㅋ", "ㅌ", "ㅍ", "ㅎ" };

        /// <summary>찾을 글을 미리 다듬는다. 줄이 바뀌는 곳은 이어지지 않은 말로 본다.</summary>
        public static string Ready(string text)
        {
            var sb = new StringBuilder(text.Length);
            foreach (char c in DotText.Plain(text)) if (c == '\n') sb.Append('|'); else if (!char.IsWhiteSpace(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        /// <summary>검색어를 낱말로 나눈다.</summary>
        public static string[] Words(string query) =>
            query.ToLowerInvariant().Replace("대시", "대쉬").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);

        /// <param name="ready">Ready로 다듬은 글</param>
        /// <param name="loose">덜 쓴 글자까지 맞춰 본다. 그대로 맞는 것이 하나도 없을 때만 켠다</param>
        public static bool Match(string ready, string[] words, bool loose)
        {
            foreach (string word in words)
            {
                bool found = false;
                string parts = loose ? Split(word, 0, word.Length) : null;
                for (int i = 0; i < ready.Length && !found; i++) found = loose ? Starts(ready, i, parts, word.Length) : Same(ready, i, word);
                if (!found) return false;
            }
            return true;
        }

        static bool Same(string text, int at, string word)
        {
            if (at + word.Length > text.Length) return false;
            for (int k = 0; k < word.Length; k++)
            {
                char q = word[k], t = text[at + k];
                if (q != t && !(IsSyllable(t) && Initials[(t - '가') / 588] == q)) return false;
            }
            return true;
        }

        /// <summary>자모로 풀어서 앞부분이 같은지 본다. "버", "번", "번ㄱ"이 모두 "번개"의 앞부분이다.</summary>
        static bool Starts(string text, int at, string parts, int letters) =>
            Split(text, at, System.Math.Min(text.Length, at + letters + 1)).StartsWith(parts, System.StringComparison.Ordinal);

        static bool IsSyllable(char c) => c >= '가' && c <= '힣';

        static string Split(string text, int from, int to)
        {
            var sb = new StringBuilder();
            for (int i = from; i < to; i++)
            {
                char c = text[i];
                if (!IsSyllable(c)) { sb.Append(c); continue; }
                int n = c - '가';
                sb.Append(Initials[n / 588]).Append(Medials[n % 588 / 28]).Append(Finals[n % 28]);
            }
            return sb.ToString();
        }
    }
}
