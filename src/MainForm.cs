using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace FileRenamer
{
    // 메인 화면. 목록·미리보기·적용을 묶는다.
    class MainForm : Form
    {
        // 시험용 공개 멤버
        public RenameList Model = new RenameList();
        public ListView Grid;
        public Func<string, bool> Confirm;
        public Action<string> Notify;
        public Action<string> NotifyError;   // 실패 알림(경고 아이콘)
        public Action<string> OpenPage = url => System.Diagnostics.Process.Start(url);
        public TextBox FindBox, WithBox, AddBox, ExtBox;
        public CheckBox CaseBox, OrgOrderBox, MoveBox;
        public ComboBox RegionBox;
        public RadioButton TargetAll, TargetSelected;
        public Label Status;
        public TabControl Tabs;
        // 직제 편집 창을 띄워 편집한 직제를 돌려준다. 취소하면 null. 시험에서는 바꿔 끼운다.
        public Func<OrgData, OrgData> EditOrgs;
        // 기본 직제가 바뀌었을 때 어떻게 할지 묻는다. 인자는 새 기관과 없어진 기관.
        public Func<IList<string>, IList<string>, bool, OrgUpdateChoice> AskOrgUpdate;   // (새 기관, 없어진 기관, 순서만 바뀜)
        public Func<OrgData> CurrentDefault = OrgData.LoadDefault;

        static readonly string[] SeparatorNames = { "_", ".", "-", "공백", "없음" };
        static readonly string[] SeparatorValues = { "_", ".", "-", " ", "" };

        readonly string settingsPath;
        readonly OrgStore orgStore;
        OrgData orgData;
        readonly string orgLoadError;
        readonly Settings settings;
        readonly HashSet<int> problems = new HashSet<int>();   // 마지막 검사에서 문제가 있던 줄
        readonly Font boldFont;

        RadioButton addFront, clearAll, keepDigits, numFront, numBack;
        ComboBox deleteFrom, digitsBox, separatorBox;
        NumericUpDown deleteStart, deleteCount, startBox, stepBox;
        Label extWarning, moveDirLabel;
        Button undoButton, redoButton, applyUndoButton;
        string moveDir = "";
        SortColumn sortColumn = SortColumn.CurrentName;
        bool sortAscending, sorted;

        // 표 안에서 끌어 옮기는 줄
        class RowDrag { public List<int> Rows; }

        public string MoveDir
        {
            get { return moveDir; }
            set
            {
                moveDir = value ?? "";
                moveDirLabel.Text = moveDir == "" ? "(폴더를 고르지 않았습니다)" : moveDir;
                ClearProblems();
            }
        }

        public MainForm(OrgStore orgs, string settingsPath)
        {
            this.settingsPath = settingsPath;
            orgStore = orgs;
            EditOrgs = data =>
            {
                using (OrgEditorForm ed = new OrgEditorForm(data))
                {
                    ed.ShowDialog(this);
                    return ed.Result;
                }
            };
            AskOrgUpdate = (added, removed, orderOnly) =>
            {
                using (var f = new OrgUpdateForm(added, removed, orderOnly))
                {
                    f.ShowDialog(this);
                    return f.Choice;
                }
            };
            Notify = m => MessageBox.Show(this, m, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            NotifyError = m => MessageBox.Show(this, m, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Confirm = q => MessageBox.Show(this, q, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            try { orgData = orgs.Load(); }
            catch (InvalidDataException e)
            {
                orgLoadError = e.Message + "\r\n기본 직제로 시작합니다. 직제 파일은 그대로 둡니다.";
                orgData = OrgData.LoadDefault();
            }
            settings = Settings.Load(settingsPath);

            Text = "파일 이름 일괄 변경 도우미";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { } // 아이콘이 없어도(시험 빌드 등) 기본 아이콘으로 둔다.
            Font = new Font("맑은 고딕", 9f);
            boldFont = new Font(Font, FontStyle.Bold);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(800, 600);
            // 저장한 크기는 창이 뜰 화면(CenterScreen: 마우스가 있는 화면)의 작업 영역을 넘지 않게 한다.
            Rectangle work = Screen.FromPoint(Control.MousePosition).WorkingArea;
            Size = new Size(Math.Max(800, Math.Min(work.Width, settings.Width)), Math.Max(600, Math.Min(work.Height, settings.Height)));

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildToolbar(), 0, 0);
            root.Controls.Add(BuildGrid(), 0, 1);
            root.Controls.Add(BuildTabs(), 0, 2);
            root.Controls.Add(BuildBottom(), 0, 3);
            Status = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 0) };
            root.Controls.Add(Status, 0, 4);
            Controls.Add(root);

            LoadSettings();
            Model.Changed += (s, e) => RefreshList();
            RefreshList();
        }

        // ---------- 화면 만들기 ----------

        static Button NewButton(string text, EventHandler click)
        {
            var b = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(6, 2, 6, 2), Anchor = AnchorStyles.Left };
            b.Click += click;
            return b;
        }

        static Label NewLabel(string text)
        {
            return new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 0, 3, 0) };
        }

        static FlowLayoutPanel Flow(params Control[] controls)
        {
            var f = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Left };
            f.Controls.AddRange(controls);
            return f;
        }

        static NumericUpDown NewNumber(int min, int max, int value)
        {
            return new NumericUpDown { Minimum = min, Maximum = max, Value = value, Width = 70, Anchor = AnchorStyles.Left, TextAlign = HorizontalAlignment.Right };
        }

        static ComboBox Choice(int width, params string[] items)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, Anchor = AnchorStyles.Left };
            c.Items.AddRange(items);
            c.SelectedIndex = 0;
            return c;
        }

        Control BuildToolbar()
        {
            TargetAll = new RadioButton { Text = "전체", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left };
            TargetSelected = new RadioButton { Text = "선택한 파일", AutoSize = true, Anchor = AnchorStyles.Left };
            var bar = Flow(
                NewButton("파일 추가", (s, e) => AddFilesDialog()),
                NewButton("폴더 추가", (s, e) => AddFolderDialog()),
                NewButton("선택 빼기", (s, e) => RemoveSelected()),
                NewButton("목록 비우기", (s, e) => Model.Clear()),
                NewButton("▲", (s, e) => MoveSelected(-1)),
                NewButton("▼", (s, e) => MoveSelected(1)),
                NewLabel("   적용 대상:"), TargetAll, TargetSelected);
            bar.Margin = new Padding(0, 0, 0, 4);
            return bar;
        }

        Control BuildGrid()
        {
            Grid = new ListView
            {
                View = View.Details, VirtualMode = true, FullRowSelect = true, MultiSelect = true, HideSelection = false,
                GridLines = true, AllowDrop = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 4)
            };
            float k = Font.Height / 16f;
            Grid.Columns.Add("#", (int)(45 * k), HorizontalAlignment.Right);
            Grid.Columns.Add("현재 이름", (int)(260 * k));
            Grid.Columns.Add("바뀔 이름", (int)(280 * k));
            Grid.Columns.Add("직제 일치", (int)(190 * k));
            Grid.Columns.Add("폴더", (int)(260 * k));
            Grid.RetrieveVirtualItem += RetrieveItem;
            Grid.ColumnClick += ColumnClicked;
            Grid.KeyDown += GridKeyDown;
            Grid.ItemDrag += (s, e) =>
            {
                var rows = Grid.SelectedIndices.Cast<int>().ToList();
                if (rows.Count > 0) Grid.DoDragDrop(new RowDrag { Rows = rows }, DragDropEffects.Move);
            };
            Grid.DragEnter += GridDragOver;
            Grid.DragOver += GridDragOver;
            Grid.DragDrop += GridDragDrop;
            return Grid;
        }

        TableLayoutPanel Page(TabControl tabs, string title)
        {
            var page = new TabPage(title) { Padding = new Padding(6), UseVisualStyleBackColor = true };
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Dock = DockStyle.Top };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            page.Controls.Add(t);
            tabs.TabPages.Add(page);
            return t;
        }

        static void AddRow(TableLayoutPanel t, Control first, Control second)
        {
            int row = t.RowCount;
            t.RowCount = row + 1;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(first, 0, row);
            if (second != null) t.Controls.Add(second, 1, row);
        }

        static Button ApplyButton(EventHandler click)
        {
            var b = NewButton("미리보기에 반영", click);
            b.Margin = new Padding(3, 8, 3, 3);
            return b;
        }

        Control BuildTabs()
        {
            Tabs = new TabControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 4) };

            // 교체
            var t = Page(Tabs, "교체");
            FindBox = new TextBox { Width = 220, Anchor = AnchorStyles.Left };
            WithBox = new TextBox { Width = 220, Anchor = AnchorStyles.Left };
            CaseBox = new CheckBox { Text = "대소문자 구분", AutoSize = true, Anchor = AnchorStyles.Left };
            AddRow(t, NewLabel("찾을 문자열"), Flow(FindBox, CaseBox));
            AddRow(t, NewLabel("바꿀 문자열"), Flow(WithBox, Hint("비워 두면 찾은 문자열을 지웁니다.")));
            AddRow(t, ApplyButton((s, e) => DoReplace()), null);

            // 추가
            t = Page(Tabs, "추가");
            AddBox = new TextBox { Width = 220, Anchor = AnchorStyles.Left };
            addFront = new RadioButton { Text = "앞에 추가", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left };
            var addBack = new RadioButton { Text = "뒤에 추가", AutoSize = true, Anchor = AnchorStyles.Left };
            AddRow(t, NewLabel("붙일 문자열"), AddBox);
            AddRow(t, NewLabel("위치"), Flow(addFront, addBack));
            AddRow(t, ApplyButton((s, e) => DoAdd(addFront.Checked)), null);

            // 지우기
            t = Page(Tabs, "지우기");
            clearAll = new RadioButton { Text = "전체 지우기", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left };
            var clearRange = new RadioButton { Text = "선택 지우기", AutoSize = true, Anchor = AnchorStyles.Left };
            deleteFrom = Choice(90, "앞에서", "뒤에서");
            deleteStart = NewNumber(1, 9999, 1);
            deleteCount = NewNumber(1, 9999, 1);
            AddRow(t, clearAll, Hint("이름 부분을 비웁니다. 이어서 번호·추가 기능과 함께 쓰세요."));
            AddRow(t, clearRange, Flow(NewLabel("기준"), deleteFrom, NewLabel("시작 위치"), deleteStart, NewLabel("글자 수"), deleteCount));
            AddRow(t, ApplyButton((s, e) => { if (clearAll.Checked) DoClear(); else DoDeleteRange(); }), null);

            // 숫자
            t = Page(Tabs, "숫자");
            keepDigits = new RadioButton { Text = "숫자 남기기", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left };
            var removeDigits = new RadioButton { Text = "숫자 지우기", AutoSize = true, Anchor = AnchorStyles.Left };
            AddRow(t, keepDigits, Hint("이름 부분에서 숫자(0–9)만 남깁니다."));
            AddRow(t, removeDigits, Hint("이름 부분에서 숫자(0–9)를 지웁니다."));
            AddRow(t, ApplyButton((s, e) => { if (keepDigits.Checked) DoKeepDigits(); else DoRemoveDigits(); }), null);

            // 번호
            t = Page(Tabs, "번호");
            OrgOrderBox = new CheckBox { Text = "직제순", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left };
            RegionBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Anchor = AnchorStyles.Left };
            foreach (OrgRegion r in orgData.Regions) RegionBox.Items.Add(r.Name);
            var editOrgs = NewButton("직제 편집…", (s, e) => DoEditOrgs());
            startBox = NewNumber(0, 99999, 1);
            stepBox = NewNumber(1, 9999, 1);
            digitsBox = Choice(70, "자동", "1", "2", "3", "4", "5", "6");
            numFront = new RadioButton { Text = "앞", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left };
            numBack = new RadioButton { Text = "뒤", AutoSize = true, Anchor = AnchorStyles.Left };
            separatorBox = Choice(70, SeparatorNames);
            AddRow(t, OrgOrderBox, Flow(NewLabel("지역"), RegionBox, editOrgs, Hint("원래 파일 이름에서 기관을 찾아 직제 순서로 번호를 붙입니다.")));
            AddRow(t, NewLabel("번호 형식"), Flow(NewLabel("시작"), startBox, NewLabel("증가"), stepBox, NewLabel("자릿수"), digitsBox,
                NewLabel("위치"), Flow(numFront, numBack), NewLabel("구분자"), separatorBox));
            AddRow(t, ApplyButton((s, e) => DoNumber()), null);

            // 확장자
            t = Page(Tabs, "확장자");
            ExtBox = new TextBox { Width = 120, Anchor = AnchorStyles.Left };
            extWarning = Hint("⚠ 비워 두면 확장자를 없앱니다.");
            extWarning.ForeColor = Color.DarkOrange;
            ExtBox.TextChanged += (s, e) => extWarning.Visible = ExtBox.Text.Trim() == "";
            AddRow(t, NewLabel("새 확장자"), Flow(ExtBox, Hint("점(.) 없이 적어도 됩니다."), extWarning));
            AddRow(t, ApplyButton((s, e) => DoExtension()), null);

            // 탭 높이: 가장 큰 페이지에 맞춘다.
            int h = 0;
            foreach (TabPage p in Tabs.TabPages) h = Math.Max(h, p.Controls[0].GetPreferredSize(Size.Empty).Height + p.Padding.Vertical);
            var holder = new Panel { Dock = DockStyle.Fill, Height = h + Font.Height * 2 + 8, Margin = new Padding(0, 0, 0, 4) };
            Tabs.Margin = new Padding(0);
            holder.Controls.Add(Tabs);
            return holder;
        }

        static Label Hint(string text)
        {
            var l = NewLabel(text);
            l.ForeColor = Color.DimGray;
            return l;
        }

        Control BuildBottom()
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 6, RowCount = 1, Margin = new Padding(0) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            undoButton = NewButton("되돌리기", (s, e) => Model.Undo());
            redoButton = NewButton("다시 하기", (s, e) => Model.Redo());
            MoveBox = new CheckBox { Text = "다른 폴더로 옮기기", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(16, 3, 3, 3) };
            MoveBox.CheckedChanged += (s, e) => ClearProblems();
            moveDirLabel = new Label { AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
            var apply = NewButton("실제 적용", (s, e) => DoApply());
            apply.Font = boldFont;
            apply.Margin = new Padding(16, 3, 3, 3);
            applyUndoButton = NewButton("적용 되돌리기", (s, e) => DoUndoApply());
            t.Controls.Add(Flow(undoButton, redoButton, NewButton("처음 이름으로", (s, e) => Model.ResetNames())), 0, 0);
            t.Controls.Add(MoveBox, 1, 0);
            t.Controls.Add(NewButton("폴더…", (s, e) => ChooseMoveDir()), 2, 0);
            t.Controls.Add(moveDirLabel, 3, 0);
            t.Controls.Add(apply, 4, 0);
            t.Controls.Add(applyUndoButton, 5, 0);
            return t;
        }

        // ---------- 설정 ----------

        static decimal Clamp(NumericUpDown n, int v)
        {
            return Math.Max(n.Minimum, Math.Min(n.Maximum, v));
        }

        // 편집한 직제를 저장하고 지역 상자를 새로 채운다. 고른 지역이 없어졌으면 첫 지역을 고른다.
        // 저장하지 못해도 이번 실행에서는 편집한 직제를 쓴다. 내용이 망가진 직제 파일은 옮겨 두고 저장한다.
        public void DoEditOrgs()
        {
            OrgData edited = EditOrgs(orgData);
            if (edited == null) return;
            string saveError = null, moved = null;
            try
            {
                moved = orgStore.SetAsideBroken();
                orgStore.Save(edited);
            }
            catch (Exception e)
            {
                if (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) saveError = e.Message;
                else throw;
            }
            orgData = edited;
            FillRegions();
            string where = moved == null ? "" : "\r\n읽지 못하던 이전 직제 파일은 여기로 옮겼습니다.\r\n" + moved;
            if (saveError != null) NotifyError("직제를 저장하지 못했습니다. 편집한 직제는 프로그램을 끌 때까지만 씁니다.\r\n" + saveError + where);
            else if (moved != null) Notify("직제를 저장했습니다." + where);
        }

        void FillRegions()
        {
            string current = RegionBox.SelectedItem as string;
            RegionBox.Items.Clear();
            foreach (OrgRegion r in orgData.Regions) RegionBox.Items.Add(r.Name);
            if (current != null && RegionBox.Items.Contains(current)) RegionBox.SelectedItem = current;
            else if (RegionBox.Items.Count > 0) RegionBox.SelectedIndex = 0;
        }

        // 직제를 저장해 둔 뒤 기본 직제가 바뀌었으면 어떻게 반영할지 묻는다. 읽지 못하는 직제 파일은 건드리지 않는다.
        public void CheckOrgUpdate()
        {
            if (orgLoadError != null) return;
            OrgData baseline;
            try { baseline = orgStore.LoadBaseline(); }
            catch (InvalidDataException) { return; }
            if (baseline == null) return;
            OrgData latest = CurrentDefault();
            if (baseline.SameAs(latest)) return;

            OrgData updated = orgData;
            bool change = false;
            string done = null;
            if (!orgData.SameAs(latest))
            {
                OrgData merged = OrgData.Merge(orgData, latest, baseline);
                List<string> added = OrgData.Missing(merged, orgData);   // '새 기관만 추가'가 실제로 넣는 것
                List<string> removed = OrgData.Missing(baseline, latest);
                bool orderOnly = removed.Count == 0 && OrgData.Missing(latest, baseline).Count == 0;
                OrgUpdateChoice choice = AskOrgUpdate(added, removed, orderOnly);
                if (choice == OrgUpdateChoice.Later) return;
                change = choice != OrgUpdateChoice.Keep;
                if (choice == OrgUpdateChoice.AddNew)
                {
                    updated = merged;
                    done = "새 기관 " + added.Count + "곳을 추가했습니다.";
                }
                else if (choice == OrgUpdateChoice.Replace) updated = latest;
            }
            try
            {
                if (change) orgStore.Backup();   // 백업하지 못하면 직제를 바꾸지 않는다.
                orgStore.Save(updated, latest);
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)) throw;
                NotifyError("직제를 저장하지 못했습니다. 직제는 바꾸지 않았습니다.\r\n" + e.Message);
                return;
            }
            if (!change) return;
            orgData = updated;
            FillRegions();
            if (done != null) Notify(done);
        }

        void LoadSettings()
        {
            Settings s = settings;
            if (RegionBox.Items.Contains(s.Region)) RegionBox.SelectedItem = s.Region;
            else if (RegionBox.Items.Count > 0) RegionBox.SelectedIndex = 0;
            OrgOrderBox.Checked = s.OrgOrder;
            startBox.Value = Clamp(startBox, s.Start);
            stepBox.Value = Clamp(stepBox, s.Step);
            digitsBox.SelectedIndex = Math.Max(0, Math.Min(6, s.Digits));
            if (s.Front) numFront.Checked = true; else numBack.Checked = true;
            int sep = Array.IndexOf(SeparatorValues, s.Separator);
            separatorBox.SelectedIndex = sep < 0 ? 0 : sep;
            MoveDir = s.MoveDir;
        }

        void SaveSettings()
        {
            Settings s = settings;
            string region = RegionBox.SelectedItem as string;
            if (region != null) s.Region = region;
            s.OrgOrder = OrgOrderBox.Checked;
            s.Start = (int)startBox.Value;
            s.Step = (int)stepBox.Value;
            s.Digits = digitsBox.SelectedIndex;
            s.Front = numFront.Checked;
            s.Separator = SeparatorValues[separatorBox.SelectedIndex];
            s.MoveDir = MoveDir;
            Size size = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;
            s.Width = Math.Max(800, size.Width);
            s.Height = Math.Max(600, size.Height);
            try { s.Save(settingsPath); }
            catch (Exception e)
            {
                if (e is IOException || e is UnauthorizedAccessException) Notify("설정을 저장하지 못했습니다.\r\n" + e.Message);
                else throw;
            }
        }

        // 화면을 멈추지 않도록 따로 확인하고, 새 버전이 있으면 내려받기 페이지를 열지 묻는다.
        public Thread CheckForUpdate(Func<Version> latest)
        {
            var worker = new Thread(() =>
            {
                var found = latest();
                if (found == null) return;
                try { BeginInvoke((Action)(() => OfferUpdate(found))); }
                catch (InvalidOperationException) { } // 그 사이 창이 닫힘
            }) { IsBackground = true };
            worker.Start();
            return worker;
        }

        void OfferUpdate(Version found)
        {
            if (!Confirm("새 버전 v" + found + "이 있습니다. (지금 v" + UpdateCheck.Current + ")\r\n내려받기 페이지를 열까요?")) return;
            try { OpenPage(UpdateCheck.ReleasePage); }
            catch (Exception) { Status.Text = "페이지를 열지 못했습니다. 이 주소에서 내려받으세요: " + UpdateCheck.ReleasePage; }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (orgLoadError != null) Notify(orgLoadError);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SaveSettings();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) boldFont.Dispose();
            base.Dispose(disposing);
        }

        // ---------- 표 ----------

        void RefreshList()
        {
            problems.Clear();
            int n = Model.Items.Count;
            if (Grid.VirtualListSize != n) Grid.VirtualListSize = n;
            Grid.Invalidate();
            undoButton.Enabled = Model.CanUndo;
            redoButton.Enabled = Model.CanRedo;
            applyUndoButton.Enabled = Model.HasLastApplied;
            UpdateStatus(null);
        }

        void ClearProblems()
        {
            problems.Clear();
            Grid.Invalidate();
            UpdateStatus(null);
        }

        void UpdateStatus(string note)
        {
            IList<FileEntry> items = Model.Items;
            int changed = items.Count(x => x.Changed);
            int moved = 0;
            if (MoveBox.Checked && MoveDir != "")
            {
                string target = MoveDir.TrimEnd('\\', '/');
                moved = items.Count(x => !string.Equals(x.Dir.TrimEnd('\\', '/'), target, StringComparison.OrdinalIgnoreCase));
            }
            string text = items.Count + "개 · 바뀜 " + changed + " · 옮김 " + moved + " · 문제 " + problems.Count;
            Status.Text = note == null ? text : text + "   —   " + note;
        }

        void RetrieveItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            FileEntry f = Model.Items[e.ItemIndex];
            bool bad = problems.Contains(e.ItemIndex);
            Color fore = bad ? Color.Red : Grid.ForeColor;
            var item = new ListViewItem((e.ItemIndex + 1).ToString()) { UseItemStyleForSubItems = false, ForeColor = fore };
            item.SubItems.Add(f.CurrentName, fore, Grid.BackColor, Grid.Font);
            item.SubItems.Add(f.NewName, fore, Grid.BackColor, f.Changed ? boldFont : Grid.Font);
            if (f.MatchedOrg == "") item.SubItems.Add("⚠ 없음", bad ? Color.Red : Color.DarkOrange, Grid.BackColor, Grid.Font);
            else item.SubItems.Add(f.MatchedOrg ?? "", fore, Grid.BackColor, Grid.Font);
            item.SubItems.Add(f.Dir, fore, Grid.BackColor, Grid.Font);
            e.Item = item;
        }

        void ColumnClicked(object sender, ColumnClickEventArgs e)
        {
            SortColumn col;
            if (e.Column == 1) col = SortColumn.CurrentName;
            else if (e.Column == 2) col = SortColumn.NewName;
            else if (e.Column == 4) col = SortColumn.Folder;
            else return;
            sortAscending = sorted && col == sortColumn ? !sortAscending : true;
            sortColumn = col;
            sorted = true;
            Grid.SelectedIndices.Clear();
            Model.Sort(col, sortAscending);
        }

        void GridKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete && e.Modifiers == Keys.None) { RemoveSelected(); e.Handled = e.SuppressKeyPress = true; }
            else if (e.Modifiers == Keys.Control && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
            {
                MoveSelected(e.KeyCode == Keys.Up ? -1 : 1);
                e.Handled = e.SuppressKeyPress = true;
            }
        }

        void GridDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(RowDrag))) e.Effect = DragDropEffects.Move;
            else if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            else e.Effect = DragDropEffects.None;
        }

        void GridDragDrop(object sender, DragEventArgs e)
        {
            var drag = e.Data.GetData(typeof(RowDrag)) as RowDrag;
            if (drag != null)
            {
                SelectRows(Model.MoveTo(drag.Rows, DropIndex(Grid.PointToClient(new Point(e.X, e.Y)))));
                return;
            }
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null) AddPaths(paths);
        }

        // 표 안의 점 p(표 기준 좌표)에 놓으면 몇 번째 줄 앞에 들어가는지. 첫 줄보다 위면 맨 앞, 줄이 없는 아래쪽이면 맨 뒤.
        public int DropIndex(Point p)
        {
            ListViewItem at = Grid.GetItemAt(Math.Max(0, p.X), p.Y);
            if (at != null) return p.Y > at.Bounds.Top + at.Bounds.Height / 2 ? at.Index + 1 : at.Index;
            if (Model.Items.Count > 0 && p.Y < Grid.GetItemRect(0).Top) return 0;
            return Model.Items.Count;
        }

        void SelectRows(IList<int> rows)
        {
            Grid.SelectedIndices.Clear();
            foreach (int i in rows) Grid.SelectedIndices.Add(i);
            if (rows.Count > 0) Grid.EnsureVisible(rows[0]);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData == (Keys.Control | Keys.Z) || keyData == (Keys.Control | Keys.Y)) && !(FocusedControl() is TextBoxBase))
            {
                if (keyData == (Keys.Control | Keys.Z)) Model.Undo(); else Model.Redo();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        Control FocusedControl()
        {
            Control c = ActiveControl;
            while (c is ContainerControl && ((ContainerControl)c).ActiveControl != null) c = ((ContainerControl)c).ActiveControl;
            return c;
        }

        // ---------- 목록 관리 ----------

        void AddPaths(IEnumerable<string> paths)
        {
            try { Model.AddPaths(paths); }
            catch (Exception e)
            {
                if (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
                    Notify("파일을 추가하지 못했습니다.\r\n" + e.Message);
                else throw;
            }
        }

        void AddFilesDialog()
        {
            using (var d = new OpenFileDialog { Multiselect = true, Title = "파일 추가", Filter = "모든 파일 (*.*)|*.*" })
                if (d.ShowDialog(this) == DialogResult.OK) AddPaths(d.FileNames);
        }

        void AddFolderDialog()
        {
            using (var d = new FolderBrowserDialog { Description = "폴더 바로 아래의 파일을 목록에 넣습니다." })
                if (d.ShowDialog(this) == DialogResult.OK) AddPaths(new[] { d.SelectedPath });
        }

        void ChooseMoveDir()
        {
            using (var d = new FolderBrowserDialog { Description = "파일을 옮길 폴더를 고르세요.", SelectedPath = MoveDir })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                MoveDir = d.SelectedPath;
                MoveBox.Checked = true;
            }
        }

        void RemoveSelected()
        {
            var rows = Grid.SelectedIndices.Cast<int>().ToList();
            if (rows.Count == 0) return;
            Grid.SelectedIndices.Clear();
            Model.Remove(rows);
        }

        void MoveSelected(int delta)
        {
            var rows = Grid.SelectedIndices.Cast<int>().ToList();
            if (rows.Count == 0) return;
            SelectRows(Model.MoveBy(rows, delta));
        }

        // ---------- 이름 바꾸기 ----------

        // 적용 대상. '선택한 파일'인데 선택이 없으면 false.
        bool Targets(out IList<int> targets)
        {
            targets = null;
            if (TargetAll.Checked) return true;
            if (Grid.SelectedIndices.Count == 0) { UpdateStatus("선택한 파일이 없습니다."); return false; }
            targets = Grid.SelectedIndices.Cast<int>().ToList();
            return true;
        }

        void Stem(Func<string, string> f)
        {
            IList<int> targets;
            if (Targets(out targets)) Model.ApplyStem(f, targets);
        }

        public void DoReplace()
        {
            string find = FindBox.Text, with = WithBox.Text;
            bool cs = CaseBox.Checked;
            Stem(x => Rules.Replace(x, find, with, cs));
        }

        public void DoAdd(bool front)
        {
            string text = AddBox.Text;
            Stem(x => Rules.Add(x, text, front));
        }

        public void DoClear() { Stem(Rules.ClearAll); }

        public void DoDeleteRange()
        {
            bool fromEnd = deleteFrom.SelectedIndex == 1;
            int start = (int)deleteStart.Value, count = (int)deleteCount.Value;
            Stem(x => Rules.DeleteRange(x, fromEnd, start, count));
        }

        public void DoKeepDigits() { Stem(Rules.KeepDigits); }

        public void DoRemoveDigits() { Stem(Rules.RemoveDigits); }

        public void DoNumber()
        {
            IList<int> targets;
            if (!Targets(out targets)) return;
            var o = new NumberOptions
            {
                OrgOrder = OrgOrderBox.Checked,
                Start = (int)startBox.Value,
                Step = (int)stepBox.Value,
                Digits = digitsBox.SelectedIndex,
                Front = numFront.Checked,
                Separator = SeparatorValues[separatorBox.SelectedIndex]
            };
            OrgRegion region = orgData.Find(RegionBox.SelectedItem as string ?? "");
            Model.Number(o, region == null ? new List<string>() : region.Orgs, targets);
        }

        public void DoExtension()
        {
            IList<int> targets;
            if (Targets(out targets)) Model.ApplyExtension(ExtBox.Text.Trim(), targets);
        }

        // ---------- 실제 적용 ----------

        void ShowProblems(IEnumerable<Problem> list)
        {
            problems.Clear();
            foreach (Problem p in list) if (p.Index >= 0) problems.Add(p.Index);   // 목록에서 뺀 파일(-1)은 표시할 줄이 없다
            Grid.Invalidate();
            UpdateStatus(null);
        }

        string Describe(string head, List<Problem> list)
        {
            var lines = list.Take(10).Select(p => p.Name + ": " + p.Message);
            return head + " 문제 " + list.Count + "건:\n" + string.Join("\n", lines);
        }

        void NotifyFailure(ApplyResult r)
        {
            string msg = "적용하지 못했습니다.\n" + string.Join("\n", r.Errors);
            if (r.Stranded.Count > 0)
            {
                msg += "\n\n원래대로 돌리지 못한 파일(원래 경로 ← 지금 위치):\n" + string.Join("\n", r.Stranded);
                if (Model.HasLastApplied) msg += "\n\n이전 적용은 더 이상 되돌릴 수 없습니다.";
                Model.ForgetLastApplied();   // 디스크가 기록과 달라져 적용 되돌리기가 엉뚱한 파일을 옮길 수 있다
            }
            else msg += "\n\n모든 파일을 원래대로 돌렸습니다.";
            NotifyError(msg);
        }

        public void DoApply()
        {
            if (MoveBox.Checked && MoveDir == "") { Notify("옮길 폴더를 고르세요."); return; }
            ApplyPlan plan = Validator.Plan(Model.Items, MoveBox.Checked ? MoveDir : null);
            ShowProblems(plan.Problems);
            if (plan.Problems.Count > 0) { NotifyError(Describe("적용할 수 없습니다.", plan.Problems)); return; }
            if (plan.Moves.Count == 0) { Notify("바꿀 파일이 없습니다."); return; }
            if (!Confirm(plan.RenameCount + "개 이름 변경, " + plan.MoveCount + "개 이동. 진행할까요?")) return;
            ApplyResult r = Applier.Run(plan.Moves);
            if (!r.Success) { NotifyFailure(r); return; }
            Model.Commit(plan.Moves);
            Notify("완료했습니다.");
        }

        public void DoUndoApply()
        {
            List<Move> reverse = Model.UndoApplyMoves();
            if (reverse == null) { Notify("되돌릴 적용이 없습니다."); return; }
            List<Problem> found = Validator.CheckReverse(reverse);
            ShowProblems(found);
            if (found.Count > 0) { NotifyError(Describe("적용을 되돌릴 수 없습니다.", found)); return; }
            if (!Confirm("마지막 적용을 되돌립니다. 진행할까요?")) return;
            ApplyResult r = Applier.Run(reverse);
            if (!r.Success) { NotifyFailure(r); return; }
            Model.CommitUndo();
            Notify("되돌렸습니다.");
        }
    }
}
