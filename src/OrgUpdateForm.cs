using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FileRenamer
{
    enum OrgUpdateChoice { Later, AddNew, Keep, Replace }

    // 기본 직제가 바뀌었을 때 어떻게 반영할지 고르는 창. 답하지 않고 닫으면 Later.
    class OrgUpdateForm : Form
    {
        // 시험용 공개 멤버
        public OrgUpdateChoice Choice = OrgUpdateChoice.Later;
        public RadioButton AddRadio, KeepRadio, ReplaceRadio;
        public Label Summary;
        public Button DetailButton;
        public TextBox DetailBox;

        // orderOnly: 기본 직제의 기관은 그대로이고 순서만 바뀜
        public OrgUpdateForm(IList<string> added, IList<string> removed, bool orderOnly)
        {
            Text = "직제 업데이트";
            Font = new Font("맑은 고딕", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = ShowIcon = ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            bool nothing = added.Count == 0 && removed.Count == 0;
            Summary = NewLabel(orderOnly ? "기관 순서가 바뀌었습니다." : nothing ? "추가할 새 기관이 없습니다." : "새 기관 " + added.Count + "곳 · 없어진 기관 " + removed.Count + "곳");
            DetailBox = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Visible = false,
                Height = Font.Height * 10, Dock = DockStyle.Fill,
                Text = "[새 기관]\r\n" + string.Join("\r\n", added) + "\r\n\r\n[없어진 기관]\r\n" + string.Join("\r\n", removed)
            };
            DetailButton = NewButton("자세히");
            DetailButton.Visible = !nothing;
            DetailButton.Click += (s, e) => DetailBox.Visible = !DetailBox.Visible;

            AddRadio = NewRadio("새 기관만 추가 (내 순서·수정은 그대로)");
            AddRadio.Checked = true;
            KeepRadio = NewRadio("내 직제 유지");
            ReplaceRadio = NewRadio("새 직제로 바꾸기 (내가 고친 내용은 사라집니다)");

            var ok = NewButton("확인");
            ok.Click += (s, e) =>
            {
                Choice = KeepRadio.Checked ? OrgUpdateChoice.Keep : ReplaceRadio.Checked ? OrgUpdateChoice.Replace : OrgUpdateChoice.AddNew;
                Close();
            };
            var later = NewButton("나중에");
            later.Click += (s, e) => Close();
            AcceptButton = ok;
            CancelButton = later;
            var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0, 12, 0, 0) };
            buttons.Controls.AddRange(new Control[] { ok, later });

            var root = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(12) };
            root.Controls.AddRange(new Control[] { NewLabel("기본 직제가 바뀌었습니다."), Summary, DetailButton, DetailBox, AddRadio, KeepRadio, ReplaceRadio, buttons });
            Controls.Add(root);
        }

        internal static Label NewLabel(string text)
        {
            return new Label { Text = text, AutoSize = true, Margin = new Padding(3, 0, 3, 6) };
        }

        internal static RadioButton NewRadio(string text)
        {
            return new RadioButton { Text = text, AutoSize = true };
        }

        internal static Button NewButton(string text)
        {
            return new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(6, 2, 6, 2) };
        }
    }
}
