using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace FileRenamer
{
    class ApplyResult
    {
        public bool Success;
        public List<string> Errors = new List<string>();     // "파일이름: 이유"
        public List<string> Stranded = new List<string>();   // 되돌리지 못한 파일의 현재 전체 경로
    }

    // 두 단계로 이름을 바꾼다. 1단계: 모두 임시 이름으로, 2단계: 임시 이름에서 최종 이름으로.
    // 덮어쓰지 않으며, 어느 단계에서든 실패하면 이미 한 이동을 모두 되돌린다.
    static class Applier
    {
        const string TempPrefix = "~fr";
        public const int TempNameLength = 35;   // TempPrefix + Guid("N") 32자

        public static List<Move> Reverse(IList<Move> moves)
        {
            List<Move> r = new List<Move>();
            foreach (Move m in moves)
                r.Add(new Move { From = m.To, To = m.From, Index = m.Index });
            return r;
        }

        public static ApplyResult Run(IList<Move> moves)
        {
            ApplyResult result = new ApplyResult();
            int n = moves.Count;
            string[] temp = new string[n];
            int stage1 = 0;   // 임시 이름으로 옮긴 개수
            int stage2 = 0;   // 최종 이름으로 옮긴 개수
            bool failed = false;

            for (int i = 0; i < n && !failed; i++)
            {
                try
                {
                    temp[i] = Path.Combine(Path.GetDirectoryName(moves[i].From), TempPrefix + Guid.NewGuid().ToString("N"));
                    File.Move(moves[i].From, temp[i]);
                    stage1++;
                }
                catch (Exception ex) { AddError(result, moves[i], ex); failed = true; }
            }
            for (int i = 0; i < stage1 && !failed; i++)
            {
                try { File.Move(temp[i], moves[i].To); stage2++; }
                catch (Exception ex) { AddError(result, moves[i], ex); failed = true; }
            }

            if (!failed) { result.Success = true; return result; }

            // 되돌리기: 최종 이름 -> 임시 이름 -> 원래 이름 (역순)
            for (int i = stage2 - 1; i >= 0; i--)
            {
                try { File.Move(moves[i].To, temp[i]); }
                catch (Exception ex) { Strand(result, moves[i], moves[i].To, ex); temp[i] = null; }
            }
            for (int i = stage1 - 1; i >= 0; i--)
            {
                if (temp[i] == null) continue;
                try { File.Move(temp[i], moves[i].From); }
                catch (Exception ex) { Strand(result, moves[i], temp[i], ex); }
            }
            return result;
        }

        static void AddError(ApplyResult r, Move m, Exception ex)
        {
            r.Errors.Add(Path.GetFileName(m.From) + ": " + Describe(ex));
        }

        static void Strand(ApplyResult r, Move m, string currentPath, Exception ex)
        {
            r.Errors.Add(Path.GetFileName(m.From) + ": 원래대로 되돌리지 못했습니다. " + Describe(ex));
            r.Stranded.Add(currentPath);
        }

        static string Describe(Exception ex)
        {
            if (ex is UnauthorizedAccessException) return "권한이 없습니다.";
            if (ex is PathTooLongException) return "전체 경로가 너무 깁니다(260자 이상).";
            if (ex is DirectoryNotFoundException) return "폴더를 찾을 수 없습니다.";
            if (ex is FileNotFoundException) return "파일을 찾을 수 없습니다.";
            if (ex is IOException)
            {
                int code = Marshal.GetHRForException(ex) & 0xFFFF;
                if (code == 32 || code == 33) return "다른 프로그램이 사용 중입니다.";
                if (code == 80 || code == 183) return "같은 이름의 파일이 이미 있습니다.";
            }
            return ex.Message;
        }
    }
}
