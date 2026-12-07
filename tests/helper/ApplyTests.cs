using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        string tdir = Path.Combine(dir, new string('y', 230 - dir.Length - 1));
        Touch(tdir, "a.txt");
        ApplyPlan tp = PlanOf(null, Entry(tdir, "a.txt", "b.txt"));
        Check("검사: 임시 경로가 길면 거절", tp.Moves[0].To.Length < 260 && Msg(tp, 0) == "전체 경로가 너무 깁니다(260자 이상).");
        Check("검사: 경로 길이", Msg(PlanOf(longDir, Entry(d1, "w.txt", "w.txt")), 0) == "전체 경로가 너무 깁니다(260자 이상).");

        // 적용 되돌리기 검사: 되돌릴 이동(From=지금 위치, To=원래 자리)
        string d4 = Path.Combine(dir, "d4");
        Touch(d4, "p.txt"); Touch(d4, "q.txt"); Touch(d4, "o.txt");
        List<Problem> rp = Validator.CheckReverse(new List<Move> {
            new Move { From = Path.Combine(d4, "p.txt"), To = Path.Combine(d4, "q.txt"), Index = 0 },
            new Move { From = Path.Combine(d4, "q.txt"), To = Path.Combine(d4, "p.txt"), Index = 1 },
            new Move { From = Path.Combine(d4, "없음.txt"), To = Path.Combine(d4, "z.txt"), Index = 2 } });
        Check("되돌리기 검사: 맞바꾸기는 허용, 지금 위치에 없으면 문제",
            rp.Count == 1 && rp[0].Index == 2 && rp[0].Message == "원본 파일이 없습니다(옮겨졌거나 이름이 바뀌었습니다).");
        rp = Validator.CheckReverse(new List<Move> { new Move { From = Path.Combine(d4, "p.txt"), To = Path.Combine(d4, "o.txt"), Index = 3 } });
        Check("되돌리기 검사: 원래 자리에 다른 파일", rp.Count == 1 && rp[0].Index == 3 && rp[0].Message == "같은 이름의 파일이 이미 있습니다.");
    }

    static void ApplierTests(string dir)
    {
        string d1 = Path.Combine(dir, "d1"), d2 = Path.Combine(dir, "d2");
        Directory.CreateDirectory(d1);
        Directory.CreateDirectory(d2);
        File.WriteAllText(Path.Combine(d1, "A.txt"), "A의 내용");
        File.WriteAllText(Path.Combine(d1, "B.txt"), "B의 내용");
        File.WriteAllText(Path.Combine(d1, "보고서.HWP"), "h");
        File.WriteAllText(Path.Combine(d1, "t.txt"), "t");

        RenameList L = new RenameList();
        L.AddPaths(new string[] { Path.Combine(d1, "A.txt"), Path.Combine(d1, "B.txt"), Path.Combine(d1, "보고서.HWP") });
        L.Items[0].SetNewName("B.txt");
        L.Items[1].SetNewName("A.txt");
        L.Items[2].SetNewName("보고서.hwp");
        ApplyPlan plan = Validator.Plan(L.Items, null);
        ApplyResult r = Applier.Run(plan.Moves);
        Check("적용: 맞바꾸기", r.Success && File.ReadAllText(Path.Combine(d1, "B.txt")) == "A의 내용" && File.ReadAllText(Path.Combine(d1, "A.txt")) == "B의 내용");
        Check("적용: 대소문자만 변경", Directory.GetFiles(d1, "보고서.*").Select(Path.GetFileName).Single() == "보고서.hwp");
        Check("적용: 임시 파일 남지 않음", Directory.GetFiles(d1).All(f => !Path.GetFileName(f).StartsWith("~fr")));

        L.Commit(plan.Moves);
        Check("반영: 현재 이름·되돌리기 비움", L.Items[0].CurrentName == "B.txt" && L.Items[0].LoadedName == "A.txt" && !L.Items[0].Changed && !L.CanUndo && !L.CanRedo && L.LastApplied != null);
        ApplyResult back = Applier.Run(Applier.Reverse(L.LastApplied));
        L.CommitUndo();
        Check("적용 되돌리기", back.Success && File.ReadAllText(Path.Combine(d1, "A.txt")) == "A의 내용" && File.ReadAllText(Path.Combine(d1, "B.txt")) == "B의 내용"
            && L.Items[0].CurrentName == "A.txt" && !L.Items[0].Changed && L.LastApplied == null);

        // 다른 폴더로 옮기기
        FileEntry te = Entry(d1, "t.txt", "t.txt");
        ApplyPlan mp = Validator.Plan(new List<FileEntry> { te }, d2);
        r = Applier.Run(mp.Moves);
        Check("적용: 다른 폴더로 옮김", r.Success && File.Exists(Path.Combine(d2, "t.txt")) && !File.Exists(Path.Combine(d1, "t.txt")));

        // 대상 폴더가 없으면 실패하고 원래대로
        Move bad = new Move { From = Path.Combine(d2, "t.txt"), To = Path.Combine(dir, "없는폴더", "t.txt"), Index = 0 };
        r = Applier.Run(new List<Move> { bad });
        Check("적용 실패: 대상 폴더 없음", !r.Success && File.Exists(bad.From) && r.Errors.Count > 0 && r.Errors[0].StartsWith("t.txt: ") && r.Stranded.Count == 0
            && Directory.GetFiles(d2).All(f => !Path.GetFileName(f).StartsWith("~fr")));

        // 열려 있는 파일이 섞이면 전부 원래대로
        string[] three = { "x1.txt", "locked.txt", "x2.txt" };
        foreach (string n in three) File.WriteAllText(Path.Combine(d1, n), n);
        List<Move> ms = new List<Move>();
        for (int i = 0; i < three.Length; i++)
            ms.Add(new Move { From = Path.Combine(d1, three[i]), To = Path.Combine(d1, "new" + i + ".txt"), Index = i });
        using (new FileStream(Path.Combine(d1, "locked.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            r = Applier.Run(ms);
        }
        Check("적용 실패: 전부 원래대로", !r.Success && three.All(n => File.Exists(Path.Combine(d1, n)))
            && ms.All(m => !File.Exists(m.To)) && Directory.GetFiles(d1).All(f => !Path.GetFileName(f).StartsWith("~fr")) && r.Stranded.Count == 0);
        Check("적용 실패: 내용 보존", File.ReadAllText(Path.Combine(d1, "x1.txt")) == "x1.txt" && File.ReadAllText(Path.Combine(d1, "x2.txt")) == "x2.txt");
        Check("적용 실패: 이유에 파일 이름", r.Errors.Any(e => e.StartsWith("locked.txt")));
        Check("적용 실패: 사용 중 문구", r.Errors.Any(e => e == "locked.txt: 다른 프로그램이 사용 중입니다."), string.Join("|", r.Errors.ToArray()));

        // 2단계에서 실패(대상이 이미 있음): 1단계 이동까지 되돌림
        File.WriteAllText(Path.Combine(d1, "p.txt"), "p");
        File.WriteAllText(Path.Combine(d1, "q.txt"), "q");
        File.WriteAllText(Path.Combine(d1, "exists.txt"), "e");
        List<Move> m2 = new List<Move> {
            new Move { From = Path.Combine(d1, "p.txt"), To = Path.Combine(d1, "p2.txt"), Index = 0 },
            new Move { From = Path.Combine(d1, "q.txt"), To = Path.Combine(d1, "exists.txt"), Index = 1 } };
        r = Applier.Run(m2);
        Check("적용 실패: 2단계 실패도 원래대로", !r.Success && File.ReadAllText(Path.Combine(d1, "p.txt")) == "p" && File.ReadAllText(Path.Combine(d1, "q.txt")) == "q"
            && File.ReadAllText(Path.Combine(d1, "exists.txt")) == "e" && !File.Exists(Path.Combine(d1, "p2.txt")) && Directory.GetFiles(d1).All(f => !Path.GetFileName(f).StartsWith("~fr")));

        // 목록을 바꾸면 적용 되돌리기는 막힌다
        RenameList L2 = new RenameList();
        L2.AddPaths(new string[] { Path.Combine(d1, "p.txt"), Path.Combine(d1, "q.txt") });
        L2.Items[0].SetNewName("z.txt");
        ApplyPlan p2 = Validator.Plan(L2.Items, null);
        Check("계획 1건", p2.Moves.Count == 1);
        Check("적용 2", Applier.Run(p2.Moves).Success);
        L2.Commit(p2.Moves);
        Check("반영 2", L2.LastApplied != null && L2.Items[0].CurrentName == "z.txt");
        L2.Sort(SortColumn.CurrentName, true);
        Check("정렬하면 적용 되돌리기 불가", L2.LastApplied == null);
    }
}
