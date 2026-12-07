using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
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
        ed.PickXlsx = () => x; ed.ImportXlsx(); Check("편집: 엑셀에서 불러오기", ed.Regions.Items.Count == 1 && (string)ed.Orgs.Items[0] == "가초");
        string said = null; ed.Notify = m => said = m;
        File.WriteAllText(Path.Combine(dir, "가짜.xlsx"), "not zip");
        ed.PickXlsx = () => Path.Combine(dir, "가짜.xlsx"); ed.ImportXlsx();
        Check("편집: 엑셀 오류는 알리고 그대로", said != null && said.Contains("엑셀") && ed.Regions.Items.Count == 1, said);
        said = null; ed.PickXlsx = () => Path.Combine(dir, "열림.xlsx"); File.Copy(x, Path.Combine(dir, "열림.xlsx"));
        using (new FileStream(Path.Combine(dir, "열림.xlsx"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            ed.ImportXlsx();
        Check("편집: 엑셀에서 열려 있으면 안내", said == "엑셀에서 열려 있으면 닫고 다시 시도해 주세요." && ed.Regions.Items.Count == 1, said);
        bool asked = false; ed.Confirm = q => { asked = true; return false; }; ed.PickXlsx = () => x; ed.ImportXlsx();
        Check("편집: 확인에서 아니오면 불러오지 않음", asked && ed.Regions.Items.Count == 1);
        ed.Confirm = _ => true;
        ed.ResetDefault(); ed.SaveAndClose(); Check("편집: 기본값으로 후 저장", ed.Result != null && ed.Result.Regions.Count == 10);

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
        int cj = ed3.Regions.SelectedIndex; ed3.Regions.SelectedIndex = cj + 1; ed3.Regions.SelectedIndex = cj;
        Check("편집: 지역을 바꾸면 맨 위부터", orgs.TopIndex == 0, "top " + orgs.TopIndex);
        var all = new List<Control> { ed3 };
        for (int i = 0; i < all.Count; i++) all.AddRange(all[i].Controls.Cast<Control>());
        var hint = all.OfType<Label>().FirstOrDefault(l => l.Text == "고른 기관 아래에 들어갑니다(없으면 맨 아래). 한 줄에 하나씩, 엑셀에서 복사해도 됩니다.");
        bool inside = hint != null;
        for (Control c = hint; inside && c.Parent != null; c = c.Parent)
            inside = c.Left >= 0 && c.Top >= 0 && c.Right <= c.Parent.ClientSize.Width && c.Bottom <= c.Parent.ClientSize.Height;
        Check("편집: 최소 크기에서 안내 문구가 잘리지 않음", inside && ed3.Size == ed3.MinimumSize && hint.Height >= hint.GetPreferredSize(new Size(hint.MaximumSize.Width, 0)).Height, hint == null ? "라벨 없음" : hint.Bounds + " / " + hint.Parent.ClientSize);
        ed3.Close();
    }
}
