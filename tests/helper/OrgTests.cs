using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using FileRenamer;

static partial class Tests
{
    static void OrgMatcherTests()
    {
        Check("정규화: 학교급 줄임", OrgMatcher.Normalize("남성초등학교") == "남성초" && OrgMatcher.Normalize("청주중학교") == "청주중");
        Check("정규화: 유치원·고교", OrgMatcher.Normalize("산남유치원") == "산남유" && OrgMatcher.Normalize("청주고등학교") == "청주고");
        Check("정규화: 충청북도·기호 제거", OrgMatcher.Normalize("충청북도 청주교육지원청(행정과)") == "청주교육지원청행정과");
        var orgs = new List<string> { "청주교육지원청", "남성유", "청주중", "청주중앙초", "덕성유" };
        Check("찾기: 정식 이름", OrgMatcher.Match("2026 계획서_남성유치원.hwp", orgs) == 1);
        Check("찾기: 가장 긴 이름 우선", OrgMatcher.Match("청주중앙초등학교 제출.hwp", orgs) == 3);
        Check("찾기: 없음", OrgMatcher.Match("계획서(오타).hwp", orgs) == -1);
        Check("찾기: 확장자는 보지 않음", OrgMatcher.Match("자료.덕성유", orgs) == -1);
        string nfd = "남성유치원".Normalize(System.Text.NormalizationForm.FormD) + ".hwp";
        Check("찾기: 풀어쓴 한글(NFD)", OrgMatcher.Match(nfd, orgs) == 1);
        Check("찾기: 길이 같으면 앞선 것", OrgMatcher.Match("남성유_덕성유.hwp", orgs) == 1);
    }
    static void MakeXlsx(string path, string sheetName, string[][] rows)
    {
        var strings = new List<string>();
        var sheet = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
        for (int r = 0; r < rows.Length; r++)
        {
            sheet.Append("<row r=\"" + (r + 1) + "\">");
            for (int c = 0; c < rows[r].Length; c++)
            {
                if (rows[r][c] == "") continue; // 빈 칸은 건너뛴다
                strings.Add(rows[r][c]);
                sheet.Append("<c r=\"" + (char)('A' + c) + (r + 1) + "\" t=\"s\"><v>" + (strings.Count - 1) + "</v></c>");
            }
            sheet.Append("</row>");
        }
        sheet.Append("</sheetData></worksheet>");
        var sst = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        foreach (string s in strings) sst.Append("<si><t>" + SecurityElement.Escape(s) + "</t></si>");
        sst.Append("</sst>");
        var parts = new Dictionary<string, string>();
        parts["[Content_Types].xml"] = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"xml\" ContentType=\"application/xml\"/></Types>";
        parts["xl/workbook.xml"] = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"" + SecurityElement.Escape(sheetName) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>";
        parts["xl/_rels/workbook.xml.rels"] = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>";
        parts["xl/sharedStrings.xml"] = sst.ToString();
        parts["xl/worksheets/sheet1.xml"] = sheet.ToString();
        if (File.Exists(path)) File.Delete(path);
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            foreach (var kv in parts)
                using (var w = new StreamWriter(zip.CreateEntry(kv.Key).Open(), new UTF8Encoding(false))) w.Write(kv.Value);
    }

