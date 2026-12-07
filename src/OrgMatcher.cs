using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace FileRenamer
{
    // 파일 이름에서 직제 기관을 찾는다. 이름 비교는 기호·공백을 없애고 학교급을 줄여서 한다.
    static class OrgMatcher
    {
        static readonly Regex NonName = new Regex("[^0-9A-Za-z\uAC00-\uD7A3]");
        static readonly string[][] ShortNames = new string[][]
        {
            new[] { "유치원", "유" },
            new[] { "초등학교", "초" },
            new[] { "중학교", "중" },
            new[] { "고등학교", "고" }
        };

        public static string Normalize(string s)
        {
            s = NonName.Replace(s.Normalize(NormalizationForm.FormC), "");
            if (s.StartsWith("충청북도"))
                s = s.Substring("충청북도".Length);
            foreach (string[] p in ShortNames)
                s = s.Replace(p[0], p[1]);
            return s;
        }

        // 일치한 기관의 orgs 안 위치. 없으면 -1.
        public static int Match(string fileName, IList<string> orgs)
        {
            string stem, ext;
            NameParts.Split(fileName, out stem, out ext);
            string text = Normalize(stem);
            int best = -1, bestLen = 0;
            for (int i = 0; i < orgs.Count; i++)
            {
                string n = Normalize(orgs[i]);
                if (n.Length == 0 || !text.Contains(n)) continue;
                if (n.Length > bestLen) { best = i; bestLen = n.Length; }
            }
            return best;
        }
    }
}
