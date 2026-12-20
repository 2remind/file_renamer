using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace FileRenamer
{
    // 파일 이름에서 직제 기관을 찾는다. 이름 비교는 기호·공백을 없애고 학교급·학교 종류를 줄여서 한다.
    static class OrgMatcher
    {
        static readonly Regex NonName = new Regex("[^0-9A-Za-z\uAC00-\uD7A3]");
        static readonly Regex Bureau = new Regex(@"^\S+국\s+");   // "행정국 총무과"의 "행정국 "
        static readonly string[][] ShortNames = new string[][]
        {
            new[] { "유치원", "유" },
            new[] { "초등학교", "초" },
            new[] { "중학교", "중" },
            new[] { "고등학교", "고" },
            // 학교 종류 줄임말. 학교급을 줄인 뒤에 적용해야 하므로 위 항목보다 뒤에 둔다.
            new[] { "여자중", "여중" },
            new[] { "여자고", "여고" },
            new[] { "공업고", "공고" },
            new[] { "상업고", "상고" },
            // 여자상업고는 위에서 "여자상고"가 된다.
            new[] { "여자상고", "여상" },
            new[] { "여상고", "여상" },
            new[] { "농업고", "농고" },
            new[] { "외국어고", "외고" },
            new[] { "예술고", "예고" },
            new[] { "체육고", "체고" },
            new[] { "체육중", "체중" }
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

        // "교육과정"의 "교육과"는 부서가 아니다.
        static bool Contains(string text, string name)
        {
            if (!name.EndsWith("교육과")) return text.Contains(name);
            for (int at = text.IndexOf(name, StringComparison.Ordinal); at >= 0; at = text.IndexOf(name, at + 1, StringComparison.Ordinal))
                if (at + name.Length == text.Length || text[at + name.Length] != '정') return true;
            return false;
        }

        // 일치한 기관의 orgs 안 위치. 없으면 -1.
        // 부서는 학교·기관을 찾지 못했거나 교육지원청만 찾았을 때 고른다.
        public static int Match(string fileName, IList<string> orgs)
        {
            string stem, ext;
            NameParts.Split(fileName, out stem, out ext);
            string text = Normalize(stem);
            int best = -1, bestLen = 0, dept = -1, deptLen = 0;
            var found = new List<string>();   // 파일 이름에 있는 부서
            for (int i = 0; i < orgs.Count; i++)
            {
                string n = Normalize(orgs[i]);
                if (!OrgData.IsDepartment(n)) continue;
                // 부서는 국 이름을 떼고 비교한다. 파일 이름에 국이 있든 없든 찾는다.
                n = Normalize(Bureau.Replace(orgs[i], ""));
                if (n.Length == 0 || !Contains(text, n)) continue;
                found.Add(n);
                if (n.Length > deptLen) { dept = i; deptLen = n.Length; }
            }
            // 학교·기관은 부서 이름을 가린 글에서 찾는다. "청주 중등교육과"의 "청주중"은 학교가 아니다.
            string rest = text;
            found.Sort((a, b) => b.Length - a.Length);
            foreach (string d in found) rest = rest.Replace(d, "|");
            for (int i = 0; i < orgs.Count; i++)
            {
                string n = Normalize(orgs[i]);
                if (OrgData.IsDepartment(n) || n.Length == 0 || !Contains(rest, n)) continue;
                if (n.Length > bestLen) { best = i; bestLen = n.Length; }
            }
            bool useDept = dept >= 0 && (best < 0 || Normalize(orgs[best]).EndsWith("교육지원청"));
            return useDept ? dept : best;
        }
    }
}
