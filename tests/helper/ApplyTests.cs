using System.Collections.Generic;
using System.IO;
using FileRenamer;

static partial class Tests
{
    static FileEntry Entry(string dir, string current, string newName)
    {
        FileEntry e = new FileEntry();
        e.Dir = dir;
        e.LoadedName = current;
        e.CurrentName = current;
        e.SetNewName(newName);
        return e;
    }

    static void Touch(string dir, string name)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, name), "x");
    }

    static ApplyPlan PlanOf(string moveDir, params FileEntry[] items)
    {
        return Validator.Plan(new List<FileEntry>(items), moveDir);
    }

    static string Msg(ApplyPlan plan, int index)
    {
        foreach (Problem p in plan.Problems)
            if (p.Index == index) return p.Message;
        return null;
    }

    static void ValidatorTests(string dir)
    {
        string d1 = Path.Combine(dir, "d1"), d2 = Path.Combine(dir, "d2"), d3 = Path.Combine(dir, "d3");
        Directory.CreateDirectory(d3);
        string[] names = { "A.txt", "B.txt", "보고서.HWP", "C.txt", "e.txt", "f.txt", "g.txt", "h.txt", "i.txt", "j.txt", "k.txt", "x.txt", "y.txt", "r.txt", "t.txt", "u.txt", "w.txt" };
        foreach (string n in names) Touch(d1, n);
        Touch(d2, "r.txt");
        Touch(d1, "s.txt");
        Touch(d2, "s.txt");

        ApplyPlan plan = PlanOf(null, Entry(d1, "A.txt", "B.txt"), Entry(d1, "B.txt", "A.txt"), Entry(d1, "보고서.HWP", "보고서.hwp"));
        Check("검사: 맞바꾸기·대소문자 변경 허용", plan.Problems.Count == 0 && plan.Moves.Count == 3,
            plan.Problems.Count > 0 ? plan.Problems[0].Message : "moves=" + plan.Moves.Count);
        Check("검사: 그대로인 파일은 제외", PlanOf(null, Entry(d1, "C.txt", "C.txt")).Moves.Count == 0);
        Check("검사: 그대로인 파일은 제외(빈 옮길 폴더)", PlanOf("", Entry(d1, "C.txt", "C.txt")).Moves.Count == 0);

        FileEntry empty = Entry(d1, "e.txt", "e.txt");
        empty.NewStem = "";
        empty.NewExt = "txt";
        Check("검사: 빈 이름", Msg(PlanOf(null, empty), 0) == "이름이 비어 있습니다.");
        string m = Msg(PlanOf(null, Entry(d1, "f.txt", "a:b.txt")), 0);
        Check("검사: 금지 문자", m != null && m.StartsWith("쓸 수 없는 문자"), m);
        Check("검사: 금지 문자 메시지 전체", m == "쓸 수 없는 문자가 있습니다: \\ / : * ? \" < > |", m);
        Check("검사: 끝 마침표", Msg(PlanOf(null, Entry(d1, "g.txt", "a..txt")), 0) == "이름 끝에 공백이나 마침표를 쓸 수 없습니다.");
        Check("검사: 끝 공백", Msg(PlanOf(null, Entry(d1, "g.txt", "a .txt")), 0) == "이름 끝에 공백이나 마침표를 쓸 수 없습니다.");
        Check("검사: 예약 이름",
            Msg(PlanOf(null, Entry(d1, "h.txt", "con.txt")), 0) == "윈도우 예약 이름입니다."
            && Msg(PlanOf(null, Entry(d1, "i.txt", "COM3.hwp")), 0) == "윈도우 예약 이름입니다.");

        plan = PlanOf(null, Entry(d1, "x.txt", "Same.txt"), Entry(d1, "y.txt", "same.TXT"));
        Check("검사: 목록 안 충돌(대소문자 무시)",
            Msg(plan, 0) == "목록의 다른 파일과 이름이 겹칩니다." && Msg(plan, 1) == "목록의 다른 파일과 이름이 겹칩니다.");
        Check("검사: 기존 파일 충돌", Msg(PlanOf(null, Entry(d1, "j.txt", "C.txt")), 0) == "같은 이름의 파일이 이미 있습니다.");

        FileEntry gone = Entry(d1, "k.txt", "k2.txt");
        File.Delete(Path.Combine(d1, "k.txt"));
        Check("검사: 원본 없음", Msg(PlanOf(null, gone), 0) == "원본 파일이 없습니다(옮겨졌거나 이름이 바뀌었습니다).");
        Check("검사: 옮길 폴더에 같은 이름", Msg(PlanOf(d2, Entry(d1, "r.txt", "r.txt")), 0) == "같은 이름의 파일이 이미 있습니다.");

        plan = PlanOf(d3, Entry(d1, "s.txt", "s.txt"), Entry(d2, "s.txt", "s.txt"));
        Check("검사: 두 폴더의 같은 이름을 한 폴더로",
            Msg(plan, 0) == "목록의 다른 파일과 이름이 겹칩니다." && Msg(plan, 1) == "목록의 다른 파일과 이름이 겹칩니다.");

        plan = PlanOf(d2, Entry(d1, "t.txt", "t.txt"));
        Check("검사: 옮기면 이름 그대로여도 Moves",
            plan.Problems.Count == 0 && plan.Moves.Count == 1 && plan.MoveCount == 1 && plan.RenameCount == 0);
        plan = PlanOf(d2, Entry(d1, "u.txt", "u2.txt"));
        Check("검사: 옮기면서 이름도 바꾸면 둘 다 센다", plan.MoveCount == 1 && plan.RenameCount == 1);
        plan = PlanOf(null, Entry(d1, "w.txt", "w2.txt"));
        Check("검사: 이름만 바꾸면 RenameCount", plan.MoveCount == 0 && plan.RenameCount == 1
            && plan.Moves[0].From == Path.Combine(d1, "w.txt") && plan.Moves[0].To == Path.Combine(d1, "w2.txt") && plan.Moves[0].Index == 0);

        string longDir = Path.Combine(dir, new string('x', 260));
        Check("검사: 경로 길이", Msg(PlanOf(longDir, Entry(d1, "w.txt", "w.txt")), 0) == "전체 경로가 너무 깁니다(260자 이상).");
    }
}
