using System;
using System.Text.RegularExpressions;

namespace FileRenamer
{
    // 이름 규칙. 확장자 변경을 뺀 모든 규칙은 이름 부분(stem)에만 작용한다.
    static class Rules
    {
        public static string Replace(string stem, string find, string with, bool caseSensitive)
        {
            if (find == "") return stem;
            RegexOptions options = caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            return Regex.Replace(stem, Regex.Escape(find), delegate (Match m) { return with; }, options);
        }

        public static string Add(string stem, string text, bool front)
        {
            return front ? text + stem : stem + text;
        }

        public static string ClearAll(string stem)
        {
            return "";
        }

        // start는 1부터 센다. fromEnd이면 끝에서 start번째 글자부터 앞쪽으로 count글자를 지운다.
        public static string DeleteRange(string stem, bool fromEnd, int start, int count)
        {
            if (start < 1 || count < 1) return stem;
            int len = stem.Length;
            if (start > len) return stem;
            int first;
            int last; // 포함
            if (fromEnd)
            {
                last = len - start;
                first = Math.Max(0, last - count + 1);
            }
            else
            {
                first = start - 1;
                last = Math.Min(len - 1, first + count - 1);
            }
            return stem.Remove(first, last - first + 1);
        }

        public static string KeepDigits(string stem)
        {
            return Regex.Replace(stem, @"[^0-9]", "");
        }

        public static string RemoveDigits(string stem)
        {
            return Regex.Replace(stem, @"[0-9]", "");
        }

        public static string ChangeExtension(string fileName, string newExt)
        {
            string stem, ext;
            NameParts.Split(fileName, out stem, out ext);
            return NameParts.Join(stem, newExt.TrimStart('.'));
        }
    }
}
