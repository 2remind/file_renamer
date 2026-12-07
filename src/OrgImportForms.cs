using System;
using System.Drawing;
using System.Windows.Forms;

namespace FileRenamer
{
    enum OrgImportChoice { Cancel, AddNew, Replace }

    // 직제 엑셀 불러오기의 두 창이 함께 쓰는 틀
    class OrgImportDialog : Form
    {
        protected OrgImportDialog()
        {
            Text = "엑셀에서 불러오기";
            Font = new Font("맑은 고딕", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = ShowIcon = ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
        }

        protected void Arrange(Control[] body, params Button[] buttons)
        {
            var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0, 12, 0, 0) };
            row.Controls.AddRange(buttons);
            var root = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(12) };
            root.Controls.AddRange(body);
            root.Controls.Add(row);
            Controls.Add(root);
        }
    }

    // 엑셀 작성 방법 안내. [파일 고르기]면 DialogResult.OK.
    class OrgImportGuideForm : OrgImportDialog
    {
        public OrgImportGuideForm(Action saveTemplate)
        {
            var table = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, CellBorderStyle = TableLayoutPanelCellBorderStyle.Single };
            foreach (string cell in new[] { "지역", "기관(부서)", "청주", "청주교육지원청", "청주", "행정국 총무과", "청주", "○○초" })
                table.Controls.Add(new Label { Text = cell, AutoSize = true, Margin = new Padding(8, 4, 8, 4) });

            var template = OrgUpdateForm.NewButton("양식 저장");
            template.Click += (s, e) => saveTemplate();
            var pick = OrgUpdateForm.NewButton("파일 고르기");
            pick.DialogResult = DialogResult.OK;
            var cancel = OrgUpdateForm.NewButton("취소");
            cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = pick;
            CancelButton = cancel;
            Arrange(new Control[] { OrgUpdateForm.NewLabel("1행은 제목, A열은 지역, B열은 기관(부서) 이름입니다. 위에서부터 직제순으로 적어 주세요.\r\n부서는 교육지원청 아래에 적고, 지역이 빈 칸이면 윗줄의 지역으로 봅니다."), table }, template, pick, cancel);
        }
    }

    // 불러온 직제를 어떻게 반영할지 고르는 창. 답하지 않고 닫으면 Cancel.
    class OrgImportModeForm : OrgImportDialog
    {
        // 시험용 공개 멤버
        public OrgImportChoice Choice = OrgImportChoice.Cancel;
        public RadioButton AddRadio, ReplaceRadio;

        public OrgImportModeForm(int added)
        {
            AddRadio = OrgUpdateForm.NewRadio("새 기관만 추가");
            AddRadio.Checked = true;
            ReplaceRadio = OrgUpdateForm.NewRadio("전체 바꾸기 (엑셀에 없는 지역·기관은 사라집니다)");
            var ok = OrgUpdateForm.NewButton("확인");
            ok.Click += (s, e) =>
            {
                Choice = ReplaceRadio.Checked ? OrgImportChoice.Replace : OrgImportChoice.AddNew;
                Close();
            };
            var cancel = OrgUpdateForm.NewButton("취소");
            cancel.Click += (s, e) => Close();
            AcceptButton = ok;
            CancelButton = cancel;
            Arrange(new Control[] { OrgUpdateForm.NewLabel("엑셀에 새 기관 " + added + "곳이 있습니다."), AddRadio, ReplaceRadio }, ok, cancel);
        }
    }
}
