using System;
using System.Runtime.InteropServices;
using System.Text;

namespace CellGame
{
    /// <summary>게임 이름이 TeamProject3이던 때의 저장을 읽는다. 저장 위치가 게임 이름을 따라가서, 이름을 바꾸면 옛 저장이 보이지 않기 때문이다.</summary>
    static class OldNameSave
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
#if UNITY_EDITOR
        const string Folder = @"Software\Unity\UnityEditor\DefaultCompany\TeamProject3";
#else
        const string Folder = @"Software\DefaultCompany\TeamProject3";
#endif
        /// <summary>유니티가 "CellGame.Save"를 레지스트리에 적을 때 쓰는 이름.</summary>
        const string ValueName = "CellGame.Save_h2353681186";
        const uint BinaryOnly = 0x8;
        static readonly IntPtr CurrentUser = new IntPtr(unchecked((int)0x80000001));

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int RegGetValueW(IntPtr key, string folder, string name, uint flags, IntPtr type, byte[] data, ref int size);

        /// <summary>옛 저장의 내용. 없으면 빈 글자.</summary>
        public static string Read()
        {
            int size = 0;
            if (RegGetValueW(CurrentUser, Folder, ValueName, BinaryOnly, IntPtr.Zero, null, ref size) != 0 || size == 0) return "";
            var data = new byte[size];
            if (RegGetValueW(CurrentUser, Folder, ValueName, BinaryOnly, IntPtr.Zero, data, ref size) != 0) return "";
            return Encoding.UTF8.GetString(data, 0, size).TrimEnd('\0');
        }
#else
        public static string Read() => "";
#endif
    }
}
