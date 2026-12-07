using System;
using System.Collections.Generic;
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
            try
            {
                XDocument doc = XDocument.Load(path);
                if (doc.Root == null || doc.Root.Name != "orgs") throw new XmlException("다른 형식의 파일");
                OrgData data = new OrgData();
                foreach (XElement r in doc.Root.Elements("region"))
                {
                    OrgRegion region = new OrgRegion();
                    region.Name = (string)r.Attribute("name") ?? "";
                    region.Orgs = r.Elements("org").Select(o => o.Value).ToList();
                    data.Regions.Add(region);
                }
                return data;
            }
            catch (Exception e)
            {
                if (e is XmlException || e is IOException || e is UnauthorizedAccessException)
                    throw new InvalidDataException("저장한 직제 파일을 읽지 못했습니다.\r\n" + path, e);
                throw;
            }
        }

        // 쓰다가 끊겨도 이전 파일이 남도록 임시 파일에 쓴 뒤 바꾼다.
        public void Save(OrgData data)
        {
            XElement root = new XElement("orgs");
            foreach (OrgRegion r in data.Regions)
                root.Add(new XElement("region", new XAttribute("name", r.Name), r.Orgs.Select(o => new XElement("org", o))));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            new XDocument(root).Save(temp);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public void Reset()
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
