using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace FileRenamer
{
    static class XlsxReader
    {
        const string SheetName = "기관현황";
        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace RelDoc = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly XNamespace RelPkg = "http://schemas.openxmlformats.org/package/2006/relationships";

        const string NotXlsx = "엑셀 파일(xlsx) 형식이 아닙니다.";

        public static List<string[]> ReadRows(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                ZipArchive zip;
                try { zip = new ZipArchive(fs, ZipArchiveMode.Read); }
                catch (InvalidDataException) { throw new InvalidDataException(NotXlsx); }
                using (zip)
                {
                    try { return Read(zip); }
                    catch (System.Xml.XmlException) { throw new InvalidDataException("엑셀 파일의 내용을 읽을 수 없습니다."); }
                }
            }
        }

        static XDocument Load(ZipArchive zip, string name)
        {
            ZipArchiveEntry e = zip.GetEntry(name);
            if (e == null) throw new InvalidDataException("엑셀 파일에 필요한 부분(" + name + ")이 없습니다.");
            try { using (Stream s = e.Open()) return XDocument.Load(s); }
            catch (InvalidDataException) { throw new InvalidDataException(NotXlsx); }
        }

        static List<string[]> Read(ZipArchive zip)
        {
            XDocument wb = Load(zip, "xl/workbook.xml");
            string rid = null;
            foreach (XElement sh in wb.Descendants(Main + "sheet"))
            {
                string rId = (string)sh.Attribute(RelDoc + "id");
                if (rid == null) rid = rId;
                if ((string)sh.Attribute("name") == SheetName) { rid = rId; break; }
            }
            if (rid == null) throw new InvalidDataException("엑셀 파일에 시트가 없습니다.");

            string target = null;
            foreach (XElement rel in Load(zip, "xl/_rels/workbook.xml.rels").Descendants(RelPkg + "Relationship"))
                if ((string)rel.Attribute("Id") == rid) { target = (string)rel.Attribute("Target"); break; }
            if (target == null) throw new InvalidDataException("엑셀 파일에서 시트 위치를 찾을 수 없습니다.");
            target = target.TrimStart('/');
            string sheetPath = target.StartsWith("xl/") ? target : "xl/" + target;

            List<string> shared = new List<string>();
            if (zip.GetEntry("xl/sharedStrings.xml") != null)
                foreach (XElement si in Load(zip, "xl/sharedStrings.xml").Descendants(Main + "si"))
                    shared.Add(JoinText(si));

            List<string[]> rows = new List<string[]>();
            foreach (XElement row in Load(zip, sheetPath).Descendants(Main + "row"))
            {
                List<string> cells = new List<string>();
                foreach (XElement c in row.Elements(Main + "c"))
                {
                    int col = ColIndex((string)c.Attribute("r"), cells.Count);
                    while (cells.Count < col) cells.Add("");
                    string type = (string)c.Attribute("t");
                    string val;
                    if (type == "s")
                    {
                        int idx;
                        XElement v = c.Element(Main + "v");
                        val = v != null && int.TryParse(v.Value, out idx) && idx >= 0 && idx < shared.Count ? shared[idx] : "";
                    }
                    else if (type == "inlineStr")
                    {
                        XElement is_ = c.Element(Main + "is");
                        val = is_ == null ? "" : JoinText(is_);
                    }
                    else
                    {
                        XElement v = c.Element(Main + "v");
                        val = v == null ? "" : v.Value;
                    }
                    cells.Add(val);
                }
                rows.Add(cells.ToArray());
            }
            return rows;
        }

        static string JoinText(XElement e)
        {
            StringBuilder sb = new StringBuilder();
            // 읽는 법(rPh)의 글자는 빼고, 본문(si 바로 아래 또는 r 안)의 글자만 잇는다.
            foreach (XElement t in e.Elements(Main + "t")) sb.Append(t.Value);
            foreach (XElement r in e.Elements(Main + "r"))
                foreach (XElement t in r.Elements(Main + "t")) sb.Append(t.Value);
            return sb.ToString();
        }

        // "C2" -> 2 (0부터). 주소가 없으면 다음 칸.
        static int ColIndex(string addr, int fallback)
        {
            if (string.IsNullOrEmpty(addr)) return fallback;
            int n = 0, i = 0;
            for (; i < addr.Length && char.IsLetter(addr[i]); i++)
                n = n * 26 + (char.ToUpperInvariant(addr[i]) - 'A' + 1);
            return i == 0 ? fallback : n - 1;
        }
    }
}
