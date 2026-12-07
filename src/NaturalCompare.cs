using System.Runtime.InteropServices;

namespace FileRenamer
{
    // 탐색기와 같은 자연 정렬 (b2 < b10).
    static class NaturalCompare
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        static extern int StrCmpLogicalW(string a, string b);

        public static int Compare(string a, string b)
        {
            return StrCmpLogicalW(a, b);
        }
    }
}
