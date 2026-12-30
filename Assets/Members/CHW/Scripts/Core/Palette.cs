using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 화면에 쓰는 색의 출처. 전투도 메뉴도 형광 현미경 속(어두운 조직 + 빛나는 세포)이다.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Paper = Hex(0xEFE2C4);
        public static readonly Color PaperShade = Hex(0xD8C59C);
        public static readonly Color Blood = Hex(0xB3202A);
        public static readonly Color Tissue = Hex(0x1A0508);
        public static readonly Color Amber = Hex(0xF2A71B);

        /// <summary>
        /// 화면에 나올 수 있는 색 전부(Data/PixelLook과 같은 순서). 도트를 직접 찍는 그림은 이 번호로 색을 고른다.
        /// UI에서 색이 뜻하는 것: 초록 = 나, 호박색 = 성장과 수치, 빨강 = 잃는 것, 크림색 막 = 누를 수 있는 먹이.
        /// </summary>
        public static readonly Color32[] Dots = Table(
            0x12060A, 0x2B1113, 0x4A2A28, 0x7A5A4C, 0xA98A66, 0xD8C59C, 0xEFE2C4, 0xFFF9E6,
            0x3D0A12, 0x7A1420, 0xB3202A, 0xE8463C, 0xFF9A80, 0x3A1708, 0x6E3214, 0x93481A,
            0xB8601F, 0xF2A71B, 0xFFDF6E, 0x0B1F12, 0x1C4A28, 0x3F8A3C, 0x8FD14A, 0xDDF58A,
            0x071C20, 0x12454C, 0x2F7F86, 0x5CC4BE, 0xC4F5E6, 0x0D1028, 0x232E62, 0x4560B4,
            0x78A6F0, 0xC8E0FF, 0x190A26, 0x40195A, 0x7E3AA0, 0xC074E0, 0xF0BEFF, 0x2A0820,
            0x6A1A50, 0xC03A84, 0xFF6FAE, 0xFFC4DC);

        /// <summary>글 속의 수치에 쓰는 색.</summary>
        public static Color Figure => Dots[18];

        static Color32[] Table(params int[] rgb) => System.Array.ConvertAll(rgb, v => (Color32)Hex(v));

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
