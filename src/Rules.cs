using System;
using System.Text;
using System.Text.RegularExpressions;

namespace FileRenamer
{
    // 이름 규칙. 확장자 변경을 뺀 모든 규칙은 이름 부분(stem)에만 작용한다.
    static class Rules
    {
        // 그대로 못 찾으면 둘 다 NFC로 맞춰 다시 찾는다(macOS 등에서 온 분해형 한글 이름). 그래도 없으면 그대로 둔다.
        public static string Replace(string stem, string find, string with, bool caseSensitive)
        {
            if (find == "") return stem;
            RegexOptions options = caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            MatchEvaluator to = delegate (Match m) { return with; };
            if (Regex.IsMatch(stem, Regex.Escape(find), options)) return Regex.Replace(stem, Regex.Escape(find), to, options);
            string nStem = Nfc(stem), nFind = Nfc(find);
            if (Regex.IsMatch(nStem, Regex.Escape(nFind), options)) return Regex.Replace(nStem, Regex.Escape(nFind), to, options);
            return stem;
        }

        static string Nfc(string s)
        {
            try { return s.Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return s; }   // 짝 없는 서로게이트 등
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
        // 분해형 한글도 글자 단위로 세도록 NFC로 맞춘 이름에서 지운다.
        public static string DeleteRange(string raw, bool fromEnd, int start, int count)
        {
            if (start < 1 || count < 1) return raw;
            string stem = Nfc(raw);
            int len = stem.Length;
            if (start > len) return raw;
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
