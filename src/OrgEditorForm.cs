using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FileRenamer
{
    // 직제 편집 창. 복사본을 고치고, [저장]을 눌러야 Result에 담는다.
    class OrgEditorForm : Form
    {
        // 시험용 공개 멤버
        public ListBox Regions;
        public DragListBox Orgs;
        public Func<string, bool> Confirm;
        public Func<string> PickXlsx;
        public Func<bool> ShowImportGuide;   // [파일 고르기]면 true
        public Func<int, OrgImportChoice> AskImportMode;   // 인자는 새 기관 수
        public Func<string> PickSavePath;
        public Func<string, string, string> Ask;   // (질문, 처음 값) -> 입력값, 취소하면 null
        public Action<string> Notify;
        public Func<IWin32Window> ActiveWindow = () => Form.ActiveForm;   // 안내창이 떠 있으면 그 창
        public OrgData Result;

        OrgData data;
        TextBox pasteBox;
        Label message;
        bool refilling;
        OrgRegion shown;   // 기관 목록에 채워 둔 지역

        public OrgEditorForm(OrgData source)
        {
            data = source.Clone();
            Confirm = q => MessageBox.Show(DialogOwner(), q, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            Notify = m => MessageBox.Show(DialogOwner(), m, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            PickXlsx = PickXlsxDialog;
            PickSavePath = PickSaveDialog;
            ShowImportGuide = () => { using (var f = new OrgImportGuideForm(SaveTemplate)) return f.ShowDialog(this) == DialogResult.OK; };
            AskImportMode = added => { using (var f = new OrgImportModeForm(added)) { f.ShowDialog(this); return f.Choice; } };
            Ask = AskDialog;

            Text = "직제 편집";
            Font = new Font("맑은 고딕", 9f);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            ClientSize = new Size(700, 540);
            MinimumSize = new Size(Width, Height);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.Controls.Add(BuildRegionPanel(), 0, 0);
            body.Controls.Add(BuildOrgPanel(), 1, 0);
            root.Controls.Add(body, 0, 0);

            message = new Label { AutoSize = true, ForeColor = Color.Firebrick, Margin = new Padding(3, 6, 3, 6), Text = "" };
            root.Controls.Add(message, 0, 1);

            var save = Btn("저장", (s, e) => SaveAndClose());
            var cancel = Btn("취소", (s, e) => { DialogResult = DialogResult.Cancel; Close(); });
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
            bottom.Controls.Add(Btn("엑셀에서 불러오기", (s, e) => ImportXlsx()));
            bottom.Controls.Add(Btn("기본값으로 되돌리기", (s, e) => ResetDefault()));
            bottom.Controls.Add(new Label { AutoSize = false, Width = 40, Height = 1 });
            bottom.Controls.Add(save);
            bottom.Controls.Add(cancel);
            root.Controls.Add(bottom, 0, 2);
            Controls.Add(root);
            CancelButton = cancel;

            RefillRegions(0);
        }

        IWin32Window DialogOwner() { return ActiveWindow() ?? this; }

        // ---------- 화면 만들기 ----------

        static Button Btn(string text, EventHandler click)
        {
            var b = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(6, 2, 6, 2) };
            b.Click += click;
            return b;
        }

        static FlowLayoutPanel Row(params Control[] controls)
        {
            var f = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Margin = new Padding(0) };
            f.Controls.AddRange(controls);
            return f;
        }

        Control BuildRegionPanel()
        {
            Regions = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            Regions.SelectedIndexChanged += (s, e) => { if (!refilling) RefillOrgs(null); };
            var g = new GroupBox { Text = "지역", Dock = DockStyle.Fill, Padding = new Padding(8) };
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(Regions, 0, 0);
            t.Controls.Add(Row(
                Btn("추가", (s, e) => { string n = Ask("새 지역 이름", ""); if (n != null) AddRegion(n); }),
                Btn("이름 바꾸기", (s, e) => { if (CurrentRegion() != null) { string n = Ask("지역 이름", CurrentRegion().Name); if (n != null) RenameRegion(n); } }),
                Btn("삭제", (s, e) => DeleteRegion()),
                Btn("▲", (s, e) => MoveRegion(-1)),
                Btn("▼", (s, e) => MoveRegion(1))), 0, 1);
            g.Controls.Add(t);
            return g;
        }

        Control BuildOrgPanel()
        {
            Orgs = new DragListBox { Dock = DockStyle.Fill, IntegralHeight = false, SelectionMode = SelectionMode.MultiExtended };
            Orgs.Dropped += MoveOrgsTo;
            pasteBox = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Height = 64 };
            var g = new GroupBox { Text = "기관 (위에서부터 직제순)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(Orgs, 0, 0);
            t.Controls.Add(Row(
                Btn("고치기", (s, e) => { string n = SelectedOrgName(); if (n != null) { n = Ask("기관 이름", n); if (n != null) EditOrg(n); } }),
                Btn("삭제", (s, e) => DeleteOrgs()),
                Btn("▲", (s, e) => MoveOrgs(-1)),
                Btn("▼", (s, e) => MoveOrgs(1))), 0, 1);
            t.Controls.Add(pasteBox, 0, 2);
            t.Controls.Add(Row(Btn("추가", (s, e) => { AddOrgs(pasteBox.Text); pasteBox.Clear(); })), 0, 3);
            // 자기 줄에 두어 칸 너비에 맞춰 줄바꿈한다
            t.Controls.Add(new Label { Text = "고른 기관 아래에 들어갑니다(없으면 맨 아래). 한 줄에 하나씩, 엑셀에서 복사해도 됩니다.", AutoSize = true, Dock = DockStyle.Fill }, 0, 4);
            g.Controls.Add(t);
            return g;
        }

        // ---------- 목록 채우기 ----------

        OrgRegion CurrentRegion()
        {
            int i = Regions.SelectedIndex;
            return i >= 0 && i < data.Regions.Count ? data.Regions[i] : null;
        }

        string SelectedOrgName()
        {
            return Orgs.SelectedIndices.Count == 1 ? (string)Orgs.SelectedItem : null;
        }

        void Say(string text) { message.Text = text; }

        void RefillRegions(int select)
        {
            refilling = true;
            Regions.BeginUpdate();
            Regions.Items.Clear();
            foreach (OrgRegion r in data.Regions) Regions.Items.Add(r.Name);
            Regions.EndUpdate();
            refilling = false;
            if (Regions.Items.Count > 0) Regions.SelectedIndex = Math.Max(0, Math.Min(select, Regions.Items.Count - 1));
            else RefillOrgs(null);
        }

        void RefillOrgs(IList<int> select)
        {
            OrgRegion r = CurrentRegion();
            int top = r == shown ? Orgs.TopIndex : 0;   // 같은 지역이면 보던 위치 유지
            shown = r;
            Orgs.BeginUpdate();
            Orgs.Items.Clear();
            if (r != null) foreach (string o in r.Orgs) Orgs.Items.Add(o);
            if (select != null) foreach (int i in select) if (i >= 0 && i < Orgs.Items.Count) Orgs.SetSelected(i, true);
            if (Orgs.Items.Count > 0) Orgs.TopIndex = Math.Min(top, Orgs.Items.Count - 1);
            Orgs.EndUpdate();
        }

        // first~last 줄이 화면 밖일 때만 최소한으로 스크롤한다. 화면보다 길면 first를 맨 위에 둔다.
        void EnsureVisible(int first, int last)
        {
            int rows = Math.Max(1, Orgs.ClientSize.Height / Orgs.ItemHeight);
            if (first < Orgs.TopIndex || last - first >= rows) Orgs.TopIndex = first;
            else if (last >= Orgs.TopIndex + rows) Orgs.TopIndex = last - rows + 1;
        }

        // ---------- 지역 ----------

        public void AddRegion(string name)
        {
            name = OrgData.CleanName(name);
            if (name == "") { Say("지역 이름을 입력하세요."); return; }
            if (data.Find(name) != null) { Say("이미 있는 지역입니다: " + name); return; }
            Say("");
            OrgRegion r = new OrgRegion(); r.Name = name;
            data.Regions.Add(r);
            RefillRegions(data.Regions.Count - 1);
        }

        public void RenameRegion(string name)
        {
            OrgRegion r = CurrentRegion();
            if (r == null) return;
            name = OrgData.CleanName(name);
            if (name == "") { Say("지역 이름을 입력하세요."); return; }
            OrgRegion other = data.Find(name);
            if (other != null && other != r) { Say("이미 있는 지역입니다: " + name); return; }
            Say("");
            r.Name = name;
            RefillRegions(Regions.SelectedIndex);
        }

        public void DeleteRegion()
        {
            OrgRegion r = CurrentRegion();
            if (r == null) return;
            if (r.Orgs.Count > 0 && !Confirm("'" + r.Name + "' 지역과 기관 " + r.Orgs.Count + "곳을 지웁니다. 계속할까요?")) return;
            Say("");
            int i = Regions.SelectedIndex;
            data.Regions.RemoveAt(i);
            RefillRegions(i);
        }

        public void MoveRegion(int delta)
        {
            int i = Regions.SelectedIndex, j = i + delta;
            if (i < 0 || j < 0 || j >= data.Regions.Count) return;
            OrgRegion r = data.Regions[i];
            data.Regions[i] = data.Regions[j];
            data.Regions[j] = r;
            RefillRegions(j);
        }

        // ---------- 기관 ----------

        public void AddOrgs(string multiline)
        {
            OrgRegion r = CurrentRegion();
            if (r == null) { Say("먼저 지역을 고르세요."); return; }
            int skipped = 0;
            // 고른 줄 중 가장 아래 다음에, 고른 줄이 없으면 맨 끝에 넣는다.
            int first = Orgs.SelectedIndices.Count > 0 ? Orgs.SelectedIndices.Cast<int>().Max() + 1 : r.Orgs.Count;
            List<int> added = new List<int>();
            foreach (string line in (multiline ?? "").Replace("\r", "").Split('\n'))
            {
                string o = OrgData.CleanName(line);
                if (o == "") continue;
                if (r.Orgs.Contains(o)) { skipped++; continue; }
                int at = first + added.Count;
                r.Orgs.Insert(at, o);
                added.Add(at);
            }
            Say(skipped > 0 ? "이미 있는 기관 " + skipped + "곳은 건너뛰었습니다." : "");
            if (added.Count == 0) return;
            RefillOrgs(added);
            EnsureVisible(first, added[added.Count - 1]);   // 새로 넣은 기관이 보이게
        }

        public void EditOrg(string name)
        {
            OrgRegion r = CurrentRegion();
            if (r == null || Orgs.SelectedIndices.Count != 1) { Say("고칠 기관을 하나만 고르세요."); return; }
            name = OrgData.CleanName(name);
            if (name == "") { Say("기관 이름을 입력하세요."); return; }
            int i = Orgs.SelectedIndex;
            int dup = r.Orgs.IndexOf(name);
            if (dup >= 0 && dup != i) { Say("이 지역에 이미 있는 기관입니다: " + name); return; }
            Say("");
            r.Orgs[i] = name;
            RefillOrgs(new int[] { i });
        }

        public void DeleteOrgs()
        {
            OrgRegion r = CurrentRegion();
            if (r == null || Orgs.SelectedIndices.Count == 0) return;
            Say("");
            List<int> idx = Orgs.SelectedIndices.Cast<int>().OrderByDescending(x => x).ToList();
            foreach (int i in idx) r.Orgs.RemoveAt(i);
            int next = Math.Min(idx[idx.Count - 1], r.Orgs.Count - 1);
            RefillOrgs(next >= 0 ? new int[] { next } : null);
        }

        // 고른 기관을 한 칸씩 옮긴다. 하나라도 끝에 닿아 있으면 움직이지 않는다.
        public void MoveOrgs(int delta)
        {
            OrgRegion r = CurrentRegion();
            if (r == null || Orgs.SelectedIndices.Count == 0 || (delta != -1 && delta != 1)) return;
            List<int> idx = Orgs.SelectedIndices.Cast<int>().OrderBy(x => x).ToList();
            if (delta > 0) idx.Reverse();
            foreach (int i in idx)
                if (i + delta < 0 || i + delta >= r.Orgs.Count) return;
            List<int> moved = new List<int>();
            foreach (int i in idx)
            {
                string o = r.Orgs[i];
                r.Orgs[i] = r.Orgs[i + delta];
                r.Orgs[i + delta] = o;
                moved.Add(i + delta);
            }
            RefillOrgs(moved);
            EnsureVisible(moved.Min(), moved.Max());
        }

        // 고른 기관을 순서대로 모아 target(옮기기 전 목록의 끼워 넣을 자리, 0..Count)으로 옮긴다.
        public void MoveOrgsTo(int target)
        {
            OrgRegion r = CurrentRegion();
            if (r == null || Orgs.SelectedIndices.Count == 0 || target < 0 || target > r.Orgs.Count) return;
            List<int> idx = Orgs.SelectedIndices.Cast<int>().OrderBy(x => x).ToList();
            List<string> moving = idx.Select(i => r.Orgs[i]).ToList();
            int at = target - idx.Count(i => i < target);
            for (int k = idx.Count - 1; k >= 0; k--) r.Orgs.RemoveAt(idx[k]);
            r.Orgs.InsertRange(at, moving);
            RefillOrgs(Enumerable.Range(at, moving.Count).ToList());
            EnsureVisible(at, at + moving.Count - 1);
        }

        // 기관 목록의 한 점에 놓으면 끼워 넣을 자리
        public int OrgDropIndex(Point client)
        {
            return Orgs.DropIndexAt(client);
        }

        // ---------- 전체 ----------

        public void ImportXlsx()
        {
            if (!ShowImportGuide()) return;
            string path = PickXlsx();
            if (string.IsNullOrEmpty(path)) return;
            OrgData loaded;
            try { loaded = OrgData.FromRows(XlsxReader.ReadRows(path)); }
            catch (InvalidDataException e) { Notify(e.Message); return; }
            catch (IOException) { Notify("엑셀에서 열려 있으면 닫고 다시 시도해 주세요."); return; }
            catch (UnauthorizedAccessException) { Notify("엑셀에서 열려 있으면 닫고 다시 시도해 주세요."); return; }
            if (loaded.Regions.Count == 0) { Notify("엑셀에서 지역과 기관을 찾지 못했습니다. A열에 지역, B열에 기관(부서)을 적었는지 확인하세요."); return; }
            int added = OrgData.Missing(loaded, data).Count;
            OrgImportChoice choice = AskImportMode(added);
            if (choice == OrgImportChoice.AddNew)
            {
                string viewed = CurrentRegion() == null ? null : CurrentRegion().Name;
                data = OrgData.Merge(data, loaded, null);
                RefillRegions(data.Regions.FindIndex(r => r.Name == viewed));
                Say("새 기관 " + added + "곳을 추가했습니다.");
            }
            else if (choice == OrgImportChoice.Replace)
            {
                Say("");
                data = loaded;
                RefillRegions(0);
            }
        }

        // 편집 중인 직제를 채운 엑셀 양식을 저장한다.
        public void SaveTemplate()
        {
            string path = PickSavePath();
            if (string.IsNullOrEmpty(path)) return;
            List<string[]> rows = data.Regions.SelectMany(r => r.Orgs.Select(o => new[] { r.Name, o })).ToList();
            if (rows.Count == 0) rows.AddRange(new[] { new[] { "청주", "○○초" }, new[] { "청주", "△△초" } });
            rows.Insert(0, new[] { "지역", "기관(부서)" });
            try { XlsxWriter.Write(path, rows); }
            catch (IOException) { Notify(TemplateFailed); }
            catch (UnauthorizedAccessException) { Notify(TemplateFailed); }
        }

        const string TemplateFailed = "양식을 저장하지 못했습니다. 엑셀에서 열려 있으면 닫거나 다른 위치를 골라 주세요.";

        public void ResetDefault()
        {
            if (!Confirm("기본 직제로 되돌립니다. 저장해야 반영됩니다. 계속할까요?")) return;
            Say("");
            data = OrgData.LoadDefault();
            RefillRegions(0);
        }

        public void SaveAndClose()
        {
            Result = data;
            DialogResult = DialogResult.OK;
            Close();
        }

        // ---------- 대화상자 ----------

        static string PickXlsxDialog()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "직제 엑셀 파일 고르기";
                d.Filter = "엑셀 파일 (*.xlsx)|*.xlsx";
                return d.ShowDialog() == DialogResult.OK ? d.FileName : null;
            }
        }

        string PickSaveDialog()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = "직제 엑셀 양식 저장";
                d.Filter = "엑셀 파일 (*.xlsx)|*.xlsx";
                d.FileName = "직제 양식.xlsx";
                return d.ShowDialog(DialogOwner()) == DialogResult.OK ? d.FileName : null;
            }
        }

        string AskDialog(string prompt, string initial)
        {
            using (Form f = new Form())
            {
                f.Text = Text;
                f.Font = Font;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false; f.MaximizeBox = false; f.ShowInTaskbar = false;
                f.ClientSize = new Size(320, 110);
                Label l = new Label { Text = prompt, AutoSize = true, Location = new Point(12, 12) };
                TextBox t = new TextBox { Text = initial, Location = new Point(12, 36), Width = 296 };
                Button ok = new Button { Text = "확인", DialogResult = DialogResult.OK, Location = new Point(152, 72), Size = new Size(75, 27) };
                Button cancel = new Button { Text = "취소", DialogResult = DialogResult.Cancel, Location = new Point(233, 72), Size = new Size(75, 27) };
                f.Controls.AddRange(new Control[] { l, t, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;
                return f.ShowDialog(this) == DialogResult.OK ? t.Text : null;
            }
        }
    }
}
