using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace FileRenamer
{
    // 외부 라이브러리 없이 문자열 셀만 있는 xlsx를 쓴다.
    static class XlsxWriter
    {
        const string SheetName = "기관현황";
        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace RelDoc = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly XNamespace RelPkg = "http://schemas.openxmlformats.org/package/2006/relationships";
        static readonly XNamespace Types = "http://schemas.openxmlformats.org/package/2006/content-types";

        // 쓰다가 실패해도 이전 파일이 남도록 임시 파일에 쓴 뒤 바꾼다.
        public static void Write(string path, IList<string[]> rows)
        {
            string temp = path + ".tmp";
            try
            {
                using (FileStream fs = new FileStream(temp, FileMode.Create))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    Add(zip, "[Content_Types].xml", new XElement(Types + "Types",
                        new XElement(Types + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                        new XElement(Types + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                        Override("/xl/workbook.xml", "sheet.main"),
                        Override("/xl/worksheets/sheet1.xml", "worksheet")));
                    Add(zip, "_rels/.rels", Relationship("officeDocument", "xl/workbook.xml"));
                    Add(zip, "xl/workbook.xml", new XElement(Main + "workbook", new XAttribute(XNamespace.Xmlns + "r", RelDoc.NamespaceName),
                        new XElement(Main + "sheets", new XElement(Main + "sheet", new XAttribute("name", SheetName), new XAttribute("sheetId", 1), new XAttribute(RelDoc + "id", "rId1")))));
                    Add(zip, "xl/_rels/workbook.xml.rels", Relationship("worksheet", "worksheets/sheet1.xml"));
                    Add(zip, "xl/worksheets/sheet1.xml", new XElement(Main + "worksheet", new XElement(Main + "sheetData", rows.Select(Row))));
                }
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        static XElement Override(string part, string kind)
        {
            return new XElement(Types + "Override", new XAttribute("PartName", part),
                new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml." + kind + "+xml"));
        }

        static XElement Relationship(string type, string target)
        {
            return new XElement(RelPkg + "Relationships", new XElement(RelPkg + "Relationship",
                new XAttribute("Id", "rId1"), new XAttribute("Type", RelDoc.NamespaceName + "/" + type), new XAttribute("Target", target)));
        }

        static XElement Row(string[] cells, int row)
        {
            return new XElement(Main + "row", new XAttribute("r", row + 1), cells.Select((text, col) =>
                new XElement(Main + "c", new XAttribute("r", (char)('A' + col) + (row + 1).ToString()), new XAttribute("t", "inlineStr"),
                    new XElement(Main + "is", new XElement(Main + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)))));
        }

        static void Add(ZipArchive zip, string name, XElement root)
        {
            using (Stream s = zip.CreateEntry(name).Open())
                new XDocument(root).Save(s);
        }
    }
}
