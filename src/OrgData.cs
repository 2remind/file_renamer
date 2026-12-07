using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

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

        // 1행은 제목이라 건너뛴다. A=지역, B=기관.
        public static OrgData FromRows(IList<string[]> rows)
        {
            OrgData d = new OrgData();
            for (int i = 1; i < rows.Count; i++)
            {
                string[] row = rows[i];
                string region = row.Length > 0 ? row[0].Trim() : "";
                string org = row.Length > 1 ? row[1].Trim() : "";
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

        public static OrgData LoadDefault()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("FileRenamer.orgs_default.tsv"))
            {
                if (s == null) return new OrgData();
                using (StreamReader sr = new StreamReader(s, new UTF8Encoding(false)))
                    return FromTsv(sr.ReadToEnd());
            }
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
