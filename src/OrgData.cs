using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml;

namespace FileRenamer
{
    class OrgRegion
    {
        public string Name;
        public List<string> Orgs = new List<string>();
    }

    class OrgData
    {
        public List<OrgRegion> Regions = new List<OrgRegion>();

        public OrgRegion Find(string regionName)
        {
            foreach (OrgRegion r in Regions)
                if (r.Name == regionName) return r;
            return null;
        }

        void Add(string region, string org)
        {
            OrgRegion r = Find(region);
            if (r == null) { r = new OrgRegion(); r.Name = region; Regions.Add(r); }
            if (!r.Orgs.Contains(org)) r.Orgs.Add(org);
        }

        // 지역·기관 이름에서 XML에 담지 못하는 글자(붙여 넣은 제어 문자 등)를 빼고 앞뒤 공백을 없앤다.
        public static string CleanName(string name)
        {
            StringBuilder sb = new StringBuilder();
            string s = name ?? "";
            for (int i = 0; i < s.Length; i++)
            {
                if (XmlConvert.IsXmlChar(s[i])) sb.Append(s[i]);
                else if (i + 1 < s.Length && XmlConvert.IsXmlSurrogatePair(s[i + 1], s[i])) sb.Append(s[i]).Append(s[++i]);
            }
            return sb.ToString().Trim();
        }

        // 1행은 제목이라 건너뛴다. A=지역, B=기관(부서). 지역이 빈 칸(병합한 칸 포함)이면 윗줄의 지역이다.
        public static OrgData FromRows(IList<string[]> rows)
        {
            OrgData d = new OrgData();
            string region = "";
            for (int i = 1; i < rows.Count; i++)
            {
                string[] row = rows[i];
                string name = row.Length > 0 ? CleanName(row[0]) : "";
                string org = row.Length > 1 ? CleanName(row[1]) : "";
                if (name != "") region = name;
                if (region == "" || org == "") continue;
                d.Add(region, org);
            }
            return d;
        }

        public static OrgData FromTsv(string text)
        {
            OrgData d = new OrgData();
            foreach (string line in text.Replace("\r", "").Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string region = line.Substring(0, tab).Trim();
                string org = line.Substring(tab + 1).Trim();
                if (region == "" || org == "") continue;
                d.Add(region, org);
            }
            return d;
        }

        public string ToTsv()
        {
            StringBuilder sb = new StringBuilder();
            foreach (OrgRegion r in Regions)
                foreach (string o in r.Orgs)
                    sb.Append(r.Name).Append('\t').Append(o).Append('\n');
            return sb.ToString();
        }

        // 기본 직제는 공통 직제 데이터(cbe_orgs 저장소의 orgs.json)다.
        public static OrgData LoadDefault()
        {
            OrgData d = new OrgData();
            foreach (Dictionary<string, object> region in (object[])Common.Value["regions"])
                foreach (string org in (object[])region["orgs"])
                    d.Add((string)region["name"], org);
            return d;
        }

        static readonly Lazy<Dictionary<string, object>> Common = new Lazy<Dictionary<string, object>>(
            () => (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(ReadResource("FileRenamer.orgs.json")));

        static readonly Lazy<string[]> DeptEndings = new Lazy<string[]>(
            () => ((object[])Common.Value["dept_endings"]).Cast<string>().ToArray());

        // 이름이 공통 데이터의 끝말(과·센터 등)로 끝나면 교육지원청의 부서로 본다.
        public static bool IsDepartment(string name)
        {
            return DeptEndings.Value.Any(end => name.EndsWith(end, StringComparison.Ordinal));
        }

        // 1.0.0의 기본 직제. 기준을 담지 않은 직제 파일의 기준이다.
        public static OrgData LoadLegacyDefault()
        {
            return FromTsv(ReadResource("FileRenamer.orgs_1.0.0.tsv"));
        }

        static string ReadResource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidOperationException("프로그램에 직제 데이터가 없습니다: " + name);
                using (StreamReader sr = new StreamReader(s, new UTF8Encoding(false)))
                    return sr.ReadToEnd();
            }
        }

        // 내 직제에 새 직제의 새 지역·기관만 넣는다. 기준에 있는데 내게 없는 것은 내가 지운 것이라 넣지 않는다.
        public static OrgData Merge(OrgData mine, OrgData incoming, OrgData baseline)
        {
            OrgData result = mine.Clone();
            List<string> regionOrder = incoming.Regions.Select(r => r.Name).ToList();
            for (int i = 0; i < incoming.Regions.Count; i++)
            {
                OrgRegion source = incoming.Regions[i];
                OrgRegion target = result.Find(source.Name);
                OrgRegion old = baseline == null ? null : baseline.Find(source.Name);
                if (target == null)
                {
                    if (old != null) continue;
                    target = new OrgRegion();
                    target.Name = source.Name;
                    result.Regions.Insert(InsertIndex(result.Regions.Select(r => r.Name).ToList(), regionOrder, i), target);
                }
                for (int k = 0; k < source.Orgs.Count; k++)
                {
                    string org = source.Orgs[k];
                    if (target.Orgs.Contains(org) || (old != null && old.Orgs.Contains(org))) continue;
                    target.Orgs.Insert(InsertIndex(target.Orgs, source.Orgs, k), org);
                }
            }
            return result;
        }

        // order[i]를 list에 넣을 자리: 앞선 것 중 가장 가까운 것 뒤, 없으면 뒤따르는 것 중 가장 가까운 것 앞, 그것도 없으면 맨 뒤.
        static int InsertIndex(List<string> list, List<string> order, int i)
        {
            for (int j = i - 1; j >= 0; j--)
            {
                int at = list.IndexOf(order[j]);
                if (at >= 0) return at + 1;
            }
            for (int j = i + 1; j < order.Count; j++)
            {
                int at = list.IndexOf(order[j]);
                if (at >= 0) return at;
            }
            return list.Count;
        }

        // from에는 있고 into에는 없는 기관을 "지역 · 기관"으로 돌려준다.
        public static List<string> Missing(OrgData from, OrgData into)
        {
            List<string> missing = new List<string>();
            foreach (OrgRegion r in from.Regions)
            {
                OrgRegion other = into.Find(r.Name);
                foreach (string o in r.Orgs)
                    if (other == null || !other.Orgs.Contains(o)) missing.Add(r.Name + " · " + o);
            }
            return missing;
        }

        public bool SameAs(OrgData other)
        {
            return ToTsv() == other.ToTsv();
        }

        public OrgData Clone()
        {
            OrgData d = new OrgData();
            foreach (OrgRegion r in Regions)
            {
                OrgRegion c = new OrgRegion();
                c.Name = r.Name;
                c.Orgs = new List<string>(r.Orgs);
                d.Regions.Add(c);
            }
            return d;
        }
    }
}
