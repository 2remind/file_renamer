using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace FileRenamer
{
    // 마지막에 쓴 설정. 파일이 없거나 망가졌으면 기본값을 쓴다.
    class Settings
    {
        public string Region = "청주";
        public bool OrgOrder = true;
        public int Start = 1;
        public int Step = 1;
        public int Digits = 0; // 0이면 자동
        public bool Front = true;
        public string Separator = "_";
        public string MoveDir = "";
        public int Width = 1000;
        public int Height = 700;

        public static string DefaultPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FileRenamer", "settings.xml"); }
        }

        public static Settings Load(string path)
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(path)) return s;
                XElement e = XDocument.Load(path, LoadOptions.PreserveWhitespace).Root;
                if (e == null || e.Name != "settings") return new Settings();
                s.Region = Str(e, "region", s.Region);
                s.OrgOrder = Bool(e, "orgOrder", s.OrgOrder);
                s.Start = Int(e, "start", s.Start);
                s.Step = Int(e, "step", s.Step);
                s.Digits = Int(e, "digits", s.Digits);
                s.Front = Bool(e, "front", s.Front);
                s.Separator = Str(e, "separator", s.Separator);
                s.MoveDir = Str(e, "moveDir", s.MoveDir);
                s.Width = Int(e, "width", s.Width);
                s.Height = Int(e, "height", s.Height);
                return s;
            }
            catch (XmlException) { return new Settings(); }
            catch (IOException) { return new Settings(); }
            catch (UnauthorizedAccessException) { return new Settings(); }
        }

        public void Save(string path)
        {
            XElement root = new XElement("settings",
                new XElement("region", Region), new XElement("orgOrder", OrgOrder),
                new XElement("start", Start), new XElement("step", Step), new XElement("digits", Digits),
                new XElement("front", Front), new XElement("separator", Separator), new XElement("moveDir", MoveDir),
                new XElement("width", Width), new XElement("height", Height));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            new XDocument(root).Save(temp);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        static string Str(XElement e, string name, string def)
        {
            XElement c = e.Element(name);
            return c == null ? def : c.Value;
        }

        static bool Bool(XElement e, string name, bool def)
        {
            bool v;
            return bool.TryParse(Str(e, name, ""), out v) ? v : def;
        }

        static int Int(XElement e, string name, int def)
        {
            int v;
            return int.TryParse(Str(e, name, ""), out v) ? v : def;
        }
    }
}
