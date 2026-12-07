using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FileRenamer;

static partial class Tests
{
    static void OrgEditorTests(string dir)
    {
        var ed = new OrgEditorForm(OrgData.LoadDefault()); ed.Confirm = _ => true; ed.Notify = m => { }; ShowOffscreen(ed);
        ed.AddRegion("고교"); ed.AddOrgs("청주고\r\n\r\n 충주고 \r\n청주고");
        Check("편집: 지역 추가·여러 줄 붙여넣기", ed.Regions.Items.Count == 11 && string.Join("|", ed.Orgs.Items.Cast<string>()) == "청주고|충주고");
        ed.Orgs.SelectedIndices.Clear(); ed.Orgs.SelectedIndex = 1; ed.MoveOrgs(-1); Check("편집: 기관 위로", (string)ed.Orgs.Items[0] == "충주고");
        ed.MoveOrgs(-1); Check("편집: 맨 위에서 더 위로는 그대로", (string)ed.Orgs.Items[0] == "충주고");
        ed.MoveOrgs(1); Check("편집: 기관 아래로", (string)ed.Orgs.Items[1] == "충주고");
        ed.AddRegion("고교"); Check("편집: 같은 지역 거부", ed.Regions.Items.Count == 11);
        ed.AddRegion("  "); Check("편집: 빈 이름 지역 거부", ed.Regions.Items.Count == 11);
        ed.RenameRegion("고등"); Check("편집: 지역 이름 바꾸기", (string)ed.Regions.Items[10] == "고등");
        ed.RenameRegion("청주"); Check("편집: 다른 지역과 같은 이름으로 바꾸기 거부", (string)ed.Regions.Items[10] == "고등");
        ed.Orgs.SelectedIndex = 0; ed.EditOrg("청주고등"); Check("편집: 기관 고치기", (string)ed.Orgs.Items[0] == "청주고등");
        ed.EditOrg("충주고"); Check("편집: 같은 지역의 다른 기관과 같은 이름 거부", (string)ed.Orgs.Items[0] == "청주고등");
        ed.Orgs.SelectedIndices.Clear(); ed.Orgs.SelectedIndices.Add(0); ed.Orgs.SelectedIndices.Add(1); ed.DeleteOrgs();
        Check("편집: 기관 여러 개 삭제", ed.Orgs.Items.Count == 0);
        ed.MoveRegion(-1); Check("편집: 지역 위로", (string)ed.Regions.Items[9] == "고등" && (string)ed.Regions.Items[10] == "단양");
        ed.DeleteRegion(); Check("편집: 지역 삭제", ed.Regions.Items.Count == 10 && !ed.Regions.Items.Contains("고등"));
        var x = Path.Combine(dir, "편집.xlsx"); MakeXlsx(x, "Sheet1", new[]{ new[]{"지역","기관"}, new[]{"가","가초"} });
        ed.ShowImportGuide = () => true; ed.AskImportMode = n => OrgImportChoice.Replace;
        ed.PickXlsx = () => x; ed.ImportXlsx(); Check("편집: 엑셀에서 불러오기", ed.Regions.Items.Count == 1 && (string)ed.Orgs.Items[0] == "가초");
        string said = null; ed.Notify = m => said = m;
        File.WriteAllText(Path.Combine(dir, "가짜.xlsx"), "not zip");
        ed.PickXlsx = () => Path.Combine(dir, "가짜.xlsx"); ed.ImportXlsx();
        Check("편집: 엑셀 오류는 알리고 그대로", said != null && said.Contains("엑셀") && ed.Regions.Items.Count == 1, said);
        said = null; ed.PickXlsx = () => Path.Combine(dir, "열림.xlsx"); File.Copy(x, Path.Combine(dir, "열림.xlsx"));
        using (new FileStream(Path.Combine(dir, "열림.xlsx"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            ed.ImportXlsx();
        Check("편집: 엑셀에서 열려 있으면 안내", said == "엑셀에서 열려 있으면 닫고 다시 시도해 주세요." && ed.Regions.Items.Count == 1, said);
        ed.ResetDefault(); ed.SaveAndClose(); Check("편집: 기본값으로 후 저장", ed.Result != null && ed.Result.Regions.Count == 10);

        OrgImportTests(dir);
        OrgNameCleanTests(dir);
        OrgOwnerTests();

        var src = OrgData.LoadDefault();
        var ed2 = new OrgEditorForm(src); ed2.Confirm = _ => true; ShowOffscreen(ed2);
        ed2.AddRegion("새"); ed2.Close();
        Check("편집: 닫기만 하면 결과 없음, 원본 그대로", ed2.Result == null && src.Regions.Count == 10);

        var ed3 = new OrgEditorForm(OrgData.LoadDefault()); ShowOffscreen(ed3);
        ed3.Regions.SelectedIndex = ed3.Regions.Items.IndexOf("청주");
        var orgs = ed3.Orgs;
        Func<string> picked = () => string.Join(",", orgs.SelectedIndices.Cast<int>());
        Func<int, bool> visible = i => i >= orgs.TopIndex && (i - orgs.TopIndex + 1) * orgs.ItemHeight <= orgs.ClientSize.Height;
        // 여러 줄 선택 목록에서 SelectedIndex 대입은 선택을 더하므로, 먼저 비운다.
        Action<int, int> look = (top, sel) => { orgs.SelectedIndices.Clear(); orgs.TopIndex = top; orgs.SelectedIndex = sel; };
        orgs.SelectedIndex = 20; ed3.AddOrgs("새1\n새2");
        Check("편집: 고른 기관 아래에 추가", (string)orgs.Items[21] == "새1" && (string)orgs.Items[22] == "새2" && picked() == "21,22", picked());
        ed3.AddOrgs("새3");
        Check("편집: 이어서 추가하면 그 아래", (string)orgs.Items[23] == "새3" && picked() == "23", picked());
        orgs.SelectedIndices.Clear(); ed3.AddOrgs("끝");
        int last = orgs.Items.Count - 1;
        Check("편집: 선택이 없으면 맨 끝에 추가하고 보임", (string)orgs.Items[last] == "끝" && picked() == last.ToString() && visible(last), picked() + " top " + orgs.TopIndex);
        look(90, 100); ed3.MoveOrgs(-1);
        Check("편집: 위로 옮겨도 보던 위치 유지", orgs.TopIndex == 90 && picked() == "99", picked() + " top " + orgs.TopIndex);
        look(90, 90); ed3.MoveOrgs(-1);
        Check("편집: 화면 위로 벗어나면 따라감", orgs.TopIndex == 89 && picked() == "89", picked() + " top " + orgs.TopIndex);
        int bottom = 90 + orgs.ClientSize.Height / orgs.ItemHeight - 1;
        look(90, bottom); ed3.MoveOrgs(1);
        Check("편집: 화면 아래로 벗어나면 따라감", orgs.TopIndex == 91 && picked() == (bottom + 1).ToString(), picked() + " top " + orgs.TopIndex);
        look(90, 100); ed3.DeleteOrgs();
        Check("편집: 삭제 뒤 보던 위치 유지", orgs.TopIndex == 90 && picked() == "100", picked() + " top " + orgs.TopIndex);
        ed3.EditOrg("고침");
        Check("편집: 고치기 뒤 보던 위치 유지", orgs.TopIndex == 90 && (string)orgs.Items[100] == "고침", "top " + orgs.TopIndex);
        look(90, 100); int count = orgs.Items.Count; ed3.AddOrgs((string)orgs.Items[0] + "\n" + (string)orgs.Items[1]);
        Check("편집: 이미 있는 기관만 넣으면 그대로", orgs.Items.Count == count && picked() == "100" && orgs.TopIndex == 90, picked() + " top " + orgs.TopIndex);
        orgs.SelectedIndices.Clear(); orgs.SelectedIndices.Add(5); orgs.SelectedIndices.Add(20); ed3.AddOrgs("새4");
        Check("편집: 여러 줄을 고르면 가장 아래 줄 다음에 추가", (string)orgs.Items[21] == "새4" && picked() == "21", picked());
        look(0, 30); ed3.AddOrgs((string)orgs.Items[0] + "\n새5\n" + (string)orgs.Items[1] + "\n새6");
        Check("편집: 이미 있는 기관은 빼고 새 기관만 이어서 넣고 고름", (string)orgs.Items[31] == "새5" && (string)orgs.Items[32] == "새6" && picked() == "31,32", picked());
        look(0, 100); ed3.AddOrgs("새7");
        Check("편집: 화면 밖 가운데에 넣어도 보임", (string)orgs.Items[101] == "새7" && picked() == "101" && visible(101), picked() + " top " + orgs.TopIndex);
        int cj = ed3.Regions.SelectedIndex; ed3.Regions.SelectedIndex = cj + 1; ed3.Regions.SelectedIndex = cj;
        Check("편집: 지역을 바꾸면 맨 위부터", orgs.TopIndex == 0, "top " + orgs.TopIndex);
        var all = new List<Control> { ed3 };
        for (int i = 0; i < all.Count; i++) all.AddRange(all[i].Controls.Cast<Control>());
        var hint = all.OfType<Label>().FirstOrDefault(l => l.Text == "고른 기관 아래에 들어갑니다(없으면 맨 아래). 한 줄에 하나씩, 엑셀에서 복사해도 됩니다.");
        bool inside = hint != null;
        for (Control c = hint; inside && c.Parent != null; c = c.Parent)
            inside = c.Left >= 0 && c.Top >= 0 && c.Right <= c.Parent.ClientSize.Width && c.Bottom <= c.Parent.ClientSize.Height;
        Check("편집: 최소 크기에서 안내 문구가 잘리지 않음", inside && ed3.Size == ed3.MinimumSize && hint.Height >= hint.GetPreferredSize(new Size(hint.Width, 0)).Height, hint == null ? "라벨 없음" : hint.Bounds + " / " + hint.Parent.ClientSize);
        Check("편집: 안내 문구는 목록 너비만큼 펼쳐 줄바꿈", hint != null && hint.Width >= orgs.Width - 1 && orgs.ClientSize.Height >= 5 * orgs.ItemHeight, hint == null ? "라벨 없음" : hint.Width + " / " + orgs.Width + ", 목록 높이 " + orgs.ClientSize.Height);
        ed3.Close();

        // 끌어서 옮기기
        var ed4 = new OrgEditorForm(OrgData.LoadDefault()); ShowOffscreen(ed4);
        var o4 = ed4.Orgs;
        ed4.AddRegion("시험");
        Func<string> items = () => string.Join("|", o4.Items.Cast<string>());
        Func<string> sel4 = () => string.Join(",", o4.SelectedIndices.Cast<int>());
        Action<int[]> reset = s =>
        {
            o4.SelectedIndices.Clear(); for (int i = 0; i < o4.Items.Count; i++) o4.SetSelected(i, true); ed4.DeleteOrgs();
            o4.SelectedIndices.Clear(); ed4.AddOrgs("가\n나\n다\n라\n마");
            o4.SelectedIndices.Clear(); foreach (int i in s) o4.SetSelected(i, true);
        };
        reset(new[] { 3 }); ed4.MoveOrgsTo(1);
        Check("끌기: 한 줄을 위로", items() == "가|라|나|다|마" && sel4() == "1", items() + " / " + sel4());
        reset(new[] { 0, 2 }); ed4.MoveOrgsTo(5);
        Check("끌기: 떨어진 두 줄을 맨 아래로 모음", items() == "나|라|마|가|다" && sel4() == "3,4", items() + " / " + sel4());
        foreach (int t in new[] { 1, 2, 3 })
        {
            reset(new[] { 1, 2 }); ed4.MoveOrgsTo(t);
            Check("끌기: 제자리에 놓으면 그대로 (" + t + ")", items() == "가|나|다|라|마" && sel4() == "1,2", items() + " / " + sel4());
        }
        reset(new[] { 1 }); ed4.MoveOrgsTo(-1); ed4.MoveOrgsTo(6);
        Check("끌기: 범위 밖은 그대로", items() == "가|나|다|라|마" && sel4() == "1", items() + " / " + sel4());
        o4.SelectedIndices.Clear(); ed4.MoveOrgsTo(0);
        Check("끌기: 선택이 없으면 그대로", items() == "가|나|다|라|마", items());
        int h = o4.ItemHeight;
        Check("끌기: 놓일 자리", ed4.OrgDropIndex(new Point(5, 1)) == 0 && ed4.OrgDropIndex(new Point(5, h - 2)) == 1
            && ed4.OrgDropIndex(new Point(5, h * 2 + h / 2 + 1)) == 3 && ed4.OrgDropIndex(new Point(5, h * 5 + 5)) == 5,
            ed4.OrgDropIndex(new Point(5, 1)) + "," + ed4.OrgDropIndex(new Point(5, h - 2)) + "," + ed4.OrgDropIndex(new Point(5, h * 5 + 5)));

        // 고른 줄을 조합키 없이 누르면 선택 유지, 끌지 않고 떼면 그 줄만
        reset(new[] { 1, 2 });
        Func<int, IntPtr> at = row => (IntPtr)(((row * h + h / 2) << 16) | 5);
        SendMessage(o4.Handle, 0x201, (IntPtr)1, at(2));
        Check("끌기: 고른 줄을 누르면 선택 유지", sel4() == "1,2", sel4());
        SendMessage(o4.Handle, 0x202, IntPtr.Zero, at(2));
        Check("끌기: 끌지 않고 떼면 그 줄만", sel4() == "2", sel4());
        SendMessage(o4.Handle, 0x201, (IntPtr)1, at(4)); SendMessage(o4.Handle, 0x202, IntPtr.Zero, at(4));
        Check("끌기: 고르지 않은 줄을 누르면 그 줄만", sel4() == "4", sel4());
        // 조합키는 메시지의 wParam으로 판단한다: Ctrl이 실린 누름은 붙잡지 않고 기본 동작에 넘긴다
        reset(new[] { 1, 2 });
        SendMessage(o4.Handle, 0x201, (IntPtr)(1 | 8), at(2));
        Check("끌기: Ctrl이 실린 누름은 기본 동작에 넘김", sel4() != "1,2", sel4());
        SendMessage(o4.Handle, 0x202, (IntPtr)8, at(2));
        // 두 번 누름도 누름처럼 선택 유지
        reset(new[] { 1, 2 });
        SendMessage(o4.Handle, 0x203, (IntPtr)1, at(2));
        Check("끌기: 고른 줄을 두 번 눌러도 선택 유지", sel4() == "1,2", sel4());
        SendMessage(o4.Handle, 0x202, IntPtr.Zero, at(2));
        // 누른 채로 있다가 버튼 없이 움직이면(떼는 것을 놓침) 잡은 마우스를 놓는다
        reset(new[] { 1, 2 });
        SendMessage(o4.Handle, 0x201, (IntPtr)1, at(2));
        bool held = o4.Capture;
        SendMessage(o4.Handle, 0x200, IntPtr.Zero, at(3));
        Check("끌기: 떼는 것을 놓치면 마우스를 놓음", held && !o4.Capture && sel4() == "1,2", "held " + held + " capture " + o4.Capture + " / " + sel4());
        // 고르지 않은 줄을 눌러 바로 끌면 선택 바뀜을 알린다 (끌기는 바로 취소)
        reset(new[] { 0 });
        int changed = 0; EventHandler onChange = (s, e) => changed++;
        QueryContinueDragEventHandler cancel = (s, e) => e.Action = DragAction.Cancel;
        o4.SelectedIndexChanged += onChange; o4.QueryContinueDrag += cancel;
        SendMessage(o4.Handle, 0x201, (IntPtr)1, at(3));
        // 끌기 고리는 OLE 창에 입력이 와야 QueryContinueDrag를 부르므로, OLE가 마우스를 잡으면 그 창에 Esc를 보낸다
        uint uiThread = GetCurrentThreadId(); IntPtr listHandle = o4.Handle;
        var waker = new System.Threading.Thread(() =>
        {
            for (int k = 0; k < 100; k++)
            {
                System.Threading.Thread.Sleep(50);
                var g = new GuiThreadInfo(); g.cbSize = Marshal.SizeOf(g);
                if (GetGUIThreadInfo(uiThread, ref g) && g.hwndCapture != IntPtr.Zero && g.hwndCapture != listHandle)
                { PostMessage(g.hwndCapture, 0x100, (IntPtr)0x1B, IntPtr.Zero); return; }
            }
        }) { IsBackground = true };
        waker.Start();
        SendMessage(o4.Handle, 0x200, (IntPtr)1, (IntPtr)(at(3).ToInt32() + 50));
        o4.SelectedIndexChanged -= onChange; o4.QueryContinueDrag -= cancel;
        SendMessage(o4.Handle, 0x202, IntPtr.Zero, at(3));
        Check("끌기: 고르지 않은 줄을 바로 끌면 선택 바뀜을 알림", changed >= 1 && sel4() == "3" && items() == "가|나|다|라|마", changed + " / " + sel4() + " / " + items());

        // 자기 목록에서 시작한 끌기만 받는다
        MethodInfo dragOver = typeof(Control).GetMethod("OnDragOver", BindingFlags.NonPublic | BindingFlags.Instance);
        var foreign = new DragEventArgs(new DataObject(DataFormats.Text, "가"), 1, 0, 0, DragDropEffects.All, DragDropEffects.Move);
        dragOver.Invoke(o4, new object[] { foreign });
        Check("끌기: 다른 데이터는 받지 않음", foreign.Effect == DragDropEffects.None, foreign.Effect.ToString());
        var other = new DragListBox();
        var stranger = new DragEventArgs(new DataObject(typeof(DragListBox).FullName, other), 1, 0, 0, DragDropEffects.All, DragDropEffects.Move);
        dragOver.Invoke(o4, new object[] { stranger });
        Check("끌기: 다른 목록의 끌기는 받지 않음", stranger.Effect == DragDropEffects.None, stranger.Effect.ToString());
        MethodInfo dragEnter = typeof(Control).GetMethod("OnDragEnter", BindingFlags.NonPublic | BindingFlags.Instance);
        var entering = new DragEventArgs(new DataObject(DataFormats.Text, "가"), 1, 0, 0, DragDropEffects.All, DragDropEffects.Move);
        dragEnter.Invoke(o4, new object[] { entering });
        Check("끌기: 들어올 때도 다른 데이터는 받지 않음", entering.Effect == DragDropEffects.None, entering.Effect.ToString());
        other.Dispose();

        reset(new[] { 0 }); ed4.MoveOrgsTo(5); ed4.SaveAndClose();
        Check("끌기: 저장하면 옮긴 순서가 결과에 담김", ed4.Result != null && string.Join("|", ed4.Result.Find("시험").Orgs) == "나|다|라|마|가");
    }

    static void OrgImportTests(string dir)
    {
        var x = Path.Combine(dir, "추가.xlsx");
        MakeXlsx(x, "기관현황", new[]{ new[]{"지역","기관"}, new[]{"가","가초"}, new[]{"나","나초"}, new[]{"나","새초"}, new[]{"다","다초"} });
        Func<OrgEditorForm> open = () =>
        {
            var f = new OrgEditorForm(OrgData.FromTsv("가\t가초\n나\t나초\n나\t내초\n"));
            f.Confirm = q => { Check("불러오기: 예전 확인 질문은 없음", false, q); return false; };
            f.Notify = m => Check("불러오기: 알림 없음", false, m);
            f.ShowImportGuide = () => true; f.PickXlsx = () => x;
            ShowOffscreen(f);
            f.Regions.SelectedIndex = 1;
            return f;
        };
        Func<OrgEditorForm, string> saved = f => { f.SaveAndClose(); return f.Result.ToTsv(); };
        const string before = "가\t가초\n나\t나초\n나\t내초\n";

        var e1 = open(); bool picked = false;
        e1.ShowImportGuide = () => false; e1.PickXlsx = () => { picked = true; return x; };
        e1.AskImportMode = n => OrgImportChoice.Replace; e1.ImportXlsx();
        Check("불러오기: 안내에서 취소하면 파일을 묻지 않음", !picked && saved(e1) == before);

        var e2 = open(); int count = -1;
        e2.AskImportMode = n => { count = n; return OrgImportChoice.AddNew; }; e2.ImportXlsx();
        Check("불러오기: 새 기관 수를 알려 줌", count == 2, count.ToString());
        Check("불러오기: 추가해도 보던 지역 유지", (string)e2.Regions.SelectedItem == "나" && string.Join("|", e2.Orgs.Items.Cast<string>()) == "나초|새초|내초", e2.Regions.SelectedItem + "");
        Check("불러오기: 추가 결과 알림", AllControls(e2).OfType<Label>().Any(l => l.Text == "새 기관 2곳을 추가했습니다."));
        string merged = saved(e2);
        Check("불러오기: 새 기관만 추가", merged == "가\t가초\n나\t나초\n나\t새초\n나\t내초\n다\t다초\n", merged);

        var e3 = open(); e3.AskImportMode = n => OrgImportChoice.Replace; e3.ImportXlsx();
        Check("불러오기: 전체 바꾸기", saved(e3) == "가\t가초\n나\t나초\n나\t새초\n다\t다초\n");

        var e4 = open(); e4.AskImportMode = n => OrgImportChoice.Cancel; e4.ImportXlsx();
        Check("불러오기: 선택에서 취소하면 그대로", saved(e4) == before);

        // 양식 저장
        var template = Path.Combine(dir, "직제 양식.xlsx");
        var e5 = open(); e5.AddRegion("A&B"); e5.AddOrgs("<초> \"따옴표\"");
        e5.PickSavePath = () => template; e5.SaveTemplate();
        var rows = XlsxReader.ReadRows(template);
        Check("양식: 1행은 제목", rows[0].Length == 2 && rows[0][0] == "지역" && rows[0][1] == "기관(부서)");
        Check("양식: 편집 중인 직제를 왕복", OrgData.FromRows(rows).ToTsv() == before + "A&B\t<초> \"따옴표\"\n", OrgData.FromRows(rows).ToTsv());
        e5.PickSavePath = () => null; e5.SaveTemplate();
        Check("양식: 위치를 고르지 않으면 아무것도 안 함", XlsxReader.ReadRows(template).Count == rows.Count);

        string said = null; e5.Notify = m => said = m; e5.PickSavePath = () => template;
        using (new FileStream(template, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            e5.SaveTemplate();
        Check("양식: 쓰기 실패는 알림", said != null && said.Contains("저장하지 못했습니다"), said);
        Check("양식: 실패해도 이전 파일이 남고 임시 파일 없음", XlsxReader.ReadRows(template).Count == rows.Count && !File.Exists(template + ".tmp"));
        said = null; e5.PickSavePath = () => Path.Combine(dir, "없는폴더", "a.xlsx"); e5.SaveTemplate();
        Check("양식: 없는 폴더도 알림", said != null, said);
        e5.Close();

        var e6 = new OrgEditorForm(new OrgData()); e6.PickSavePath = () => template; e6.SaveTemplate();
        var sample = OrgData.FromRows(XlsxReader.ReadRows(template)).ToTsv();
        Check("양식: 직제가 비면 예시 두 줄", sample == "청주\t○○초\n청주\t△△초\n", sample);
        e6.Dispose();

        // 안내창·선택창
        int templates = 0;
        using (var g = new OrgImportGuideForm(() => templates++))
        {
            ShowOffscreen(g);
            var labels = AllControls(g).OfType<Label>().Select(l => l.Text).ToList();
            Check("안내창: 설명과 예시 표", labels.Contains("1행은 제목, A열은 지역, B열은 기관(부서) 이름입니다. 위에서부터 직제순으로 적어 주세요.\r\n부서는 교육지원청 아래에 적고, 지역이 빈 칸이면 윗줄의 지역으로 봅니다.")
                && new[] { "지역", "기관(부서)", "청주", "청주교육지원청", "행정국 총무과", "○○초" }.All(labels.Contains), string.Join("/", labels));
            AllControls(g).OfType<Button>().First(b => b.Text == "양식 저장").PerformClick();
            Check("안내창: 양식 저장을 눌러도 창은 남음", templates == 1 && g.Visible && g.DialogResult == DialogResult.None);
            AllControls(g).OfType<Button>().First(b => b.Text == "파일 고르기").PerformClick();
            Check("안내창: 파일 고르기는 OK", g.DialogResult == DialogResult.OK);
            Check("안내창: 취소 단추", g.CancelButton != null && ((Button)g.CancelButton).Text == "취소");
        }
        using (var m = new OrgImportModeForm(3))
        {
            ShowOffscreen(m);
            Check("선택창: 새 기관 수와 기본 선택", AllControls(m).OfType<Label>().Any(l => l.Text.Contains("새 기관 3곳")) && m.AddRadio.Checked && m.AddRadio.Text == "새 기관만 추가"
                && m.ReplaceRadio.Text == "전체 바꾸기 (엑셀에 없는 지역·기관은 사라집니다)");
            m.Close();
            Check("선택창: 닫으면 취소", m.Choice == OrgImportChoice.Cancel);
        }
        foreach (bool replace in new[] { false, true })
            using (var m = new OrgImportModeForm(0))
            {
                ShowOffscreen(m);
                if (replace) m.ReplaceRadio.Checked = true;
                ((Button)m.AcceptButton).PerformClick();
                Check("선택창: 확인 " + replace, m.Choice == (replace ? OrgImportChoice.Replace : OrgImportChoice.AddNew), m.Choice + "");
            }
    }

    // XML에 담지 못하는 글자(붙여 넣은 제어 문자)는 이름이 들어오는 곳에서 뺀다
    static void OrgNameCleanTests(string dir)
    {
        var f = new OrgEditorForm(new OrgData()); ShowOffscreen(f);
        f.AddRegion("청\u0001주\uFFFF");
        f.AddOrgs("가\u000B초\n\u0002\n\uD800나초\n\uD83C\uDFEB초");
        f.Orgs.ClearSelected(); f.Orgs.SetSelected(0, true); f.EditOrg("다\u001F초");
        f.AddRegion("충주"); f.RenameRegion("제\u0000천");
        f.SaveAndClose();
        const string want = "청주\t다초\n청주\t나초\n청주\t\uD83C\uDFEB초\n";
        Check("이름: 담지 못하는 글자는 뺌", f.Result.ToTsv() == want && f.Result.Regions[1].Name == "제천", f.Result.ToTsv());
        var path = Path.Combine(dir, "clean", "orgs.xml");
        new OrgStore(path).Save(f.Result);
        Check("이름: 저장할 수 있음", new OrgStore(path).Load().SameAs(f.Result));
        var rows = OrgData.FromRows(new[] { new[] { "지역", "기관" }, new[] { "청\u0001주", "가\u0002초" }, new[] { "\u0003", "나초" } });
        Check("이름: 엑셀에서 불러올 때도 뺌", rows.ToTsv() == "청주\t가초\n청주\t나초\n", rows.ToTsv());
    }

    // 안내창이 떠 있을 때의 알림은 그 창이 주인
    static void OrgOwnerTests()
    {
        using (var ed = new OrgEditorForm(new OrgData()))
        using (var guide = new OrgImportGuideForm(() => { }))
        {
            ShowOffscreen(ed); ShowOffscreen(guide);
            ed.ActiveWindow = () => guide;
            IntPtr owner = IntPtr.Zero;
            var timer = new Timer { Interval = 50 };
            timer.Tick += (s, e) => EnumThreadWindows(GetCurrentThreadId(), (h, l) =>
            {
                var cls = new System.Text.StringBuilder(32);
                GetClassName(h, cls, cls.Capacity);
                if (cls.ToString() != "#32770") return true;
                owner = GetWindow(h, 4);   // GW_OWNER
                PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE
                timer.Stop();
                return false;
            }, IntPtr.Zero);
            timer.Start();
            ed.Notify("시험 알림");
            timer.Dispose();
            Check("알림: 주인은 떠 있는 창", owner == guide.Handle, owner + " / " + guide.Handle + " / " + ed.Handle);
        }
    }

    delegate bool WindowProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")]
    static extern bool EnumThreadWindows(uint threadId, WindowProc proc, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int max);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr hWnd, int cmd);

    static List<Control> AllControls(Control root)
    {
        var all = new List<Control> { root };
        for (int i = 0; i < all.Count; i++) all.AddRange(all[i].Controls.Cast<Control>());
        return all;
    }

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")]
    static extern bool GetGUIThreadInfo(uint threadId, ref GuiThreadInfo info);
    [StructLayout(LayoutKind.Sequential)]
    struct GuiThreadInfo
    {
        public int cbSize, flags;
        public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public Rectangle rcCaret;   // RECT와 같은 크기 (int 넷)
    }
}
