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
        var office = new List<string> { "청주교육지원청", "유초등교육과", "교육과", "총무과", "특수교육지원센터", "남성초" };
        Check("부서: 교육지원청 이름과 함께", OrgMatcher.Match("청주교육지원청 총무과 제출.hwp", office) == 3);
        Check("부서: 부서 이름만", OrgMatcher.Match("계획_특수교육지원센터.hwp", office) == 4);
        Check("부서: 긴 부서 이름 우선", OrgMatcher.Match("유초등교육과 계획.hwp", office) == 1);
        Check("부서: 학교가 있으면 학교", OrgMatcher.Match("남성초 총무과 제출.hwp", office) == 5);
        Check("부서: 교육지원청만", OrgMatcher.Match("청주교육지원청 계획.hwp", office) == 0);
        Check("부서: '교육과정'은 교육과가 아님", OrgMatcher.Match("교육과정 계획.hwp", office) == -1 && OrgMatcher.Match("청주교육지원청 교육과정.hwp", office) == 0);
        var bureaus = new List<string> { "청주교육지원청", "교육국 유초등교육과", "행정국 총무과", "학교지원국 특수교육지원센터", "남성초" };
        Check("국: 과 이름만 있어도 찾음", OrgMatcher.Match("총무과 계획.hwp", bureaus) == 2 && OrgMatcher.Match("청주교육지원청 유초등교육과.hwp", bureaus) == 1);
        Check("국: 국 이름까지 적어도 찾음", OrgMatcher.Match("행정국 총무과 계획.hwp", bureaus) == 2 && OrgMatcher.Match("학교지원국_특수교육지원센터.hwp", bureaus) == 3);
        Check("국: 국 이름만으로는 찾지 않음", OrgMatcher.Match("행정국 계획.hwp", bureaus) == -1);
        Check("국: 학교가 있으면 학교", OrgMatcher.Match("남성초 총무과.hwp", bureaus) == 4);
        Check("부서: '교육과정' 뒤의 교육과", OrgMatcher.Match("교육과정 자료_교육과.hwp", office) == 2);
        var cheongju = new List<string> { "청주교육지원청", "교육국 중등교육과", "남성초", "청주중" };
        Check("부서: 지역+부서가 학교 이름으로 읽히지 않음", new[] { "청주 중등교육과", "청주-중등교육과", "청주_중등교육과", "청주중등교육과" }.All(f => OrgMatcher.Match(f + ".hwp", cheongju) == 1));
        Check("부서: 학교를 따로 적으면 학교", OrgMatcher.Match("청주중 중등교육과.hwp", cheongju) == 3 && OrgMatcher.Match("청주중_청주 중등교육과.hwp", cheongju) == 3);

        // 줄임말: 정식명칭, '학교'를 뺀 이름, 약칭이 모두 같아야 한다. 직제는 어느 쪽으로 적어도 된다.
        foreach (string[] p in new[] {
            new[] { "음성여자중", "음성여중" }, new[] { "청주여자고", "청주여고" }, new[] { "충주공업고", "충주공고" },
            new[] { "청주상업고", "청주상고" }, new[] { "청주농업고", "청주농고" }, new[] { "청주외국어고", "청주외고" },
            new[] { "충북예술고", "충북예고" }, new[] { "충북체육고", "충북체고" }, new[] { "충북체육중", "충북체중" },
            new[] { "청주여자상업고", "청주여상" } })
        {
            string level = p[0].EndsWith("중") ? "중학교" : "고등학교";
            string formal = p[0].Substring(0, p[0].Length - 1) + level;
            foreach (string written in new[] { formal, p[0], p[1] })
                foreach (string org in new[] { formal, p[1] })
                    Check("줄임말: 직제 " + org + ", 파일 " + written, OrgMatcher.Match(written + " 제출.hwp", new List<string> { org }) == 0);
        }
        var business = new List<string> { "청주여상" };
        Check("줄임말: 여자상고·여상고도 여상", OrgMatcher.Match("청주여자상고.hwp", business) == 0 && OrgMatcher.Match("청주여상고.hwp", business) == 0);
        var girls = new List<string> { "음성중", "음성여중" };
        Check("줄임말: 여중과 남녀공학 구분", OrgMatcher.Match("음성여자중학교.hwp", girls) == 1 && OrgMatcher.Match("음성중학교.hwp", girls) == 0);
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

    static void XlsxWriterTests(string dir)
    {
        var path = Path.Combine(dir, "쓰기.xlsx");
        var rows = new List<string[]> { new[]{"지역","기관"}, new[]{"A&B","<초> \"따\" '옴'"}, new[]{"청주","남성유"}, new[]{"","둘째 칸만"} };
        File.WriteAllText(path, "이전 파일");
        XlsxWriter.Write(path, rows);
        var read = XlsxReader.ReadRows(path);
        Check("xlsx 쓰기: 왕복", read.Count == rows.Count && read.Select((r, i) => r.SequenceEqual(rows[i])).All(ok => ok), string.Join("/", read.Select(r => string.Join("|", r))));
        using (var zip = ZipFile.OpenRead(path))
        {
            var names = zip.Entries.Select(e => e.FullName).ToList();
            Check("xlsx 쓰기: 필요한 부분", new[] { "[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/worksheets/sheet1.xml" }.All(names.Contains), string.Join(" ", names));
            using (var sr = new StreamReader(zip.GetEntry("xl/workbook.xml").Open()))
                Check("xlsx 쓰기: 시트 이름", sr.ReadToEnd().Contains("name=\"기관현황\""));
        }
        Check("xlsx 쓰기: 임시 파일 없음", !File.Exists(path + ".tmp"));
    }

    static void OrgDataTests(string dir)
    {
        XlsxWriterTests(dir);
        var rows = new List<string[]> {
            new[]{"지역","기관명","부서명"}, new[]{"청주","청주교육지원청","행정과"}, new[]{"청주","남성유"},
            new[]{"제천","제천학생회관"}, new[]{"제천","제천학생회관"}, new[]{"",""}, new[]{"청주","덕성유"} };
        var d = OrgData.FromRows(rows);
        Check("직제: 지역 순서는 처음 나온 순서", string.Join("|", d.Regions.Select(r => r.Name)) == "청주|제천");
        Check("직제: C열은 읽지 않음", string.Join("|", d.Find("청주").Orgs) == "청주교육지원청|남성유|덕성유");
        var blank = OrgData.FromRows(new[] { new[] { "지역", "기관(부서)" }, new[] { "", "머리초" },
            new[] { "청주", "청주교육지원청" }, new[] { "", "총무과" }, new[] { "" }, new[] { "", "남성유" }, new[] { "충주", "" }, new[] { "", "국원유" } });
        Check("직제: 빈 지역 칸은 윗줄의 지역", blank.ToTsv() == "청주\t청주교육지원청\n청주\t총무과\n청주\t남성유\n충주\t국원유\n", blank.ToTsv());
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
        Check("부서 끝말: 공통 데이터의 다섯 가지", new[] { "교육과", "학교지원센터", "감사담당관", "행정팀", "행정국" }.All(OrgData.IsDepartment));
        Check("부서 끝말: 기관은 부서가 아님", !new[] { "가교육지원청", "가초", "제천학생회관", "단양교육도서관" }.Any(OrgData.IsDepartment));
        Check("부서 끝말: 담당관도 부서로 찾음", OrgMatcher.Match("청주교육지원청 감사담당관 보고.hwp", new[] { "청주교육지원청", "감사담당관" }) == 1);
        var def = OrgData.LoadDefault();
        Check("기본 직제: 10개 지역", string.Join("|", def.Regions.Select(r => r.Name)) == "청주|충주|제천|보은|옥천|영동|진천|괴산증평|음성|단양");
        Check("기본 직제: 기관 412곳 + 부서 41곳", def.Regions.Sum(r => r.Orgs.Count) == 453);
        Check("기본 직제: 청주 부서", def.Find("청주").Orgs[1] == "교육국 유초등교육과" && def.Find("청주").Orgs[11] == "학교지원국 특수교육지원센터" && def.Find("청주").Orgs[12] == "남성유");
        Check("기본 직제: 청주 첫 기관", def.Find("청주").Orgs[0] == "청주교육지원청");
    }
    // "청주:가,나/충주:다" 꼴로 직제를 만든다.
    static OrgData Org(string spec)
    {
        var d = new OrgData();
        foreach (string part in spec.Split('/'))
        {
            string[] kv = part.Split(':');
            d.Regions.Add(new OrgRegion { Name = kv[0], Orgs = kv[1].Split(',').Where(o => o != "").ToList() });
        }
        return d;
    }

    static string Show(OrgData d)
    {
        return string.Join("/", d.Regions.Select(r => r.Name + ":" + string.Join(",", r.Orgs)));
    }

    static void CheckMerge(string name, string mine, string incoming, string baseline, string expected)
    {
        string got = Show(OrgData.Merge(Org(mine), Org(incoming), baseline == null ? null : Org(baseline)));
        Check("합치기: " + name, got == expected, got);
    }

    static void MergeTests()
    {
        CheckMerge("바로 앞 기관 뒤", "R:가,다", "R:가,나,다", "R:가,다", "R:가,나,다");
        CheckMerge("앞이 없으면 뒤 기관 앞", "R:다", "R:가,다", "R:다", "R:가,다");
        CheckMerge("연달아 새 기관이면 직제순 유지", "R:다", "R:가,나,다", "R:다", "R:가,나,다");
        CheckMerge("앞 기관이 내 목록에 없으면 더 앞", "R:가,라", "R:가,나,다,라", "R:가,나,라", "R:가,다,라");
        CheckMerge("겹치는 것이 없으면 맨 뒤", "R:x,y", "R:가,나", "R:", "R:x,y,가,나");
        CheckMerge("내 순서·추가는 그대로", "R:다,내것,가", "R:가,나,다", "R:가,다", "R:다,내것,가,나");
        CheckMerge("지운 기관은 되살리지 않음", "R:가", "R:가,나", "R:가,나", "R:가");
        CheckMerge("없어진 기관은 지우지 않음", "R:가,나", "R:가", "R:가,나", "R:가,나");
        CheckMerge("지운 지역은 새 기관이 있어도 되살리지 않음", "A:1", "A:1/B:2,3", "A:1/B:2", "A:1");
        CheckMerge("새 지역은 앞 지역 뒤", "A:1/C:3", "A:1/B:2/C:3", "A:1/C:3", "A:1/B:2/C:3");
        CheckMerge("새 지역은 앞이 없으면 뒤 지역 앞", "B:2", "A:1/B:2", "B:2", "A:1/B:2");
        CheckMerge("겹치는 지역이 없으면 맨 뒤", "X:9", "A:1", "X:9", "X:9/A:1");
        CheckMerge("기준이 없으면 내게 없는 것 모두", "A:가", "A:가,나/B:다", null, "A:가,나/B:다");
        var mine = Org("R:가"); var incoming = Org("R:가,나/S:다"); var baseline = Org("R:가");
        var merged = OrgData.Merge(mine, incoming, baseline);
        merged.Find("S").Orgs.Add("추가"); merged.Find("R").Orgs.Add("추가");
        Check("합치기: 입력은 바꾸지 않음", Show(mine) == "R:가" && Show(incoming) == "R:가,나/S:다" && Show(baseline) == "R:가");

        var oldOrg = Org("A:가,나/B:다"); var newOrg = Org("A:라,가/C:마");
        string added = string.Join("|", OrgData.Missing(newOrg, oldOrg));
        string removed = string.Join("|", OrgData.Missing(oldOrg, newOrg));
        Check("비교: 새 기관", added == "A · 라|C · 마", added);
        Check("비교: 없어진 기관", removed == "A · 나|B · 다", removed);
        Check("비교: 같음·순서 다름", Org("R:가,나").SameAs(Org("R:가,나")) && !Org("R:가,나").SameAs(Org("R:나,가")));

        var legacy = OrgData.LoadLegacyDefault();
        Check("1.0.0 기본 직제: 10개 지역 409곳", legacy.Regions.Count == 10 && legacy.Regions.Sum(r => r.Orgs.Count) == 409);
    }

    static void BaselineTests(string dir)
    {
        var p = Path.Combine(dir, "base", "orgs.xml"); var st = new OrgStore(p);
        Check("기준: 파일이 없으면 null", st.LoadBaseline() == null);
        st.Save(Org("R:가"));
        Check("기준: 처음 저장하면 현재 기본 직제", st.LoadBaseline().SameAs(OrgData.LoadDefault()) && Show(st.Load()) == "R:가");
        st.Save(Org("R:내것"), Org("R:기준/S:둘"));
        Check("기준: 내 직제와 함께 왕복", Show(new OrgStore(p).Load()) == "R:내것" && Show(new OrgStore(p).LoadBaseline()) == "R:기준/S:둘");
        st.Save(Org("R:고침"));
        Check("기준: 직제만 저장하면 기준 유지", Show(st.Load()) == "R:고침" && Show(st.LoadBaseline()) == "R:기준/S:둘");

        File.WriteAllText(p, "<orgs><region name=\"R\"><org>옛것</org></region></orgs>");
        Check("기준: 1.0.0 파일은 내 직제 그대로", Show(st.Load()) == "R:옛것");
        Check("기준: 1.0.0 파일의 기준은 1.0.0 기본 직제", st.LoadBaseline().SameAs(OrgData.LoadLegacyDefault()));
        st.Save(Org("R:옛것,새것"));
        Check("기준: 1.0.0 파일을 저장해도 1.0.0 기준", st.LoadBaseline().SameAs(OrgData.LoadLegacyDefault()) && Show(st.Load()) == "R:옛것,새것");

        File.WriteAllText(p, "망가짐");
        bool loadThrew = false; try { st.LoadBaseline(); } catch (InvalidDataException) { loadThrew = true; }
        Check("기준: 망가진 파일은 InvalidDataException", loadThrew);
        bool saveThrew = false; try { st.Save(Org("R:가")); } catch (InvalidDataException) { saveThrew = true; }
        bool save2Threw = false; try { st.Save(Org("R:가"), Org("R:가")); } catch (InvalidDataException) { save2Threw = true; }
        Check("기준: 망가진 파일은 덮어쓰지 않음", saveThrew && save2Threw && File.ReadAllText(p) == "망가짐");
    }

    static void StoreTests(string dir)
    {
        MergeTests();
        BaselineTests(dir);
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
