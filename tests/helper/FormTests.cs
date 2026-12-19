using System;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using FileRenamer;

static partial class Tests
{
    // 화면 밖에 띄워 사용자의 작업을 가리지 않는다.
    static void ShowOffscreen(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.ShowInTaskbar = false;
        form.Show();
    }

    static void FormTests(string dir)
    {
        string src = Path.Combine(dir, "src");
        Directory.CreateDirectory(src);
        File.WriteAllText(Path.Combine(src, "계획서_덕성유.hwp"), "덕성");
        File.WriteAllText(Path.Combine(src, "남성유치원 계획서.hwp"), "남성");

        var form = new MainForm(new OrgStore(Path.Combine(dir, "orgs.xml")), Path.Combine(dir, "settings.xml"));
        form.Confirm = _ => true; string said = null, warned = null; form.Notify = m => said = m; form.NotifyError = m => warned = m; ShowOffscreen(form);
        form.Model.AddPaths(new[]{ Path.Combine(src, "계획서_덕성유.hwp"), Path.Combine(src, "남성유치원 계획서.hwp") });
        Check("화면: 표 줄 수", form.Grid.VirtualListSize == 2);
        Rectangle row0 = form.Grid.GetItemRect(0);
        Check("화면: 첫 줄 위(머리글)에 놓으면 맨 앞", form.Grid.GetItemAt(5, 1) == null && row0.Top > 1 && form.DropIndex(new Point(5, 1)) == 0, row0 + " → " + form.DropIndex(new Point(5, 1)));
        Check("화면: 마지막 줄 아래에 놓으면 맨 뒤", form.DropIndex(new Point(5, form.Grid.ClientSize.Height - 2)) == 2);
        Check("화면: 첫 줄 위쪽 절반이면 그 앞", form.DropIndex(new Point(5, row0.Top + 1)) == 0 && form.DropIndex(new Point(5, row0.Bottom - 1)) == 1);
        form.FindBox.Text = "계획서"; form.WithBox.Text = "결과"; form.DoReplace();
        Check("화면: 교체 미리보기", form.Model.Items[0].NewName == "결과_덕성유.hwp" && File.Exists(Path.Combine(src, "계획서_덕성유.hwp")));
        form.RegionBox.SelectedItem = "청주"; form.DoNumber();
        Check("화면: 직제순 번호", form.Model.Items[0].NewName.StartsWith("01_") && form.Model.Items[0].MatchedOrg == "남성유", form.Model.Items[0].NewName);
        form.TargetSelected.Checked = true; form.Grid.SelectedIndices.Clear(); form.DoClear();
        Check("화면: 선택 없으면 아무것도 안 함", form.Status.Text.Contains("선택한 파일이 없습니다.") && form.Model.Items[0].NewName.StartsWith("01_"), form.Status.Text);
        form.TargetAll.Checked = true;
        form.DoApply();
        Check("화면: 실제 적용", said == "완료했습니다." && File.Exists(Path.Combine(src, "01_남성유치원 결과.hwp")) && File.Exists(Path.Combine(src, "02_결과_덕성유.hwp")) && !File.Exists(Path.Combine(src, "계획서_덕성유.hwp")), said);
        Check("화면: 상태 줄", form.Status.Text.StartsWith("2개 · 바뀜 0 · 옮김 0 · 문제 0"), form.Status.Text);
        form.Model.Sort(SortColumn.CurrentName, false); form.Model.Sort(SortColumn.CurrentName, true);   // 목록을 바꿔도 적용 되돌리기는 남는다
        Check("화면: 목록을 바꿔도 적용 되돌리기 켜짐", form.Model.CanUndo && form.Model.HasLastApplied);
        form.DoUndoApply(); Check("화면: 적용 되돌리기", said == "되돌렸습니다." && File.Exists(Path.Combine(src, "계획서_덕성유.hwp")) && File.Exists(Path.Combine(src, "남성유치원 계획서.hwp")), said);
        warned = null; form.DoUndoApply();
        Check("화면: 되돌릴 적용 없음", said == "되돌릴 적용이 없습니다." && warned == null, said);

        // 문제가 있으면 적용하지 않고 문제 수를 보여 준다
        form.Model.Items[0].SetNewName("a:b.hwp"); said = null; warned = null; form.DoApply();
        Check("화면: 문제가 있으면 적용 안 함(경고)", said == null && warned != null && warned.StartsWith("적용할 수 없습니다. 문제 1건:\n") && warned.Contains(": 쓸 수 없는 문자") && form.Status.Text.Contains("문제 1")
            && File.Exists(Path.Combine(src, "남성유치원 계획서.hwp")), said + " / " + warned + " / " + form.Status.Text);
        form.DoExtension(); // 목록이 바뀌면 문제 표시를 지운다
        Check("화면: 목록이 바뀌면 문제 표시 지움", form.Status.Text.Contains("문제 0"), form.Status.Text);
        form.Model.ResetNames(); form.DoApply();
        Check("화면: 바꿀 파일 없음", said == "바꿀 파일이 없습니다.", said);
        form.MoveBox.Checked = true; form.MoveDir = ""; form.DoApply();
        Check("화면: 옮길 폴더 없음", said == "옮길 폴더를 고르세요.", said);
        form.MoveBox.Checked = false;

        form.AddBox.Text = "새_"; form.DoAdd(true);
        form.ExtBox.Text = ".txt"; form.DoExtension();
        Check("화면: 앞에 추가·확장자", form.Model.Items[0].NewName == "새_남성유치원 계획서.txt", form.Model.Items[0].NewName);
        form.DoKeepDigits();
        Check("화면: 숫자 남기기", form.Model.Items[0].NewStem == "", form.Model.Items[0].NewName);


        // 적용이 실패해 되돌리지 못한 파일이 생기면, 그 전 적용은 더 이상 되돌리지 않는다(다른 파일을 옮길 수 있으므로)
        form.Model.ResetNames(); form.Model.Items[0].SetNewName("먼저.hwp"); form.DoApply();
        Check("화면: 실패 전 적용", said == "완료했습니다." && form.Model.HasLastApplied, said);
        string orig0 = form.Model.Items[0].FullPath, orig1 = form.Model.Items[1].FullPath;
        form.Model.Items[0].SetNewName("둘째.hwp"); form.Model.Items[1].SetNewName("셋째.hwp");
        string final1 = Path.Combine(src, "셋째.hwp");
        Action<string, string> realMove = Applier.MoveFile;
        Applier.MoveFile = (a, b) => { if (b == final1 || b == orig0) throw new IOException("막힘"); realMove(a, b); };
        said = null; warned = null;
        try { form.DoApply(); }
        finally { Applier.MoveFile = realMove; }
        Check("화면: 되돌리지 못한 파일이 생기면 알림", said == null && warned != null && warned.Contains("원래대로 돌리지 못한 파일") && warned.Contains("이전 적용은 더 이상 되돌릴 수 없습니다."), warned);
        Check("화면: 되돌리지 못한 파일이 생기면 적용 되돌리기 끔", !form.Model.HasLastApplied);
        form.DoUndoApply();
        Check("화면: 그 뒤 적용 되돌리기 없음", said == "되돌릴 적용이 없습니다." && File.Exists(orig1), said);

        form.RegionBox.SelectedItem = "단양"; form.Close();
        Check("화면: 닫을 때 설정 저장", Settings.Load(Path.Combine(dir, "settings.xml")).Region == "단양");

        // 망가진 직제 파일: 알리고 기본 직제로 시작하며, 파일은 덮어쓰지 않는다
        string orgs = Path.Combine(dir, "broken.xml");
        File.WriteAllText(orgs, "망가진 파일");
        var broken = new MainForm(new OrgStore(orgs), Path.Combine(dir, "settings.xml"));
        said = null; broken.Notify = m => said = m; ShowOffscreen(broken);
        Check("화면: 망가진 직제 파일은 알리고 기본 직제", said != null && said.Contains("읽지 못했습니다") && broken.RegionBox.Items.Contains("청주")
            && (string)broken.RegionBox.SelectedItem == "단양", said);
        broken.Close();
        Check("화면: 망가진 직제 파일은 그대로", File.ReadAllText(orgs) == "망가진 파일");

        // 직제 편집: 고른 지역이 없어지면 첫 지역을 고르고 orgs.xml을 쓴다
        string orgPath = Path.Combine(dir, "edit_orgs.xml");
        var ef = new MainForm(new OrgStore(orgPath), Path.Combine(dir, "edit_settings.xml"));
        ef.Notify = m => { }; ShowOffscreen(ef);
        ef.RegionBox.SelectedItem = "단양";
        ef.EditOrgs = d => { var c = d.Clone(); c.Regions.RemoveAll(r => r.Name == "단양"); return c; };
        ef.DoEditOrgs();
        Check("화면: 직제 편집 후 지역 상자 갱신", ef.RegionBox.Items.Count == 9 && !ef.RegionBox.Items.Contains("단양") && (string)ef.RegionBox.SelectedItem == "청주");
        Check("화면: 직제 편집 후 orgs.xml 저장", File.Exists(orgPath) && new OrgStore(orgPath).Load().Regions.Count == 9);
        ef.RegionBox.SelectedItem = "충주"; ef.EditOrgs = d => null; ef.DoEditOrgs();
        Check("화면: 직제 편집 취소는 그대로", ef.RegionBox.Items.Count == 9 && (string)ef.RegionBox.SelectedItem == "충주");
        ef.EditOrgs = d => { var c = d.Clone(); c.Find("충주").Orgs.Add("새기관"); return c; }; ef.DoEditOrgs();
        Check("화면: 고른 지역이 남아 있으면 유지", (string)ef.RegionBox.SelectedItem == "충주");
        ef.Close();

        // 직제를 저장하지 못해도 이번에는 편집한 직제를 쓰고, 저장하지 못했다고 알린다
        string dirAsOrgs = Path.Combine(dir, "orgs_is_dir.xml");
        Directory.CreateDirectory(dirAsOrgs);
        var sf = new MainForm(new OrgStore(dirAsOrgs), Path.Combine(dir, "save_settings.xml"));
        string sfWarn = null; sf.Notify = m => { }; sf.NotifyError = m => sfWarn = m; ShowOffscreen(sf);
        sf.RegionBox.SelectedItem = "단양";
        sf.EditOrgs = d => { var c = d.Clone(); c.Regions.RemoveAll(r => r.Name == "단양"); return c; };
        sf.DoEditOrgs();
        Check("화면: 직제 저장 실패해도 이번에는 편집한 직제", sfWarn != null && sfWarn.Contains("저장하지 못했습니다") && sf.RegionBox.Items.Count == 9
            && !sf.RegionBox.Items.Contains("단양") && (string)sf.RegionBox.SelectedItem == "청주", sfWarn);
        sf.Close();

        // 내용이 망가진 직제 파일: 직접 저장하면 옆으로 옮기고 새로 저장한 뒤 옮긴 곳을 알린다
        string brokenDir = Path.Combine(dir, "broken_save");
        Directory.CreateDirectory(brokenDir);
        string brokenSave = Path.Combine(brokenDir, "orgs.xml");
        File.WriteAllText(brokenSave, "망가진 파일");
        var bs = new MainForm(new OrgStore(brokenSave), Path.Combine(dir, "save_settings.xml"));
        string bsSaid = null, bsWarn = null; bs.Notify = m => { }; ShowOffscreen(bs);
        bs.Notify = m => bsSaid = m; bs.NotifyError = m => bsWarn = m;
        bs.EditOrgs = d => d.Clone(); bs.DoEditOrgs();
        string[] aside = Directory.GetFiles(brokenDir, "orgs.broken-*.xml");
        Check("화면: 망가진 직제 파일은 옮겨 두고 저장", aside.Length == 1 && File.ReadAllText(aside[0]) == "망가진 파일"
            && Regex.IsMatch(Path.GetFileName(aside[0]), @"^orgs\.broken-\d{8}-\d{6}\.xml$")
            && new OrgStore(brokenSave).Load().SameAs(OrgData.LoadDefault()) && new OrgStore(brokenSave).LoadBaseline().SameAs(OrgData.LoadDefault()));
        Check("화면: 옮긴 곳을 알림", bsWarn == null && bsSaid != null && aside.Length == 1 && bsSaid.Contains(aside[0]), bsWarn + " / " + bsSaid);
        bsSaid = null; bs.DoEditOrgs();
        Check("화면: 다음 저장은 알림 없음", bsSaid == null && bsWarn == null && Directory.GetFiles(brokenDir, "orgs.broken-*.xml").Length == 1);

        // 옮긴 뒤 저장에 실패해도 옮긴 곳을 알린다
        File.WriteAllText(brokenSave, "망가진 파일");
        Directory.CreateDirectory(brokenSave + ".tmp");
        bs.DoEditOrgs();
        Check("화면: 옮기고 저장에 실패해도 옮긴 곳을 알림", bsWarn != null && bsWarn.Contains("저장하지 못했습니다") && bsWarn.Contains("orgs.broken-")
            && Directory.GetFiles(brokenDir, "orgs.broken-*.xml").Length == 2, bsWarn);
        Directory.Delete(brokenSave + ".tmp");

        // 잠긴 파일은 옮기지도 덮어쓰지도 않고 알린다
        File.WriteAllText(brokenSave, "망가진 파일");
        bsWarn = null;
        using (new FileStream(brokenSave, FileMode.Open, FileAccess.Read, FileShare.None))
            bs.DoEditOrgs();
        Check("화면: 잠긴 직제 파일은 그대로", bsWarn != null && bsWarn.Contains("저장하지 못했습니다") && File.ReadAllText(brokenSave) == "망가진 파일"
            && Directory.GetFiles(brokenDir, "orgs.broken-*.xml").Length == 2, bsWarn);
        bs.Close();

        // 저장한 창 크기가 화면보다 크면 화면 작업 영역에 맞춘다
        string bigPath = Path.Combine(dir, "big_settings.xml");
        var big = new Settings(); big.Width = 20000; big.Height = 20000; big.Save(bigPath);
        using (var bf = new MainForm(new OrgStore(Path.Combine(dir, "big_orgs.xml")), bigPath))
        {
            Rectangle wa = Screen.FromPoint(Control.MousePosition).WorkingArea;
            Check("화면: 창 크기는 화면 작업 영역 이하", bf.Width <= Math.Max(800, wa.Width) && bf.Height <= Math.Max(600, wa.Height) && bf.Width >= 800 && bf.Height >= 600,
                bf.Size + " / " + wa);
        }

        OrgUpdateTests(dir);
    }

