using FileRenamer;

static partial class Tests
{
    static void RulesTests()
    {
        string s, e;
        NameParts.Split("계획서.최종.hwp", out s, out e); Check("나누기: 마지막 점", s == "계획서.최종" && e == "hwp");
        NameParts.Split("README", out s, out e);         Check("나누기: 확장자 없음", s == "README" && e == "");
        NameParts.Split(".gitignore", out s, out e);     Check("나누기: 점으로 시작", s == ".gitignore" && e == "");
        Check("합치기", NameParts.Join("a", "txt") == "a.txt" && NameParts.Join("a", "") == "a");
        Check("교체: 대소문자 무시", Rules.Replace("Report_report", "REPORT", "보고", false) == "보고_보고");
        Check("교체: 대소문자 구분", Rules.Replace("Report_report", "report", "보고", true) == "Report_보고");
        Check("교체: 빈 문자열로 지우기", Rules.Replace("계획서(최종)", "(최종)", "", true) == "계획서");
        Check("교체: 찾을 문자열 비면 그대로", Rules.Replace("abc", "", "x", true) == "abc");
        Check("앞에 추가", Rules.Add("계획서", "2026_", true) == "2026_계획서");
        Check("뒤에 추가", Rules.Add("계획서", "_v2", false) == "계획서_v2");
        Check("전체 지우기", Rules.ClearAll("계획서") == "");
        Check("선택 지우기: 앞 1번째부터 3글자", Rules.DeleteRange("2026_계획서", false, 1, 3) == "6_계획서");
        Check("선택 지우기: 뒤 1번째부터 2글자", Rules.DeleteRange("계획서_v2", true, 1, 2) == "계획서_");
        Check("선택 지우기: 넘치면 있는 만큼", Rules.DeleteRange("abc", false, 2, 10) == "a" && Rules.DeleteRange("abc", false, 9, 1) == "abc");
        string nfd = "계획서_가나다".Normalize(System.Text.NormalizationForm.FormD);   // macOS 등에서 온 이름
        Check("교체: 분해형(NFD) 이름에서도 찾음", Rules.Replace(nfd, "계획서", "결과", true) == "결과_가나다", Rules.Replace(nfd, "계획서", "결과", true));
        Check("교체: 분해형에서 못 찾으면 그대로", (object)Rules.Replace(nfd, "없음", "x", true) == (object)nfd);
        Check("교체: 그대로 찾히면 정규화하지 않음", Rules.Replace(nfd + "_ab", "ab", "cd", true) == nfd + "_cd");
        Check("선택 지우기: 분해형은 글자 단위로", Rules.DeleteRange(nfd, true, 1, 2) == "계획서_가", Rules.DeleteRange(nfd, true, 1, 2));
        Check("선택 지우기: 범위 밖이면 그대로", (object)Rules.DeleteRange(nfd, false, 99, 1) == (object)nfd);
        Check("숫자 남기기", Rules.KeepDigits("2026년 3월_계획12") == "2026312");
        Check("숫자 지우기", Rules.RemoveDigits("2026년 3월_계획12") == "년 월_계획");
        Check("확장자 변경", Rules.ChangeExtension("a.HWP", ".hwpx") == "a.hwpx" && Rules.ChangeExtension("README", "txt") == "README.txt");
        Check("확장자 없애기", Rules.ChangeExtension("a.b.txt", "") == "a.b");
    }
}
