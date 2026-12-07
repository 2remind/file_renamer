using System;
using System.Collections.Generic;
using System.IO;

namespace FileRenamer
{
    class Move
    {
        public string From, To;
        public int Index;
    }

    class Problem
    {
        public int Index;      // 목록의 줄 번호. 목록에 없는 파일이면 -1
        public string Name;    // 알릴 때 쓰는 파일 이름(지금 이름)
        public string Message;
    }

    class ApplyPlan
    {
        public List<Move> Moves = new List<Move>();
        public List<Problem> Problems = new List<Problem>();
        public int RenameCount, MoveCount;
    }

    // 적용할 이름 변경·이동 계획을 세우고 문제를 찾는다. 문제가 하나라도 있으면 적용하지 않는다.
    static class Validator
    {
        const string ForbiddenMessage = "쓸 수 없는 문자가 있습니다: \\ / : * ? \" < > |";

        static readonly string[] Reserved = { "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };

        public static ApplyPlan Plan(IList<FileEntry> items, string moveDir)
        {
            ApplyPlan plan = new ApplyPlan();
            bool moving = !string.IsNullOrEmpty(moveDir);
            StringComparer ic = StringComparer.OrdinalIgnoreCase;

            for (int i = 0; i < items.Count; i++)
            {
                FileEntry e = items[i];
                string dir = moving ? moveDir : e.Dir;
                bool moved = moving && !ic.Equals(TrimSep(moveDir), TrimSep(e.Dir));
                if (!moved && !e.Changed) continue;
                Move mv = new Move();
                mv.Index = i;
                mv.From = e.FullPath;
                mv.To = TrimSep(dir) + "\\" + e.NewName;
                plan.Moves.Add(mv);
                if (moved) plan.MoveCount++;
                if (e.Changed) plan.RenameCount++;
            }

            HashSet<string> sources = new HashSet<string>(ic);
            Dictionary<string, int> targetCount = new Dictionary<string, int>(ic);
            foreach (Move mv in plan.Moves)
            {
                sources.Add(mv.From);
                int n;
                targetCount.TryGetValue(mv.To, out n);
                targetCount[mv.To] = n + 1;
            }

            foreach (Move mv in plan.Moves)
            {
                string msg = Check(items[mv.Index], mv, sources, targetCount);
                if (msg != null)
                {
                    Problem p = new Problem();
                    p.Index = mv.Index;
                    p.Name = Path.GetFileName(mv.From);
                    p.Message = msg;
                    plan.Problems.Add(p);
                }
            }
            return plan;
        }

        // 적용 되돌리기용 검사. moves는 되돌릴 이동(From=지금 위치, To=원래 자리)이다.
        // Index는 그대로 문제에 옮긴다(목록에서 뺀 파일은 -1).
        public static List<Problem> CheckReverse(IList<Move> moves)
        {
            List<Problem> problems = new List<Problem>();
            HashSet<string> sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Move mv in moves) sources.Add(mv.From);
            foreach (Move mv in moves)
            {
                string msg = null;
                if (!SafeExists(mv.From)) msg = "원본 파일이 없습니다(옮겨졌거나 이름이 바뀌었습니다).";
                else if (!sources.Contains(mv.To) && SafeExists(mv.To)) msg = "같은 이름의 파일이 이미 있습니다.";
                if (msg != null) problems.Add(new Problem { Index = mv.Index, Name = Path.GetFileName(mv.From), Message = msg });
            }
            return problems;
        }

        static string TrimSep(string dir)
        {
            return dir.TrimEnd('\\', '/');
        }

        static string Check(FileEntry e, Move mv, HashSet<string> sources, Dictionary<string, int> targetCount)
        {
            if (!SafeExists(mv.From)) return "원본 파일이 없습니다(옮겨졌거나 이름이 바뀌었습니다).";
            string stem = e.NewStem ?? "", ext = e.NewExt ?? "";
            if (stem == "") return "이름이 비어 있습니다.";
            if (HasForbidden(stem) || HasForbidden(ext)) return ForbiddenMessage;
            // 윈도우는 끝의 공백·마침표를 떼고 만든다. 이름 부분 끝의 '.'(a..txt)은 괜찮다.
            string name = e.NewName;
            if (name.EndsWith(" ") || name.EndsWith(".")) return "이름 끝에 공백이나 마침표를 쓸 수 없습니다.";
            foreach (string r in Reserved)
                if (string.Equals(stem, r, StringComparison.OrdinalIgnoreCase)) return "윈도우 예약 이름입니다.";
            if (mv.To.Length >= 260 || Path.GetDirectoryName(mv.From).Length + 1 + Applier.TempNameLength >= 260) return "전체 경로가 너무 깁니다(260자 이상).";
            if (targetCount[mv.To] > 1) return "목록의 다른 파일과 이름이 겹칩니다.";
            if (!sources.Contains(mv.To) && SafeExists(mv.To)) return "같은 이름의 파일이 이미 있습니다.";
            return null;
        }

        static bool HasForbidden(string s)
        {
            foreach (char c in s)
                if (c < ' ' || "\\/:*?\"<>|".IndexOf(c) >= 0) return true;
            return false;
        }

        static bool SafeExists(string path)
        {
            try { return File.Exists(path) || Directory.Exists(path); }
            catch (Exception) { return false; }
        }
    }
}