    static void OrgUpdateTests(string dir)
    {
        OrgData old = OrgData.FromTsv("청주\t가\n청주\t다\n충주\t라\n");
        OrgData latest = OrgData.FromTsv("청주\t가\n청주\t나\n청주\t다\n충주\t라\n");
        OrgData mine = OrgData.FromTsv("청주\t다\n청주\t가\n충주\t라\n충주\t내기관\n");
        int asked = 0, n = 0;
        string said = null, warned = null, added = null, removed = null;
        bool orderOnly = false;
        var answer = OrgUpdateChoice.Later;
        // 경우마다 새 폴더에 직제 파일을 만들고(saved가 null이면 파일 없음) 창을 띄운다.
        Func<OrgData, OrgData, string> make = (saved, baseline) =>
        {
            string d = Path.Combine(dir, "update" + (++n));
            Directory.CreateDirectory(d);
            string p = Path.Combine(d, "orgs.xml");
            if (saved != null) new OrgStore(p).Save(saved, baseline);
            return p;
        };
        Func<string, MainForm> open = p =>
        {
            var f = new MainForm(new OrgStore(p), Path.Combine(Path.GetDirectoryName(p), "settings.xml"));
            f.Notify = m => said = m; f.NotifyError = m => warned = m;
            f.CurrentDefault = () => latest.Clone();
            f.AskOrgUpdate = (a, r, o) => { asked++; orderOnly = o; added = string.Join(",", a); removed = string.Join(",", r); return answer; };
            ShowOffscreen(f);
            asked = 0; said = null; warned = null;
            return f;
        };
        Func<string, string[]> backups = p => Directory.GetFiles(Path.GetDirectoryName(p), "orgs.backup*");

        string path = make(null, null);
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 저장한 적 없으면 묻지 않음", asked == 0 && !File.Exists(path));
        }

