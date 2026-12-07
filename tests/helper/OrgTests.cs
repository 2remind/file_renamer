using System.Collections.Generic;
using FileRenamer;

static partial class Tests
{
    static void OrgMatcherTests()
    {
        Check("정규화: 학교급 줄임", OrgMatcher.Normalize("남성초등학교") == "남성초" && OrgMatcher.Normalize("청주중학교") == "청주중");
        Check("정규화: 유치원·고교", OrgMatcher.Normalize("산남유치원") == "산남유" && OrgMatcher.Normalize("청주고등학교") == "청주고");
        Check("정규화: 충청북도·기호 제거", OrgMatcher.Normalize("충청북도 청주교육지원청(행정과)") == "청주교육지원청행정과");
        var orgs = new List<string> { "청주교육지원청", "남성유", "청주중", "청주중앙초", "덕성유" };
        Check("찾기: 정식 이름", OrgMatcher.Match("2026 계획서_남성유치원.hwp", orgs) == 1);
        Check("찾기: 가장 긴 이름 우선", OrgMatcher.Match("청주중앙초등학교 제출.hwp", orgs) == 3);
        Check("찾기: 없음", OrgMatcher.Match("계획서(오타).hwp", orgs) == -1);
        Check("찾기: 확장자는 보지 않음", OrgMatcher.Match("자료.덕성유", orgs) == -1);
        string nfd = "남성유치원".Normalize(System.Text.NormalizationForm.FormD) + ".hwp";
        Check("찾기: 풀어쓴 한글(NFD)", OrgMatcher.Match(nfd, orgs) == 1);
        Check("찾기: 길이 같으면 앞선 것", OrgMatcher.Match("남성유_덕성유.hwp", orgs) == 1);
    }
}
