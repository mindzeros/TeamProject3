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

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