        path = make(mine, latest);
        string before = File.ReadAllText(path);
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 기준이 기본과 같으면 묻지 않음", asked == 0 && File.ReadAllText(path) == before);
        }

        path = make(latest, old);
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 내 직제가 새 기본과 같으면 기준만 갱신", asked == 0 && said == null && new OrgStore(path).Load().SameAs(latest)
                && new OrgStore(path).LoadBaseline().SameAs(latest) && backups(path).Length == 0, said);
        }

        path = make(mine, old);
        before = File.ReadAllText(path);
        using (var f = open(path))
        {
            answer = OrgUpdateChoice.Later;
            f.CheckOrgUpdate(); f.CheckOrgUpdate();
            Check("직제 업데이트: 나중에는 그대로 두고 다시 물음", asked == 2 && added == "청주 · 나" && removed == "" && File.ReadAllText(path) == before
                && backups(path).Length == 0, asked + " / " + added + " / " + removed);
            f.EditOrgs = d => d.Clone(); f.DoEditOrgs(); f.CheckOrgUpdate();
            Check("직제 업데이트: 답하지 않고 편집 저장해도 다시 물음", asked == 3);
        }

        path = make(mine, old);
        using (var f = open(path))
        {
            answer = OrgUpdateChoice.Keep;
            f.CheckOrgUpdate(); f.CheckOrgUpdate();
            Check("직제 업데이트: 내 직제 유지", asked == 1 && said == null && new OrgStore(path).Load().SameAs(mine) && new OrgStore(path).LoadBaseline().SameAs(latest), said);
        }

        path = make(mine, old);
        before = File.ReadAllText(path);
        using (var f = open(path))
        {
            answer = OrgUpdateChoice.AddNew;
            f.RegionBox.SelectedItem = "충주";
            f.CheckOrgUpdate();
            OrgData now = new OrgStore(path).Load();
            Check("직제 업데이트: 새 기관만 추가", asked == 1 && warned == null && said == "새 기관 1곳을 추가했습니다." && now.SameAs(OrgData.Merge(mine, latest, old)) && now.Find("청주").Orgs.Contains("나")
                && now.Find("충주").Orgs.Contains("내기관") && new OrgStore(path).LoadBaseline().SameAs(latest), said + " / " + now.ToTsv());
            Check("직제 업데이트: 추가 전 백업, 고른 지역 유지", backups(path).Length == 1 && File.ReadAllText(backups(path)[0]) == before && (string)f.RegionBox.SelectedItem == "충주");
        }

        path = make(OrgData.FromTsv("옛지역\t마\n"), old);
        before = File.ReadAllText(path);
        using (var f = open(path))
        {
            answer = OrgUpdateChoice.Replace;
            f.CheckOrgUpdate();
            Check("직제 업데이트: 새 직제로 바꾸고 백업", said == null && new OrgStore(path).Load().SameAs(latest) && new OrgStore(path).LoadBaseline().SameAs(latest)
                && backups(path).Length == 1 && File.ReadAllText(backups(path)[0]) == before && warned == null, said);
            Check("직제 업데이트: 지역 상자 새로 채움", f.RegionBox.Items.Count == 2 && (string)f.RegionBox.SelectedItem == "청주");
        }

        path = make(null, null);
        File.WriteAllText(path, "망가진 파일");
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 망가진 파일은 묻지도 덮어쓰지도 않음", asked == 0 && File.ReadAllText(path) == "망가진 파일");
        }

        path = make(mine, old);
        before = File.ReadAllText(path);
        using (var f = open(path))
        {
            File.WriteAllText(path, "망가진 파일"); // 켠 뒤에 망가진 경우
            f.CheckOrgUpdate();
            Check("직제 업데이트: 켠 뒤 망가진 파일도 그대로", asked == 0 && File.ReadAllText(path) == "망가진 파일");
        }

        // 다음 업데이트의 백업은 앞선 백업을 덮어쓰지 않는다
        path = make(mine, old);
        string firstContent = File.ReadAllText(path);
        new OrgStore(path).Backup();
        new OrgStore(path).Save(latest, old);
        string secondContent = File.ReadAllText(path);
        new OrgStore(path).Backup(); new OrgStore(path).Backup();
        var kept = backups(path).Select(p => File.ReadAllText(p)).ToList();
        Check("백업: 덮어쓰지 않음", kept.Count == 3 && kept.Count(c => c == firstContent) == 1 && kept.Count(c => c == secondContent) == 2
            && backups(path).All(p => Regex.IsMatch(Path.GetFileName(p), @"^orgs\.backup-\d{8}-\d{6}(-\d+)?\.xml$")), string.Join(" ", backups(path)));

        // 저장 실패(같은 이름의 폴더로 막음)와 백업 실패(파일 잠금)
        path = make(OrgData.FromTsv("옛지역\t마\n"), old);
        before = File.ReadAllText(path);
        Directory.CreateDirectory(path + ".tmp");
        using (var f = open(path))
        {
            answer = OrgUpdateChoice.Replace;
            f.CheckOrgUpdate();
            Check("직제 업데이트: 저장이 막히면 경고하고 바꾸지 않음", said == null && warned != null && warned.Contains("저장하지 못했습니다") && File.ReadAllText(path) == before
                && f.RegionBox.Items.Count == 1 && (string)f.RegionBox.SelectedItem == "옛지역", said + " / " + warned);
        }
        path = make(OrgData.FromTsv("옛지역\t마\n"), old);
        before = File.ReadAllText(path);
        using (var f = open(path))
        {
            FileStream held = null;
            f.AskOrgUpdate = (a, r, o) => { held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None); return OrgUpdateChoice.Replace; };
            f.CheckOrgUpdate();
            held.Dispose();
            Check("직제 업데이트: 백업이 막히면 경고하고 바꾸지 않음", said == null && warned != null && warned.Contains("저장하지 못했습니다") && File.ReadAllText(path) == before
                && backups(path).Length == 0 && (string)f.RegionBox.SelectedItem == "옛지역", said + " / " + warned);
        }

        path = make(latest, old);
        before = File.ReadAllText(path);
        Directory.CreateDirectory(path + ".tmp");
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 기준만 갱신하다 실패해도 알림", warned != null && File.ReadAllText(path) == before, said);
        }

        // 선택창의 새 기관은 '새 기관만 추가'가 실제로 넣는 것
        path = make(OrgData.FromTsv("청주\t가\n청주\t다\n"), old);   // 충주를 지운 사용자
        OrgData wasLatest = latest;
        latest = OrgData.FromTsv("청주\t가\n청주\t나\n청주\t다\n충주\t라\n충주\t마\n");
        using (var f = open(path))
        {
            answer = OrgUpdateChoice.Later;
            f.CheckOrgUpdate();
            Check("직제 업데이트: 지운 지역의 새 기관은 세지 않음", asked == 1 && added == "청주 · 나" && !orderOnly, added);
        }
        path = make(OrgData.FromTsv("청주\t가\n청주\t나\n청주\t다\n"), old);   // 새 기관을 이미 넣은 사용자
        latest = wasLatest;
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 추가할 것이 없어도 순서 변경은 아님", asked == 1 && added == "" && removed == "" && !orderOnly, added + " / " + orderOnly);
        }
        path = make(mine, OrgData.FromTsv("청주\t다\n청주\t나\n청주\t가\n충주\t라\n"));
        using (var f = open(path))
        {
            f.CheckOrgUpdate();
            Check("직제 업데이트: 기본 직제의 순서만 바뀜", asked == 1 && orderOnly);
        }

        using (var u = new OrgUpdateForm(new string[0], new string[0], false))
        {
            ShowOffscreen(u);
            Check("직제 선택창: 추가할 새 기관 없음", u.Summary.Text == "추가할 새 기관이 없습니다." && !u.DetailButton.Visible, u.Summary.Text);
        }
        using (var u = new OrgUpdateForm(new[] { "청주 · 나" }, new[] { "충주 · 마", "충주 · 바" }, false))
        {
            ShowOffscreen(u);
            Check("직제 선택창: 기본은 새 기관만 추가", u.AddRadio.Checked && u.Choice == OrgUpdateChoice.Later && u.Summary.Text == "새 기관 1곳 · 없어진 기관 2곳", u.Summary.Text);
            Check("직제 선택창: 자세히는 접혀 있음", !u.DetailBox.Visible && u.DetailBox.ReadOnly);
            int height = u.Height;
            u.DetailButton.PerformClick();
            Check("직제 선택창: 자세히 펼침", u.DetailBox.Visible && u.Height > height && u.DetailBox.Text.Contains("청주 · 나") && u.DetailBox.Text.Contains("충주 · 바"), u.DetailBox.Text);
            u.Close();
            Check("직제 선택창: 닫으면 나중에", u.Choice == OrgUpdateChoice.Later);
        }
        using (var u = new OrgUpdateForm(new string[0], new string[0], true))
        {
            ShowOffscreen(u);
            Check("직제 선택창: 순서만 바뀜", u.Summary.Text == "기관 순서가 바뀌었습니다." && !u.DetailButton.Visible, u.Summary.Text);
            u.ReplaceRadio.Checked = true;
            ((Button)u.CancelButton).PerformClick();
            Check("직제 선택창: 나중에(Esc) 버튼", u.Choice == OrgUpdateChoice.Later && !u.Visible);
        }
        foreach (OrgUpdateChoice want in new[] { OrgUpdateChoice.AddNew, OrgUpdateChoice.Keep, OrgUpdateChoice.Replace })
            using (var u = new OrgUpdateForm(new string[0], new string[0], true))
            {
                ShowOffscreen(u);
                (want == OrgUpdateChoice.Keep ? u.KeepRadio : want == OrgUpdateChoice.Replace ? u.ReplaceRadio : u.AddRadio).Checked = true;
                ((Button)u.AcceptButton).PerformClick();
                Check("직제 선택창: 확인 " + want, u.Choice == want && !u.Visible);
            }
    }

    // 시험 프로그램 'screen' 인자: 예시 파일을 넣고 번호까지 붙인 화면을 dist/test/screen.png로 저장한다.
    static void ScreenShot()
    {
        string dir = NewTempDir();
        // 예시 파일은 저장소 안의 dist/test/예시 폴더에 둔다(폴더 열에 사용자 경로가 보이지 않게).
        string here = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string src = Path.Combine(here, "예시 폴더");
        if (Directory.Exists(src)) Directory.Delete(src, true);
        try
        {
            Directory.CreateDirectory(src);
            string[] names = { "계획서_남성초.hwp", "덕성유치원 계획서.hwp", "계획서(오타).hwp", "청주중앙초_계획서.hwpx",
                "계획서-산남유.pdf", "운영계획서 청주교육지원청.hwp", "계획서_서원유 최종.hwp", "계획서 동남유.hwp" };
            foreach (string n in names) File.WriteAllText(Path.Combine(src, n), "x");
            var form = new MainForm(new OrgStore(Path.Combine(dir, "orgs.xml")), Path.Combine(dir, "settings.xml"));
            form.Confirm = _ => true; form.Notify = m => { }; form.NotifyError = m => { };
            form.Icon = new Icon(Path.Combine(here, "..", "..", "file_renamer.ico"));
            form.Width = 1180;   // 열이 모두 보이게
            ShowOffscreen(form);
            form.Model.AddPaths(new[]{ src });
            form.FindBox.Text = "계획서"; form.WithBox.Text = "결과"; form.DoReplace();
            form.DoNumber();
            form.Grid.SelectedIndices.Add(1);
            form.Tabs.SelectedIndex = 4;
            Application.DoEvents();
            using (var shot = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(shot, new Rectangle(0, 0, form.Width, form.Height));
                shot.Save(Path.Combine(here, "screen.png"));
            }
            form.Close();

            var ed = new OrgEditorForm(OrgData.LoadDefault());
            ShowOffscreen(ed);
            ed.Regions.SelectedIndex = 0;
            Application.DoEvents();
            using (var shot = new Bitmap(ed.Width, ed.Height))
            {
                ed.DrawToBitmap(shot, new Rectangle(0, 0, ed.Width, ed.Height));
                shot.Save(Path.Combine(here, "editor.png"));
            }
            ed.Close();
        }
        finally
        {
            Directory.Delete(dir, true);
            if (Directory.Exists(src)) Directory.Delete(src, true);
        }
    }
}
