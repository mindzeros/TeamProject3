using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 화면에 쓰는 색의 출처. 전투는 형광 현미경 속(어두운 조직 + 빛나는 세포),
    /// 메뉴는 크림색 실험 노트(종이 + 잉크) 느낌으로 맞춘다.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Paper = Hex(0xEFE2C4);
        public static readonly Color PaperShade = Hex(0xD8C59C);
        public static readonly Color PaperDark = Hex(0xA98A66);
        public static readonly Color Ink = Hex(0x2B1113);
        public static readonly Color InkSoft = Hex(0x7A5A4C);
        public static readonly Color Blood = Hex(0xB3202A);
        public static readonly Color Tissue = Hex(0x1A0508);
        public static readonly Color Amber = Hex(0xF2A71B);
        public static readonly Color Teal = Hex(0x2F7F86);

        public static Color Grade(DnaGrade grade)
        {
            switch (grade)
            {
                case DnaGrade.S: return Hex(0xD98A00);
                case DnaGrade.A: return Hex(0xB3202A);
                case DnaGrade.B: return Hex(0x2F7F86);
                default: return Hex(0x7C6F5C);
            }
        }

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);

        internal static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }

    // 전투 이펙트와 분리한 실험 노트 UI 색상.
    public static class UiPalette
    {
        public static readonly Color Ink = Palette.Hex(0x7C0902);
        public static readonly Color Wine = Palette.Hex(0x9B111E);
        public static readonly Color Blood = Palette.Hex(0xBC2A2A);
        public static readonly Color Paper = Palette.Hex(0xFFFDD4);
        public static readonly Color PaperShade = Palette.Hex(0xFFF5BD);
        public static readonly Color Gold = Palette.Hex(0xFFE9A0);
        public static readonly Color ActionReady = Palette.Hex(0xFFDA55);
        public static readonly Color ActionMuted = Palette.Hex(0xBFA990);
        public static readonly Color ActionMutedText = Palette.Hex(0x634D44);
        public static readonly Color InkSoft = Color.Lerp(Ink, Paper, 0.22f);
        public static readonly Color PaperDark = Color.Lerp(Ink, Gold, 0.48f);
        public static readonly Color Tissue = Color.Lerp(Ink, Color.black, 0.69f);
        public static readonly Color Ochre = Color.Lerp(Blood, Gold, 0.46f);

        public static Color Grade(DnaGrade grade)
        {
            switch (grade)
            {
                case DnaGrade.S: return Ink;
                case DnaGrade.A: return Blood;
                case DnaGrade.B: return Ochre;
                default: return Gold;
            }
        }
    }
}
