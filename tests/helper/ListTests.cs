using System.Collections.Generic;
using System.IO;
using System.Linq;
using FileRenamer;

static partial class Tests
{
    static string Names(RenameList L)
    {
        string[] a = new string[L.Items.Count];
        for (int i = 0; i < a.Length; i++) a[i] = L.Items[i].CurrentName;
        return string.Join("|", a);
    }

    static string New(RenameList L)
    {
        string[] a = new string[L.Items.Count];
        for (int i = 0; i < a.Length; i++) a[i] = L.Items[i].NewName;
        return string.Join("|", a);
    }

    static void ListTests(string dir)
    {
        string src = Path.Combine(dir, "src");
        Directory.CreateDirectory(src);
        File.WriteAllText(Path.Combine(src, "b10.txt"), "x");
        File.WriteAllText(Path.Combine(src, "b2.txt"), "x");
        File.WriteAllText(Path.Combine(src, "a.hwp"), "x");
        string ini = Path.Combine(src, "desktop.ini");
        File.WriteAllText(ini, "x");
        File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);

        var L = new RenameList();
        Check("추가: 폴더는 바로 아래 파일, 숨김·시스템 제외", L.AddPaths(new[]{ src }) == 3);
        Check("추가: 중복 무시(대소문자 무관)", L.AddPaths(new[]{ Path.Combine(src, "A.HWP") }) == 0 && L.Items.Count == 3);
        L.Sort(SortColumn.CurrentName, true);
        Check("정렬: 자연 정렬", Names(L) == "a.hwp|b2.txt|b10.txt");
        L.Sort(SortColumn.CurrentName, false); Check("정렬: 반대", Names(L) == "b10.txt|b2.txt|a.hwp");
        L.Sort(SortColumn.CurrentName, true);
        var sel = L.MoveBy(new[]{ 2 }, -1); Check("위로 옮기기", Names(L) == "a.hwp|b10.txt|b2.txt" && sel[0] == 1);
        Check("맨 위에서 위로는 그대로", L.MoveBy(new[]{ 0 }, -1)[0] == 0 && Names(L) == "a.hwp|b10.txt|b2.txt");
        L.MoveTo(new[]{ 1, 2 }, 0); Check("여러 줄 끌어 놓기", Names(L) == "b10.txt|b2.txt|a.hwp");
        L.ApplyStem(x => Rules.Add(x, "새_", true), null);
        Check("규칙: stem에만, 전체 대상", New(L) == "새_b10.txt|새_b2.txt|새_a.hwp");
        L.ApplyStem(x => Rules.Add(x, "!", false), new[]{ 2 });
        Check("규칙: 선택한 파일만", New(L) == "새_b10.txt|새_b2.txt|새_a!.hwp");
        L.ApplyExtension("hwpx", new[]{ 2 });
        Check("규칙: 확장자", L.Items[2].NewName == "새_a!.hwpx");
        L.Undo(); L.Undo(); Check("되돌리기 2번", New(L) == "새_b10.txt|새_b2.txt|새_a.hwp");
        L.Redo(); Check("다시 하기", L.Items[2].NewName == "새_a!.hwp");
        L.ApplyStem(Rules.ClearAll, null); Check("새 동작 뒤에는 다시 하기 없음", !L.CanRedo);
        L.ResetNames(); Check("처음 이름으로", New(L) == Names(L)); L.Undo(); Check("처음 이름으로도 되돌림", L.Items[0].NewName == ".txt");
        // 되돌리기 쌓기: 정렬3, 위로1, 끌기1, 앞추가, 뒤추가(다시 하기로 복귀), 전체 지우기 → 5번 되돌리면 두 번째 오름차순 정렬 직후
        for (int i = 0; i < 5; i++) L.Undo(); Check("정렬·순서도 되돌림", Names(L) == "a.hwp|b2.txt|b10.txt" && New(L) == Names(L));
        L.Remove(new[]{ 0 }); Check("빼기", L.Items.Count == 2); L.Clear(); Check("비우기", L.Items.Count == 0); L.Undo(); Check("비우기 되돌림", L.Items.Count == 2);
        for (int i = 0; i < 150; i++) L.ApplyStem(x => x + "x", null);
        int n = 0; while (L.CanUndo) { L.Undo(); n++; } Check("되돌리기 최대 100단계", n == 100);
    }

    static void NumberTests(string dir)
    {
        string[] names = { "계획서_덕성유.hwp", "계획서(오타).hwp", "남성유치원 계획서.hwp", "덕성유 추가자료.hwp" };
        foreach (string n in names) File.WriteAllText(Path.Combine(dir, n), "x");
        var orgs = new List<string> { "청주교육지원청", "남성유", "덕성유" };
        var L = new RenameList();
        L.AddPaths(names.Select(n => Path.Combine(dir, n)));
        L.Number(new NumberOptions(), orgs, null);
        Check("직제순: 정렬과 번호", New(L) == "01_남성유치원 계획서.hwp|02_계획서_덕성유.hwp|03_덕성유 추가자료.hwp|04_계획서(오타).hwp");
        Check("직제순: 일치 표시", string.Join("|", L.Items.Select(i => i.MatchedOrg)) == "남성유|덕성유|덕성유|");
        L.ResetNames();
        Check("처음 이름으로: 일치 표시 지움", L.Items.All(i => i.MatchedOrg == null));
        L.Undo(); L.Undo();
        L.ApplyStem(Rules.ClearAll, null); L.Number(new NumberOptions(), orgs, null);
        Check("직제순: 전체 지우기 뒤에도 불러온 이름으로 찾음", L.Items[0].NewName == "01.hwp" && L.Items[0].LoadedName == "남성유치원 계획서.hwp", L.Items[0].NewName + "/" + L.Items[0].LoadedName);
        L.Undo(); L.Undo();
        L.Number(new NumberOptions { OrgOrder = false, Start = 95, Front = false, Separator = "-" }, null, null);
        Check("목록순·뒤·자릿수 자동", New(L) == "계획서_덕성유-95.hwp|계획서(오타)-96.hwp|남성유치원 계획서-97.hwp|덕성유 추가자료-98.hwp");
        Check("자동 자릿수", NumberOptions.AutoDigits(1, 1, 5) == 2 && NumberOptions.AutoDigits(95, 1, 10) == 3 && NumberOptions.AutoDigits(1, 1, 100) == 3);
        L.Undo();
        L.Number(new NumberOptions { Separator = "", Digits = 1, Step = 2 }, orgs, new[]{ 1, 3 });
        Check("선택한 파일만: 그 자리 안에서만 정렬", New(L) == "계획서_덕성유.hwp|1덕성유 추가자료.hwp|남성유치원 계획서.hwp|3계획서(오타).hwp");
    
        var D = new RenameList();
        File.WriteAllText(Path.Combine(dir, "a.hwp"), "x");
        File.WriteAllText(Path.Combine(dir, ".gitignore"), "x");
        D.AddPaths(new[]{ Path.Combine(dir, "a.hwp"), Path.Combine(dir, ".gitignore") });
        D.ApplyStem(Rules.ClearAll, new[]{ 0 });
        D.ApplyStem(x => Rules.Add(x, "_v2", false), new[]{ 0 });
        Check("전체 지우기 뒤 뒤에 붙이기", D.Items[0].NewName == "_v2.hwp");
        D.ApplyStem(x => Rules.Add(x, "x", false), new[]{ 1 });
        Check("점 파일은 통째로 이름 부분", D.Items[1].NewName == ".gitignorex");
        D.ApplyExtension(".", new[]{ 0 });
        Check("확장자 지우기", D.Items[0].NewName == "_v2");
    }
}