    static void OrgDataTests(string dir)
    {
        var rows = new List<string[]> {
            new[]{"지역","기관명","부서명"}, new[]{"청주","청주교육지원청","행정과"}, new[]{"청주","남성유"},
            new[]{"제천","제천학생회관"}, new[]{"제천","제천학생회관"}, new[]{"",""}, new[]{"청주","덕성유"} };
        var d = OrgData.FromRows(rows);
        Check("직제: 지역 순서는 처음 나온 순서", string.Join("|", d.Regions.Select(r => r.Name)) == "청주|제천");
        Check("직제: 기관 직제순", string.Join("|", d.Find("청주").Orgs) == "청주교육지원청|남성유|덕성유");
        Check("직제: 중복은 처음 것만", d.Find("제천").Orgs.Count == 1);
        Check("직제: 없는 지역은 null", d.Find("없음") == null);
        Check("직제: TSV 왕복", OrgData.FromTsv(d.ToTsv()).ToTsv() == d.ToTsv());
        var cl = d.Clone(); cl.Find("청주").Orgs.Add("추가");
        Check("직제: 복제는 원본과 독립", d.Find("청주").Orgs.Count == 3);
        var x = Path.Combine(dir, "기관.xlsx");
        MakeXlsx(x, "기관현황", rows.ToArray());
        var read = XlsxReader.ReadRows(x);
        Check("xlsx: 행·열 읽기", read.Count == 7 && read[1][1] == "청주교육지원청" && read[1][2] == "행정과");
        var gap = Path.Combine(dir, "빈칸.xlsx");
        MakeXlsx(gap, "다른이름", new[] { new[]{"A","","C"} });
        var g = XlsxReader.ReadRows(gap);
        Check("xlsx: 빈 칸은 열 위치를 맞춰 채움", g[0].Length == 3 && g[0][1] == "" && g[0][2] == "C");
        File.WriteAllText(Path.Combine(dir, "가짜.xlsx"), "not zip");
        bool bad = false; string badMsg = ""; try { XlsxReader.ReadRows(Path.Combine(dir, "가짜.xlsx")); } catch (InvalidDataException e) { bad = true; badMsg = e.Message; }
        Check("xlsx: 망가진 파일은 InvalidDataException", bad);
        Check("xlsx: 망가진 파일 메시지는 한국어", badMsg.Contains("엑셀"), badMsg);
        var ph = Path.Combine(dir, "독음.xlsx");
        MakeXlsx(ph, "기관현황", new[] { new[]{"지역","기관"}, new[]{"가","나"} });
        string tmp = Path.Combine(dir, "독음tmp.xlsx");
        using (var zin = ZipFile.OpenRead(ph)) using (var zout = ZipFile.Open(tmp, ZipArchiveMode.Create))
            foreach (var en in zin.Entries)
            {
                string txt; using (var r = new StreamReader(en.Open(), Encoding.UTF8)) txt = r.ReadToEnd();
                if (en.FullName == "xl/sharedStrings.xml") txt = txt.Replace("<si><t>나</t></si>", "<si><r><t>나</t></r><r><t>다</t></r><rPh sb=\"0\" eb=\"1\"><t>ナ</t></rPh></si>");
                using (var w = new StreamWriter(zout.CreateEntry(en.FullName).Open(), new UTF8Encoding(false))) w.Write(txt);
            }
        Check("xlsx: 후리가나(rPh)는 제외", XlsxReader.ReadRows(tmp)[1][1] == "나다", XlsxReader.ReadRows(tmp)[1][1]);
        var def = OrgData.LoadDefault();
        Check("기본 직제: 10개 지역", string.Join("|", def.Regions.Select(r => r.Name)) == "청주|충주|제천|보은|옥천|영동|진천|괴산증평|음성|단양");
        Check("기본 직제: 409곳", def.Regions.Sum(r => r.Orgs.Count) == 409);
        Check("기본 직제: 청주 첫 기관", def.Find("청주").Orgs[0] == "청주교육지원청");
    }
    static void StoreTests(string dir)
    {
        var p = Path.Combine(dir, "a", "orgs.xml"); var st = new OrgStore(p);
        Check("직제 저장소: 처음엔 기본값, 파일 안 만듦", st.Load().Regions.Count == 10 && !File.Exists(p));
        var d = st.Load(); d.Find("단양").Orgs.Add("단양고"); d.Regions.Add(new OrgRegion { Name = "고교", Orgs = new List<string>{"청주고"} }); st.Save(d);
        var again = new OrgStore(p).Load();
        Check("직제 저장소: 저장·다시 읽기", again.Find("단양").Orgs.Last() == "단양고" && again.Find("고교").Orgs[0] == "청주고");
        File.WriteAllText(p, "망가짐"); bool threw = false; try { st.Load(); } catch (InvalidDataException) { threw = true; }
        Check("직제 저장소: 망가진 파일 알림·보존", threw && File.ReadAllText(p) == "망가짐");
        File.WriteAllText(p, "<orgs/>");
        using (new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            bool locked = false; try { st.Load(); } catch (InvalidDataException) { locked = true; }
            Check("직제 저장소: 열 수 없는 파일도 망가진 파일로 취급", locked);
        }
        st.Reset(); Check("직제 저장소: 기본값으로", !File.Exists(p) && st.Load().Regions.Count == 10);
        var sp = Path.Combine(dir, "settings.xml");
        var s = Settings.Load(sp); Check("설정: 기본값", s.Region == "청주" && s.OrgOrder && s.Separator == "_" && s.Digits == 0);
        s.Region = "단양"; s.Separator = ""; s.MoveDir = @"D:\정리"; s.Save(sp);
        var s2 = Settings.Load(sp); Check("설정: 저장·다시 읽기", s2.Region == "단양" && s2.Separator == "" && s2.MoveDir == @"D:\정리");
        s.Separator = " "; s.Save(sp);
        Check("설정: 공백 구분자 유지", Settings.Load(sp).Separator == " ");
    }
}
