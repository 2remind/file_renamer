using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace FileRenamer
{
    // 직제를 이 컴퓨터의 파일 하나에 보관한다. 파일이 없으면 기본 직제를 쓴다.
    class OrgStore
    {
        readonly string path;

        public OrgStore(string path) { this.path = path; }

        public static string DefaultPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FileRenamer", "orgs.xml"); }
        }

        // 읽지 못하는 파일이면 예외를 낸다. 그래야 저장하면서 덮어써 버리지 않는다.
        public OrgData Load()
        {
            if (!File.Exists(path)) return OrgData.LoadDefault();
            return Parse(ReadRoot());
        }

        // 직제를 저장할 때 바탕이 된 기본 직제. 파일이 없으면 null.
        public OrgData LoadBaseline()
        {
            if (!File.Exists(path)) return null;
            XElement baseline = ReadRoot().Element("base");
            return baseline == null ? OrgData.LoadLegacyDefault() : Parse(baseline);
        }

        XElement ReadRoot()
        {
            try
            {
                XDocument doc = XDocument.Load(path);
                if (doc.Root == null || doc.Root.Name != "orgs") throw new XmlException("다른 형식의 파일");
                return doc.Root;
            }
            catch (Exception e)
            {
                if (e is XmlException || e is IOException || e is UnauthorizedAccessException)
                    throw new InvalidDataException("저장한 직제 파일을 읽지 못했습니다.\r\n" + path, e);
                throw;
            }
        }

        static OrgData Parse(XElement parent)
        {
            OrgData data = new OrgData();
            foreach (XElement r in parent.Elements("region"))
            {
                OrgRegion region = new OrgRegion();
                region.Name = (string)r.Attribute("name") ?? "";
                region.Orgs = r.Elements("org").Select(o => o.Value).ToList();
                data.Regions.Add(region);
            }
            return data;
        }

        static IEnumerable<XElement> ToElements(OrgData data)
        {
            return data.Regions.Select(r => new XElement("region", new XAttribute("name", r.Name), r.Orgs.Select(o => new XElement("org", o))));
        }

        // 기준 직제는 그대로 두고 저장한다. 처음 저장이면 지금 기본 직제가 기준이다.
        public void Save(OrgData data)
        {
            Save(data, LoadBaseline() ?? OrgData.LoadDefault());
        }

        // 쓰다가 끊겨도 이전 파일이 남도록 임시 파일에 쓴 뒤 바꾼다.
        public void Save(OrgData data, OrgData baseline)
        {
            if (File.Exists(path)) ReadRoot(); // 읽지 못하는 파일은 덮어쓰지 않는다.
            XElement root = new XElement("orgs", ToElements(data), new XElement("base", ToElements(baseline)));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            new XDocument(root).Save(temp);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public void Backup()
        {
            File.Copy(path, FreeName("backup"));
        }

        // 내용이 망가진 파일이면 옆으로 옮기고 옮긴 경로를 돌려준다. 잠겼거나 권한이 없는 파일은 그대로 둔다.
        public string SetAsideBroken()
        {
            if (!File.Exists(path)) return null;
            try { ReadRoot(); return null; }
            catch (InvalidDataException e)
            {
                if (!(e.InnerException is XmlException)) return null;
            }
            string moved = FreeName("broken");
            File.Move(path, moved);
            return moved;
        }

        // 이미 있는 파일을 덮어쓰지 않는 "orgs.종류-날짜-시각.xml" 이름
        string FreeName(string kind)
        {
            string stem = Path.Combine(Path.GetDirectoryName(path), "orgs." + kind + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
            string name = stem + ".xml";
            for (int i = 2; File.Exists(name) || Directory.Exists(name); i++) name = stem + "-" + i + ".xml";
            return name;
        }

        public void Reset()
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
