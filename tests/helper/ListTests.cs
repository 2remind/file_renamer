using System.IO;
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
        L.ApplyName(x => Rules.ChangeExtension(x, "hwpx"), new[]{ 2 });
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
}
