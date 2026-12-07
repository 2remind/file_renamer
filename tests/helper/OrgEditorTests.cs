using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FileRenamer;

static partial class Tests
{
    static void OrgEditorTests(string dir)
    {
        var ed = new OrgEditorForm(OrgData.LoadDefault()); ed.Confirm = _ => true; ed.Notify = m => { }; ShowOffscreen(ed);
        ed.AddRegion("고교"); ed.AddOrgs("청주고\r\n\r\n 충주고 \r\n청주고");
        Check("편집: 지역 추가·여러 줄 붙여넣기", ed.Regions.Items.Count == 11 && string.Join("|", ed.Orgs.Items.Cast<string>()) == "청주고|충주고");
        ed.Orgs.SelectedIndex = 1; ed.MoveOrgs(-1); Check("편집: 기관 위로", (string)ed.Orgs.Items[0] == "충주고");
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
    }
}
