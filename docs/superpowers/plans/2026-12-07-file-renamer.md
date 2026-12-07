# 파일 이름 일괄 변경 도우미 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 파일 여러 개를 불러와 여러 이름 바꾸기 기능(직제순 번호 붙이기 포함)으로 바뀔 이름을 미리 보고, [실제 적용] 때만 안전하게 한꺼번에 이름을 바꾸는(필요하면 다른 폴더로 옮기는) Windows 프로그램 `FileRenamer.exe`를 만든다.

**Architecture:**
- 화면이 없는 로직을 작은 파일로 나누고 시험 프로그램으로 점검한다. 로직은 이름 규칙, 직제 맞추기, 목록 모델과 되돌리기, 검사, 두 단계 적용, 저장소다.
- WinForms 화면(`MainForm`, `OrgEditorForm`)은 이 로직을 부르기만 한다.
- 기본 직제는 `기관현황.xlsx`를 TSV로 변환해 exe에 리소스로 넣는다.

**Tech Stack:**
- C# 5, .NET Framework 4.x WinForms
- 윈도우 기본 `csc.exe`로 빌드한다. 외부 라이브러리는 쓰지 않는다.
- 시험은 Git Bash에서 `sh tests/helper/run.sh`로 돌린다.

**Spec:** `docs/superpowers/specs/2026-12-07-file-renamer-design.md` (섹션 번호 §는 이 설계서 기준)

## Global Constraints

- **컴파일러**: `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. **C# 5 문법까지만** 쓴다. `$"..."`, `?.`, `nameof`, 식 본문 멤버(`=>` 속성·메서드), `using static`은 쓰지 않는다.
- **참조**: `Microsoft.CSharp.dll`, `System.Core.dll`, `System.Xml.dll`, `System.Xml.Linq.dll`, `System.Windows.Forms.dll`, `System.Drawing.dll`, `System.IO.Compression.dll`, `System.IO.Compression.FileSystem.dll`. NuGet은 쓰지 않는다.
- **이름**
  - 네임스페이스 `FileRenamer`, 출력 `dist\FileRenamer.exe`
  - 제품명 '파일 이름 일괄 변경 도우미', 첫 버전 `1.0.0`
- **사용자 데이터**: `%APPDATA%\FileRenamer\`에 `orgs.xml`(직제)과 `settings.xml`(설정)을 둔다.
- **화면 문구**: 한국어
- **확장자**: '확장자 변경'을 뺀 모든 이름 규칙은 마지막 `.` 앞의 **이름 부분(stem)**에만 작용한다. 점이 없거나 `.`으로 시작하는 이름은 전체가 stem이다. (§6)
- **실제 적용**: '적용 대상' 설정과 무관하게 **목록 전체**에 작용한다. (§8.0)
- **외부 통신**: `version.json`을 읽기만 한다. 파일 이름이나 내용은 어디로도 보내지 않는다.
- **커밋**
  - 커밋 메시지는 한국어로 쓰고, 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`을 붙인다.
  - 커밋 이메일은 이미 `347640779+2remind@users.noreply.github.com`으로 설정되어 있다.

## Review Focus

- **다른 프로그램(한글 등)이 열고 있는 파일이 섞인 적용**: 사용자는 아무 파일도 바뀌지 않고, 어떤 파일 때문인지 알려 주기를 기대한다. → Task 8
- **대소문자만 바꾸는 경우** (`보고서.HWP` → `보고서.hwp`, `A.txt` → `a.txt`): 자기 자신과의 충돌로 막지 않고 실제로 바뀌어야 한다. → Task 7, Task 8
- **불러온 뒤 탐색기에서 지우거나 이름을 바꾼 파일**: 적용 전에 '원본 없음'으로 막아야 한다. → Task 7
- **옮기기 대상 폴더에 같은 이름이 이미 있거나, 서로 다른 폴더의 같은 이름 파일 둘을 한 폴더로 옮기는 경우**: 덮어쓰지 않고 충돌로 막아야 한다. → Task 7
- **macOS에서 만든 zip을 푼 파일처럼 한글이 풀어쓰기(NFD)로 저장된 이름**: 직제 기관을 정상적으로 찾아야 한다. → Task 2

---

## File Structure

```
file_renamer/
  build.bat                 csc 한 줄 빌드 → dist\FileRenamer.exe (리소스·매니페스트·아이콘 포함)
  version.json              { "version": "1.0.0" }
  .gitignore                dist/, .omc/
  file_renamer.ico          프로그램 아이콘
  data/orgs_default.tsv     기본 직제(지역\t기관, UTF-8, 제목 줄 없음)
  tools/gen_orgs.sh         기관현황.xlsx → data/orgs_default.tsv
  tools/GenOrgs.cs          위 변환기의 Main (src/XlsxReader.cs, src/OrgData.cs와 함께 컴파일)
  src/
    AssemblyInfo.cs         제품명·버전
    app.manifest            dpiAware
    Program.cs              진입점
    NameParts.cs            stem/확장자 나누기·합치기
    Rules.cs                이름 규칙(교체·추가·지우기·숫자·확장자)
    NaturalCompare.cs       StrCmpLogicalW 자연 정렬
    FileEntry.cs            목록 한 줄
    RenameList.cs           목록 모델: 추가·빼기·정렬·순서·규칙 적용·번호·되돌리기·적용 반영
    OrgMatcher.cs           기관명 정규화와 찾기
    OrgData.cs              지역·기관 데이터, TSV, 기본 데이터 리소스
    XlsxReader.cs           xlsx 행 읽기
    OrgStore.cs             orgs.xml 저장소
    Settings.cs             settings.xml
    Validator.cs            적용 계획(Move 목록)과 문제 검사
    Applier.cs              두 단계 적용·실패 시 되돌리기
    UpdateCheck.cs          새 버전 확인
    MainForm.cs             메인 화면
    OrgEditorForm.cs        직제 편집 창
  tests/helper/
    run.sh                  Program.cs를 뺀 src + 시험을 컴파일·실행
    TestMain.cs             Check, Main, 임시 폴더 도우미
    RulesTests.cs, OrgTests.cs, ListTests.cs, ApplyTests.cs, FormTests.cs
```

시험 출력 형식은 `edufine_recipients`와 같다. 각 줄은 `PASS 이름` 또는 `FAIL 이름 — 세부`이고, 마지막 줄은 `PASS n / FAIL m`이다. 실패가 있으면 종료 코드가 1이다.

---

### Task 1: 뼈대, 빌드, 시험 실행기, 이름 규칙

**Files:**
- Create: `.gitignore`, `version.json`, `build.bat`, `src/AssemblyInfo.cs`, `src/app.manifest`, `src/Program.cs`, `src/NameParts.cs`, `src/Rules.cs`
- Create: `tests/helper/run.sh`, `tests/helper/TestMain.cs`, `tests/helper/RulesTests.cs`
- Create (이 task 끝): `AGENTS.md`들 (deepinit)

**Interfaces:**
- Produces:
  - `static class NameParts { static void Split(string fileName, out string stem, out string ext); static string Join(string stem, string ext); }`. `ext`는 점을 뺀 확장자이고, 없으면 `""`이다. `Join`은 `ext == ""`이면 stem만 돌려준다.
  - `static class Rules`
    - `string Replace(string stem, string find, string with, bool caseSensitive)`
    - `string Add(string stem, string text, bool front)`
    - `string ClearAll(string stem)`
    - `string DeleteRange(string stem, bool fromEnd, int start, int count)`. `start`는 1부터 센다.
    - `string KeepDigits(string stem)`
    - `string RemoveDigits(string stem)`
    - `string ChangeExtension(string fileName, string newExt)`. 앞의 `.`은 무시하고, `""`이면 확장자를 없앤다.
  - 시험 도우미: `static partial class Tests { static void Check(string name, bool ok, string detail = ""); static string NewTempDir(); }`, `static int Main(string[] args)`

- [ ] **Step 1: 뼈대 파일 작성**
  - `build.bat`: `edufine_recipients/build.bat`과 같은 구조에 다음을 더한다.
    - 위 Global Constraints의 참조 전체
    - `/win32manifest:src\app.manifest`
    - `/resource:data\orgs_default.tsv,FileRenamer.orgs_default.tsv` (파일이 생기는 Task 3부터 필요하다. 그 전에는 해당 줄을 `if exist`로 감싼다.)
    - 출력 `dist\FileRenamer.exe`
  - `run.sh`: `edufine_recipients/tests/helper/run.sh`를 본뜬다. 참조, 리소스 옵션, `/main:Tests`, 출력 `dist\test\Tests.exe`를 맞춘다.
  - `app.manifest`: `<dpiAware>true/PM</dpiAware>`와 `<dpiAwareness>PerMonitorV2</dpiAwareness>`를 넣는다.
  - `Program.cs`: 지금은 빈 `Form`을 띄우는 진입점이다. Task 9에서 `MainForm`으로 바꾼다.

- [ ] **Step 2: 실패하는 시험 작성** (`RulesTests.cs`, `Main`에서 `RulesTests()` 호출)

```csharp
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
Check("숫자 남기기", Rules.KeepDigits("2026년 3월_계획12") == "2026312");
Check("숫자 지우기", Rules.RemoveDigits("2026년 3월_계획12") == "년 월_계획");
Check("확장자 변경", Rules.ChangeExtension("a.HWP", ".hwpx") == "a.hwpx" && Rules.ChangeExtension("README", "txt") == "README.txt");
Check("확장자 없애기", Rules.ChangeExtension("a.b.txt", "") == "a.b");
```

- [ ] **Step 3: 실행해 실패 확인**
  - 실행: `sh tests/helper/run.sh`
  - 기대: 컴파일 오류(`NameParts`/`Rules` 없음)

- [ ] **Step 4: `NameParts`, `Rules` 구현**
  - `DeleteRange`: `fromEnd`이면 끝에서 `start`번째 글자부터 앞쪽으로 `count`글자를 지운다. 예: `"계획서_v2"`, 뒤 1번째부터 2글자 → `"v2"`가 지워진다. `start < 1`이나 `count < 1`이면 그대로 둔다.

- [ ] **Step 5: 실행해 통과 확인**
  - 실행: `sh tests/helper/run.sh`
  - 기대: 마지막 줄 `PASS 18 / FAIL 0`
  - 이어서 `cmd //c build.bat`를 실행해 `dist\FileRenamer.exe`가 생기는지 확인한다.

- [ ] **Step 6: AGENTS.md 만들기**
  - `/oh-my-claudecode:deepinit` 스킬을 실행한다. (작업 지침: 새 프로젝트는 기본 구조를 만든 직후 생성)
  - 'Manual Notes'에 `edufine_recipients/AGENTS.md`처럼 다음을 적는다.
    - 작업 지침은 상위 `CLAUDE.md`를 따른다는 것
    - C# 5 제한
  - 플러그인이 없으면 사용자에게 알린다.

- [ ] **Step 7: 커밋**
  - `git add -A && git commit -m "뼈대, 빌드, 시험 실행기, 이름 규칙"`

---

### Task 2: 직제 기관 찾기 (OrgMatcher)

**Files:**
- Create: `src/OrgMatcher.cs`, `tests/helper/OrgTests.cs`

**Interfaces:**
- Consumes: `NameParts.Split`
- Produces:
  - `static class OrgMatcher { static string Normalize(string s); static int Match(string fileName, IList<string> orgs); }`
  - `Match`는 일치한 기관의 `orgs` 안 위치를 돌려주고, 없으면 `-1`이다. 확장자는 빼고 stem으로 비교한다.

- [ ] **Step 1: 실패하는 시험 작성** (`OrgTests.cs`의 `OrgMatcherTests()`)

```csharp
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
```

- [ ] **Step 2: 실행해 실패 확인** — `sh tests/helper/run.sh`, 기대: 컴파일 오류

- [ ] **Step 3: `OrgMatcher` 구현**
  - `Normalize`는 다음 순서로 처리한다. `cbe_pa_summary/cbe_pa/agencies.py`의 `normalize`와 같다.
    1. `Normalize(NFC)`
    2. 정규식 `[^0-9A-Za-z가-힣]` 제거
    3. 앞의 `충청북도` 제거
    4. `유치원→유`, `초등학교→초`, `중학교→중`, `고등학교→고`
  - `Match`: 정규화한 stem이 정규화한 기관명(빈 문자열 제외)을 `Contains`하면 후보로 본다. 후보 중 정규화 길이가 가장 긴 것을, 길이가 같으면 작은 위치를 택한다.

- [ ] **Step 4: 실행해 통과 확인** — 기대: `FAIL 0`

- [ ] **Step 5: 커밋** — `"직제 기관 찾기"`

---

### Task 3: 직제 데이터, xlsx 읽기, 기본 직제 리소스

**Files:**
- Create: `src/OrgData.cs`, `src/XlsxReader.cs`, `tools/GenOrgs.cs`, `tools/gen_orgs.sh`, `data/orgs_default.tsv`(생성물, 커밋함)
- Modify: `build.bat`(리소스 줄을 무조건 포함), `tests/helper/OrgTests.cs`

**Interfaces:**
- Produces:
  - `class OrgRegion { public string Name; public List<string> Orgs; }`
  - `class OrgData`
    - `public List<OrgRegion> Regions`
    - `static OrgData FromRows(IList<string[]> rows)`: 1행 제목 건너뜀, A=지역, B=기관
    - `static OrgData FromTsv(string text)`, `string ToTsv()`
    - `static OrgData LoadDefault()`: 리소스 `FileRenamer.orgs_default.tsv`
    - `OrgRegion Find(string regionName)`: 없으면 null
    - `OrgData Clone()`
  - `static class XlsxReader { static List<string[]> ReadRows(string path); }`
    - 시트 이름이 `기관현황`이면 그 시트, 아니면 첫 시트를 읽는다.
    - 형식 오류는 `InvalidDataException`(한국어 메시지)으로 알린다.
    - 다른 프로그램이 독점으로 잡고 있으면 `IOException`이 그대로 나온다.

- [ ] **Step 1: 실패하는 시험 작성** (`OrgDataTests(dir)`)
  - 시험 안에서 `ZipArchive`로 최소 xlsx를 만드는 도우미 `MakeXlsx(string path, string sheetName, string[][] rows)`를 둔다.
  - 이 도우미가 만드는 파일: `[Content_Types].xml`, `xl/workbook.xml`, `xl/_rels/workbook.xml.rels`, `xl/sharedStrings.xml`, `xl/worksheets/sheet1.xml`. 문자열은 shared string(`t="s"`)으로 넣는다.

```csharp
var rows = new List<string[]> {
  new[]{"지역","기관명","부서명"}, new[]{"청주","청주교육지원청","행정과"}, new[]{"청주","남성유"},
  new[]{"제천","제천학생회관"}, new[]{"제천","제천학생회관"}, new[]{"",""}, new[]{"청주","덕성유"} };
var d = OrgData.FromRows(rows);
Check("직제: 지역 순서는 처음 나온 순서", string.Join("|", d.Regions.Select(r => r.Name)) == "청주|제천");
Check("직제: 기관 직제순", string.Join("|", d.Find("청주").Orgs) == "청주교육지원청|남성유|덕성유");
Check("직제: 중복은 처음 것만", d.Find("제천").Orgs.Count == 1);
Check("직제: TSV 왕복", OrgData.FromTsv(d.ToTsv()).ToTsv() == d.ToTsv());
var x = Path.Combine(dir, "기관.xlsx");
MakeXlsx(x, "기관현황", rows.Select(r => r).ToArray());
var read = XlsxReader.ReadRows(x);
Check("xlsx: 행·열 읽기", read.Count == 7 && read[1][1] == "청주교육지원청" && read[1][2] == "행정과");
File.WriteAllText(Path.Combine(dir, "가짜.xlsx"), "not zip");
bool bad = false; try { XlsxReader.ReadRows(Path.Combine(dir, "가짜.xlsx")); } catch (InvalidDataException) { bad = true; }
Check("xlsx: 망가진 파일은 InvalidDataException", bad);
var def = OrgData.LoadDefault();
Check("기본 직제: 10개 지역", string.Join("|", def.Regions.Select(r => r.Name)) == "청주|충주|제천|보은|옥천|영동|진천|괴산증평|음성|단양");
Check("기본 직제: 409곳", def.Regions.Sum(r => r.Orgs.Count) == 409);
Check("기본 직제: 청주 첫 기관", def.Find("청주").Orgs[0] == "청주교육지원청");
```

  - `ReadRows`는 빈 칸을 건너뛴 셀(`r="C2"`처럼 열 주소가 띄어진 셀)도 열 위치를 맞춰 `""`로 채운다.

- [ ] **Step 2: 실행해 실패 확인** — 기대: 컴파일 오류

- [ ] **Step 3: `OrgData`, `XlsxReader` 구현**
  - `XlsxReader`는 다음 순서로 읽는다.
    1. `xl/workbook.xml`의 `<sheet name r:id>`에서 시트를 고른다.
    2. `xl/_rels/workbook.xml.rels`에서 그 시트의 경로를 찾는다.
    3. `xl/sharedStrings.xml`의 `<si>` 안 `<t>`를 모두 이어 붙인다(서식 있는 글자 대응).
    4. 셀을 읽는다. `t="s"`는 shared string, `t="inlineStr"`는 `<is><t>`, 그 밖에는 `<v>` 원문이다.
  - 셀 주소의 열 문자는 0부터 시작하는 번호로 바꾼다.
  - 파일은 `FileShare.ReadWrite`로 연다.

- [ ] **Step 4: 기본 직제 생성**
  - `tools/gen_orgs.sh`: `tools/GenOrgs.cs`, `src/XlsxReader.cs`, `src/OrgData.cs`를 `dist/tools/GenOrgs.exe`로 컴파일한다. 그다음 `GenOrgs.exe <xlsx> data/orgs_default.tsv`를 실행한다.
  - 기본 xlsx 경로: `../cbe_pa_summary/기관현황.xlsx`
  - 실행: `sh tools/gen_orgs.sh`
  - 기대: `data/orgs_default.tsv`가 409줄(UTF-8, BOM 없음)이고 첫 줄은 `청주\t청주교육지원청`이다.

- [ ] **Step 5: 실행해 통과 확인** — `sh tests/helper/run.sh`, 기대: `FAIL 0`

- [ ] **Step 6: 커밋** — `"직제 데이터, xlsx 읽기, 기본 직제"`

---

### Task 4: 저장소 (직제·설정)

**Files:**
- Create: `src/OrgStore.cs`, `src/Settings.cs`
- Modify: `tests/helper/OrgTests.cs`

**Interfaces:**
- Consumes: `OrgData`
- Produces:
  - `class OrgStore`
    - `OrgStore(string path)`
    - `static string DefaultPath`: `%APPDATA%\FileRenamer\orgs.xml`
    - `OrgData Load()`: 파일이 없으면 `OrgData.LoadDefault()`. 망가졌으면 `InvalidDataException`을 던지고 파일은 건드리지 않는다.
    - `void Save(OrgData data)`: 폴더가 없으면 만든다.
    - `void Reset()`: 파일을 지워 기본값으로 돌린다.
  - `class Settings`
    - 필드: `string Region = "청주"`, `bool OrgOrder = true`, `int Start = 1`, `int Step = 1`, `int Digits = 0`(0=자동), `bool Front = true`, `string Separator = "_"`, `string MoveDir = ""`, `int Width = 1000`, `int Height = 700`
    - `static Settings Load(string path)`: 없거나 망가졌으면 기본값
    - `void Save(string path)`
    - `static string DefaultPath`

- [ ] **Step 1: 실패하는 시험 작성** (`StoreTests(dir)`)

```csharp
var p = Path.Combine(dir, "a", "orgs.xml"); var st = new OrgStore(p);
Check("직제 저장소: 처음엔 기본값, 파일 안 만듦", st.Load().Regions.Count == 10 && !File.Exists(p));
var d = st.Load(); d.Find("단양").Orgs.Add("단양고"); d.Regions.Add(new OrgRegion { Name = "고교", Orgs = new List<string>{"청주고"} }); st.Save(d);
var again = new OrgStore(p).Load();
Check("직제 저장소: 저장·다시 읽기", again.Find("단양").Orgs.Last() == "단양고" && again.Find("고교").Orgs[0] == "청주고");
File.WriteAllText(p, "망가짐"); bool threw = false; try { st.Load(); } catch (InvalidDataException) { threw = true; }
Check("직제 저장소: 망가진 파일 알림·보존", threw && File.ReadAllText(p) == "망가짐");
st.Reset(); Check("직제 저장소: 기본값으로", !File.Exists(p) && st.Load().Regions.Count == 10);
var sp = Path.Combine(dir, "settings.xml");
var s = Settings.Load(sp); Check("설정: 기본값", s.Region == "청주" && s.OrgOrder && s.Separator == "_" && s.Digits == 0);
s.Region = "단양"; s.Separator = ""; s.MoveDir = @"D:\정리"; s.Save(sp);
var s2 = Settings.Load(sp); Check("설정: 저장·다시 읽기", s2.Region == "단양" && s2.Separator == "" && s2.MoveDir == @"D:\정리");
```

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현**: `XDocument`를 쓴다. `edufine_recipients/src/ListStore.cs`의 방식을 따른다.
- [ ] **Step 4: 실행해 통과 확인** — 기대: `FAIL 0`
- [ ] **Step 5: 커밋** — `"직제·설정 저장소"`

---

### Task 5: 목록 모델과 미리보기 되돌리기

**Files:**
- Create: `src/FileEntry.cs`, `src/NaturalCompare.cs`, `src/RenameList.cs`, `tests/helper/ListTests.cs`

**Interfaces:**
- Consumes: `NameParts`, `Rules`
- Produces:
  - `class FileEntry`
    - `public string LoadedName`: 불러올 때의 이름. 목록에서 빠질 때까지 바뀌지 않는다.
    - `public string Dir`
    - `public string CurrentName`: 디스크의 현재 이름
    - `public string NewName`: 미리보기 이름
    - `public string MatchedOrg`: null=번호를 직제순으로 붙이지 않음, `""`=못 찾음
    - `public string FullPath { get; }` = `Path.Combine(Dir, CurrentName)`
    - `public bool Changed { get; }` = `NewName != CurrentName` (서수 비교)
  - `static class NaturalCompare { static int Compare(string a, string b); }`: `shlwapi.dll`의 `StrCmpLogicalW`
  - `enum SortColumn { CurrentName, NewName, Folder }`
  - `class RenameList`
    - `public IList<FileEntry> Items { get; }`: 읽기 전용
    - `int AddPaths(IEnumerable<string> paths)`
    - `void Remove(IList<int> indices)`, `void Clear()`
    - `void Sort(SortColumn col, bool ascending)`
    - `IList<int> MoveBy(IList<int> indices, int delta)`: 옮긴 뒤 선택 위치를 돌려준다.
    - `IList<int> MoveTo(IList<int> indices, int insertBefore)`: 끌어 놓기용
    - `void ApplyStem(Func<string,string> f, IList<int> targets)`, `void ApplyName(Func<string,string> f, IList<int> targets)`
      - `targets == null`이면 전체다. 빈 목록이면 아무것도 하지 않고 되돌리기에도 쌓지 않는다.
    - `void ResetNames()`
    - `bool CanUndo`, `bool CanRedo`, `void Undo()`, `void Redo()`
    - `event EventHandler Changed`
  - 되돌리기 최대 100단계 (§7)

- [ ] **Step 1: 실패하는 시험 작성** (`ListTests(dir)`)
  - 시험 폴더 `dir\src`에 다음 파일을 만든다: `b10.txt`, `b2.txt`, `a.hwp`. 그리고 숨김 파일 `desktop.ini`(Hidden|System 속성)도 만든다.

```csharp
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
```

  - `Names(L)`는 `CurrentName`들을, `New(L)`은 `NewName`들을 `|`로 이은 문자열이다.
  - `ClearAll` 뒤의 이름은 `NameParts.Join("", "txt") == ".txt"`다.
  - **아무것도 바뀌지 않는 동작은 되돌리기에 쌓지 않는다.** 예: 0개 추가, 맨 위에서 위로 옮기기.

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현**
  - 스냅숏은 `List<Tuple<FileEntry, string NewName, string MatchedOrg>>`(순서 포함)이다.
  - 목록을 바꾸는 모든 공개 동작은 바꾸기 전 스냅숏을 undo에 넣고 redo를 비운 다음 `Changed`를 발생시킨다.
  - `AddPaths`의 폴더 처리: `Directory.GetFiles(dir)`에서 Hidden 또는 System 속성 파일을 빼고 `NaturalCompare`로 정렬한다. 파일 경로를 직접 주면 속성과 상관없이 넣는다. 없는 경로는 건너뛴다.
  - 추가는 목록 끝에 붙인다.
- [ ] **Step 4: 실행해 통과 확인** — 기대: `FAIL 0`
- [ ] **Step 5: 커밋** — `"목록 모델과 미리보기 되돌리기"`

---

### Task 6: 번호 붙이기 (직제순 포함)

**Files:**
- Modify: `src/RenameList.cs`, `tests/helper/ListTests.cs`
- Create: `src/NumberOptions.cs`

**Interfaces:**
- Consumes: `OrgMatcher.Match`, `RenameList`, `Settings`의 같은 이름 필드
- Produces:
  - `class NumberOptions { public bool OrgOrder = true; public int Start = 1, Step = 1, Digits = 0; public bool Front = true; public string Separator = "_"; }`
  - `void RenameList.Number(NumberOptions o, IList<string> orgs, IList<int> targets)`: `o.OrgOrder`가 거짓이면 `orgs`는 무시한다.
  - `static int NumberOptions.AutoDigits(int start, int step, int count)` = max(2, 가장 큰 번호의 자릿수)

- [ ] **Step 1: 실패하는 시험 작성** (`NumberTests(dir)`)
  - 파일 `계획서_덕성유.hwp`, `계획서(오타).hwp`, `남성유치원 계획서.hwp`, `덕성유 추가자료.hwp`를 이 순서로 넣는다. `orgs = { "청주교육지원청", "남성유", "덕성유" }`이다.

```csharp
L.Number(new NumberOptions(), orgs, null);
Check("직제순: 정렬과 번호", New(L) == "01_남성유치원 계획서.hwp|02_계획서_덕성유.hwp|03_덕성유 추가자료.hwp|04_계획서(오타).hwp");
Check("직제순: 일치 표시", string.Join("|", L.Items.Select(i => i.MatchedOrg)) == "남성유|덕성유|덕성유|");
L.Undo();
L.ApplyStem(Rules.ClearAll, null); L.Number(new NumberOptions(), orgs, null);
Check("직제순: 전체 지우기 뒤에도 불러온 이름으로 찾음", L.Items[0].NewName == "01.hwp" && L.Items[0].LoadedName == "남성유치원 계획서.hwp");
L.Undo(); L.Undo();
L.Number(new NumberOptions { OrgOrder = false, Start = 95, Front = false, Separator = "-" }, null, null);
Check("목록순·뒤·자릿수 자동", New(L) == "계획서_덕성유-95.hwp|계획서(오타)-96.hwp|남성유치원 계획서-97.hwp|덕성유 추가자료-98.hwp");
Check("자동 자릿수", NumberOptions.AutoDigits(1, 1, 5) == 2 && NumberOptions.AutoDigits(95, 1, 10) == 3 && NumberOptions.AutoDigits(1, 1, 100) == 3);
L.Undo();
L.Number(new NumberOptions { Separator = "", Digits = 1, Step = 2 }, orgs, new[]{ 1, 3 });
Check("선택한 파일만: 그 자리 안에서만 정렬", New(L) == "계획서_덕성유.hwp|1덕성유 추가자료.hwp|남성유치원 계획서.hwp|3계획서(오타).hwp");
```

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현**
  - 대상 위치를 오름차순으로 정한다(`targets == null`이면 전체).
  - `OrgOrder`이면 각 대상의 `OrgMatcher.Match(e.LoadedName, orgs)`를 구하고, 키 (일치 위치, 못 찾으면 `int.MaxValue`)로 **안정 정렬**한다. 결과를 대상 위치들에 차례로 다시 놓는다.
  - `MatchedOrg`는 일치하면 기관명, 못 찾으면 `""`이다. 직제순이 아니면 대상의 `MatchedOrg`를 null로 둔다.
  - 번호는 `Start + Step*k`이다. 자릿수가 0이면 `AutoDigits`를 쓴다.
  - stem 결과는 `Front ? num + sep + stem : stem + sep + num`이다. stem이 비어 있으면 구분자 없이 번호만 쓴다(`01.hwp`).
  - 되돌리기 한 단계로 쌓는다.
- [ ] **Step 4: 실행해 통과 확인**
- [ ] **Step 5: 커밋** — `"번호 붙이기(직제순)"`

---

### Task 7: 적용 계획과 검사 (Validator)

**Files:**
- Create: `src/Validator.cs`, `tests/helper/ApplyTests.cs`

**Interfaces:**
- Consumes: `FileEntry`
- Produces:
  - `class Move { public string From, To; public int Index; }`
  - `class Problem { public int Index; public string Message; }`
  - `class ApplyPlan { public List<Move> Moves; public List<Problem> Problems; public int RenameCount, MoveCount; }`
  - `static ApplyPlan Validator.Plan(IList<FileEntry> items, string moveDir)`
    - `moveDir`가 null이나 `""`이면 옮기지 않는다.
    - 이름도 폴더도 그대로인 항목은 `Moves`에 넣지 않는다.
    - 문제가 하나라도 있으면 호출자는 적용하지 않는다.

문제 메시지(정확한 문구):

| 경우 | 메시지 |
|---|---|
| stem이 빈 이름 | `"이름이 비어 있습니다."` |
| 쓸 수 없는 문자(`\ / : * ? " < > |`, 제어 문자) | `"쓸 수 없는 문자가 있습니다: \ / : * ? \" < > |"` |
| 끝이 공백이나 `.` | `"이름 끝에 공백이나 마침표를 쓸 수 없습니다."` |
| 예약 이름 (stem을 대소문자 무시로 비교) | `"윈도우 예약 이름입니다."` |
| 경로 길이 260 이상 | `"전체 경로가 너무 깁니다(260자 이상)."` |
| 목록 안 대상 충돌 | `"목록의 다른 파일과 이름이 겹칩니다."` |
| 목록 밖 기존 파일 충돌 | `"같은 이름의 파일이 이미 있습니다."` |
| 원본 없음 | `"원본 파일이 없습니다(옮겨졌거나 이름이 바뀌었습니다)."` |

- 목록 밖 기존 파일 충돌은 이번 `Moves`의 원본이 아닌 기존 파일과 겹칠 때만 해당한다. 대소문자는 무시한다.

- [ ] **Step 1: 실패하는 시험 작성** (`ValidatorTests(dir)`)
  - 실제 파일을 임시 폴더에 만들어 시험한다. 두 폴더 `d1`, `d2`를 쓴다.

```csharp
// 맞바꾸기와 대소문자만 바꾸기는 문제 아님
Entries: d1\A.txt→B.txt, d1\B.txt→A.txt, d1\보고서.HWP→보고서.hwp
Check("검사: 맞바꾸기·대소문자 변경 허용", plan.Problems.Count == 0 && plan.Moves.Count == 3);
Check("검사: 그대로인 파일은 제외", Plan(entry d1\C.txt→C.txt, null).Moves.Count == 0);
Check("검사: 빈 이름", Msg(entry → ".txt") == "이름이 비어 있습니다.");
Check("검사: 금지 문자", Msg(→ "a:b.txt").StartsWith("쓸 수 없는 문자"));
Check("검사: 끝 마침표", Msg(→ "a..txt" 의 stem "a." ) == "이름 끝에 공백이나 마침표를 쓸 수 없습니다.");
Check("검사: 예약 이름", Msg(→ "con.txt") == "윈도우 예약 이름입니다." && Msg(→ "COM3.hwp") == "윈도우 예약 이름입니다.");
Check("검사: 목록 안 충돌(대소문자 무시)", d1\x.txt→Same.txt, d1\y.txt→same.TXT 둘 다 "목록의 다른 파일과 이름이 겹칩니다.");
Check("검사: 기존 파일 충돌", d1\x.txt→C.txt (C.txt 존재, 목록 밖) == "같은 이름의 파일이 이미 있습니다.");
Check("검사: 원본 없음", 항목 만든 뒤 File.Delete → "원본 파일이 없습니다(옮겨졌거나 이름이 바뀌었습니다).");
Check("검사: 옮길 폴더에 같은 이름", d1\r.txt, moveDir=d2, d2\r.txt 존재 → "같은 이름의 파일이 이미 있습니다.");
Check("검사: 두 폴더의 같은 이름을 한 폴더로", d1\s.txt + d2\s.txt, moveDir=d3 → 둘 다 겹침);
Check("검사: 옮기면 이름 그대로여도 Moves", d1\t.txt→t.txt, moveDir=d2 → Moves 1, MoveCount 1, RenameCount 0);
Check("검사: 경로 길이", moveDir에 긴 폴더 이름(합계 260자 이상) → "전체 경로가 너무 깁니다(260자 이상).");
```

  - 위 블록은 시험 목록이다. 각 줄을 실제 `Check` 코드로 옮긴다. 항목을 만드는 도우미는 `Entry(string dir, string current, string newName)`이다.

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현**
  - 대상 경로는 `Path.Combine(moveDir ?? e.Dir, e.NewName)`이다.
  - 충돌 비교에는 `StringComparer.OrdinalIgnoreCase`를 쓴다.
  - `RenameCount`는 이름이 바뀐 항목 수, `MoveCount`는 폴더가 바뀐 항목 수다.
- [ ] **Step 4: 실행해 통과 확인**
- [ ] **Step 5: 커밋** — `"적용 계획과 검사"`

---

### Task 8: 두 단계 적용, 실패 시 되돌리기, 적용 되돌리기

**Files:**
- Create: `src/Applier.cs`
- Modify: `src/RenameList.cs`, `tests/helper/ApplyTests.cs`

**Interfaces:**
- Consumes: `Move`, `ApplyPlan`, `Validator.Plan`, `RenameList`
- Produces:
  - `class ApplyResult`
    - `public bool Success`
    - `public List<string> Errors`: `"파일이름: 이유"`
    - `public List<string> Stranded`: 되돌리지 못한 파일의 현재 전체 경로
  - `static ApplyResult Applier.Run(IList<Move> moves)`
  - `static List<Move> Applier.Reverse(IList<Move> moves)`: From/To를 맞바꾼다.
  - `void RenameList.Commit(IList<Move> moves)`
    - 각 `Move.Index` 항목의 `Dir`, `CurrentName`을 `To` 기준으로 바꾼다.
    - `NewName = CurrentName`으로 맞춘다. `LoadedName`은 그대로 둔다.
    - undo와 redo를 비우고, `LastApplied = moves`로 둔다.
  - `public IList<Move> RenameList.LastApplied { get; }`: null이면 적용 되돌리기를 할 수 없다.
  - `void RenameList.CommitUndo()`: `LastApplied`를 반대로 반영하고 `LastApplied = null`로 둔다.

- [ ] **Step 1: 실패하는 시험 작성** (`ApplierTests(dir)`)

```csharp
// 맞바꾸기 + 대소문자 + 다른 폴더로 옮기기
var r = Applier.Run(plan.Moves);
Check("적용: 맞바꾸기", r.Success && File.ReadAllText(Path.Combine(d1, "B.txt")) == "A의 내용" && File.ReadAllText(Path.Combine(d1, "A.txt")) == "B의 내용");
Check("적용: 대소문자만 변경", Directory.GetFiles(d1, "보고서.*").Select(Path.GetFileName).Single() == "보고서.hwp");
Check("적용: 다른 폴더로 옮김", File.Exists(Path.Combine(d2, "t.txt")) && !File.Exists(Path.Combine(d1, "t.txt")));
Check("적용: 임시 파일 남지 않음", Directory.GetFiles(d1).All(f => !f.Contains(".frtmp")));
// 열려 있는 파일이 섞이면 전부 원래대로
using (new FileStream(Path.Combine(d1, "locked.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) { r = Applier.Run(planWithLockedAndTwoOthers.Moves); }
Check("적용 실패: 전부 원래대로", !r.Success && 세 원본 이름 모두 존재 && 대상 이름 하나도 없음);
Check("적용 실패: 이유에 파일 이름", r.Errors.Any(e => e.StartsWith("locked.txt")));
// 적용 되돌리기
L.Commit(plan.Moves); Check("반영: 현재 이름·되돌리기 비움", L.Items[0].CurrentName == "B.txt" && !L.CanUndo && L.LastApplied != null);
var back = Applier.Run(Applier.Reverse(L.LastApplied)); L.CommitUndo();
Check("적용 되돌리기", back.Success && File.Exists(Path.Combine(d1, "t.txt")) && L.Items[0].CurrentName == "A.txt" && L.LastApplied == null);
```

  - 위 블록의 의사 코드 부분(`세 원본 이름 모두 존재` 등)은 실제 `File.Exists` 검사로 옮긴다.

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현** (§8.3, §8.4)
  - **1단계**: 각 `From`을 같은 폴더의 `원래이름 + ".frtmp" + Guid.NewGuid().ToString("N")`으로 `File.Move`한다.
  - **2단계**: 각 임시 경로를 `To`로 `File.Move`한다. 대상 폴더가 없으면 오류로 처리한다.
  - **실패**: 어느 단계에서든 예외가 나면 그 자리에서 멈춘다. 이미 한 이동을 역순으로 되돌린다(2단계에서 옮긴 것 → 임시, 임시 → 원래). 되돌리기 중 실패한 파일은 `Stranded`에 현재 경로를 넣는다.
  - `Errors`는 `Path.GetFileName(From) + ": " + 예외 메시지`다. 권한 오류와 사용 중 오류는 한국어로 바꾼다.
    - 사용 중(`IOException`, HResult `0x80070020`): `"다른 프로그램이 사용 중입니다."`
    - `UnauthorizedAccessException`: `"권한이 없습니다."`
- [ ] **Step 4: 실행해 통과 확인**
- [ ] **Step 5: 커밋** — `"두 단계 적용과 되돌리기"`

---

### Task 9: 메인 화면

**Files:**
- Create: `src/MainForm.cs`, `tests/helper/FormTests.cs`
- Modify: `src/Program.cs`

**Interfaces:**
- Consumes: `RenameList`, `Rules`, `NumberOptions`, `OrgStore`, `Settings`, `Validator`, `Applier`
- Produces:
  - `class MainForm : Form`
    - 생성자 `MainForm(OrgStore orgs, string settingsPath)`
    - 시험용 공개 멤버
      - `public RenameList Model`
      - `public ListView Grid`
      - `public Func<string, bool> Confirm`: 기본값은 예/아니요 `MessageBox`
      - `public Action<string> Notify`: 기본값은 `MessageBox`
      - `public TextBox FindBox, WithBox, AddBox, ExtBox`
      - `public CheckBox CaseBox, OrgOrderBox, MoveBox`
      - `public ComboBox RegionBox`
      - `public RadioButton TargetAll, TargetSelected`
      - `public string MoveDir`
      - `public Label Status`
    - 동작 메서드(버튼이 부르는 것과 같음)
      - `void DoReplace()`, `void DoAdd(bool front)`, `void DoClear()`, `void DoDeleteRange()`
      - `void DoKeepDigits()`, `void DoRemoveDigits()`, `void DoNumber()`, `void DoExtension()`
      - `void DoApply()`, `void DoUndoApply()`

화면 구성 (§5):
- **위쪽 도구줄**: [파일 추가] [폴더 추가] [선택 빼기] [목록 비우기] [▲] [▼], 대상 라디오 (●전체 ○선택한 파일)
- **가운데 표**: `ListView`를 Details 보기·`VirtualMode`·`FullRowSelect`·다중 선택으로 쓴다. 열은 `#`, `현재 이름`, `바뀔 이름`, `직제 일치`, `폴더`다.
  - 색 규칙
    - 바뀔 줄: 바뀔 이름 열을 진하게
    - 문제 줄: 빨간 글자
    - `MatchedOrg == ""`: 직제 일치 열에 `⚠ 없음`을 주황색으로
  - 문제 줄 표시는 마지막 `DoApply` 검사 결과를 쓰고, 목록이 바뀌면 지운다.
  - 열 머리글 클릭: `현재 이름`/`바뀔 이름`/`폴더`는 `Model.Sort`로 정렬한다. 같은 열을 다시 누르면 반대 방향이다.
  - `Ctrl+↑/↓`는 `MoveBy`, 표 안에서 끌기는 `MoveTo`다.
  - 탐색기에서 끌어 놓으면 `AddPaths`를 부른다.
  - `Delete` 키는 선택 빼기다.
- **아래 탭** `[교체][추가][지우기][숫자][번호][확장자]`: 각 탭에 §6 표의 입력과 [미리보기에 반영] 버튼을 둔다.
  - 번호 탭: [직제순] 체크, 지역 상자, [직제 편집…], 시작, 증가, 자릿수(`자동`, 1–6), 위치(앞/뒤), 구분자(`_` `.` `-` `공백` `없음`)
- **맨 아래**: [되돌리기] [다시 하기] [처음 이름으로], `[ ]다른 폴더로 옮기기` + [폴더…], [실제 적용], [적용 되돌리기]
  - 단축키: `Ctrl+Z`, `Ctrl+Y`
- **상태 줄**: `"{n}개 · 바뀜 {c} · 옮김 {m} · 문제 {p}"`

동작 규칙:
- **대상**: '선택한 파일'인데 선택한 줄이 없으면 아무것도 하지 않는다. 상태 줄에 `"선택한 파일이 없습니다."`를 표시한다.
- **`DoApply`**
  1. `Validator.Plan(Model.Items, MoveBox.Checked ? MoveDir : null)`을 부른다.
  2. 문제가 있으면 줄을 빨갛게 하고 `Notify("적용할 수 없습니다. 문제 {p}건:\n" + 앞 10건 "{현재 이름}: {메시지}")`를 띄운 뒤 끝낸다.
  3. `Moves`가 비면 `Notify("바꿀 파일이 없습니다.")`를 띄운다.
  4. `Confirm("{RenameCount}개 이름 변경, {MoveCount}개 이동. 진행할까요?")`가 참이면 `Applier.Run`을 부른다.
  5. 성공하면 `Model.Commit`을 부르고 `Notify("완료했습니다.")`를 띄운다. 실패하면 `Errors`와 `Stranded`를 보여 준다.
- **`DoUndoApply`**: `Validator`로 역방향을 검사한다(현재 위치에 파일이 있는가, 원래 자리가 비었는가). 그다음 `Confirm`, `Applier.Run(Reverse)`, `Model.CommitUndo` 순서로 처리한다.
- **설정**: 창을 닫을 때 `Settings`에 저장하고, 시작할 때 불러와 입력칸과 창 크기에 채운다.

- [ ] **Step 1: 실패하는 시험 작성** (`FormTests(dir)`, `edufine_recipients/tests/helper/ListTests.cs`처럼 폼을 직접 띄워 조작)

```csharp
var form = new MainForm(new OrgStore(Path.Combine(dir, "orgs.xml")), Path.Combine(dir, "settings.xml"));
form.Confirm = _ => true; string said = null; form.Notify = m => said = m; form.Show();
form.Model.AddPaths(new[]{ Path.Combine(src, "계획서_덕성유.hwp"), Path.Combine(src, "남성유치원 계획서.hwp") });
Check("화면: 표 줄 수", form.Grid.VirtualListSize == 2);
form.FindBox.Text = "계획서"; form.WithBox.Text = "결과"; form.DoReplace();
Check("화면: 교체 미리보기", form.Model.Items[0].NewName == "결과_덕성유.hwp" && File.Exists(Path.Combine(src, "계획서_덕성유.hwp")));
form.RegionBox.SelectedItem = "청주"; form.DoNumber();
Check("화면: 직제순 번호", form.Model.Items[0].NewName.StartsWith("01_") && form.Model.Items[0].MatchedOrg == "남성유");
form.TargetSelected.Checked = true; form.Grid.SelectedIndices.Clear(); form.DoClear();
Check("화면: 선택 없으면 아무것도 안 함", form.Status.Text.Contains("선택한 파일이 없습니다.") && form.Model.Items[0].NewName.StartsWith("01_"));
form.TargetAll.Checked = true;
form.DoApply();
Check("화면: 실제 적용", said == "완료했습니다." && File.Exists(Path.Combine(src, "01_남성유치원 결과.hwp")) && File.Exists(Path.Combine(src, "02_결과_덕성유.hwp")) && !File.Exists(Path.Combine(src, "계획서_덕성유.hwp")));
form.DoUndoApply(); Check("화면: 적용 되돌리기", File.Exists(Path.Combine(src, "계획서_덕성유.hwp")) && File.Exists(Path.Combine(src, "남성유치원 계획서.hwp")));
form.RegionBox.SelectedItem = "단양"; form.Close();
Check("화면: 닫을 때 설정 저장", Settings.Load(Path.Combine(dir, "settings.xml")).Region == "단양");
```

  - 교체 뒤 이름은 `결과_덕성유.hwp`와 `남성유치원 결과.hwp`다. 직제순 번호에서 남성유가 앞으로 온다.

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: `MainForm` 구현, `Program.cs`를 다음으로 교체**
  - `Application.EnableVisualStyles()`
  - `new MainForm(new OrgStore(OrgStore.DefaultPath), Settings.DefaultPath)` 실행
  - `orgs.xml`이 망가졌으면(`InvalidDataException`) 알리고 기본 직제로 시작한다. 파일은 덮어쓰지 않는다.
- [ ] **Step 4: 실행해 통과 확인** — `sh tests/helper/run.sh`, 기대: `FAIL 0`
- [ ] **Step 5: 화면 사진으로 배치 점검**
  - 시험 프로그램에 `screen` 인자 모드를 추가한다. 예시 파일 8개를 넣고 직제순 번호까지 적용한 폼을 `DrawToBitmap`으로 `dist/test/screen.png`에 저장한다.
  - 사진을 열어 다음을 직접 본다.
    - 글자가 잘리거나 겹치지 않는가
    - 탭 입력칸이 보이는가
    - ⚠ 표시가 보이는가
- [ ] **Step 6: 커밋** — `"메인 화면"`

---

### Task 10: 직제 편집 창

**Files:**
- Create: `src/OrgEditorForm.cs`
- Modify: `src/MainForm.cs`([직제 편집…] 연결), `tests/helper/FormTests.cs`

**Interfaces:**
- Consumes: `OrgData`, `OrgStore`, `XlsxReader`
- Produces:
  - `class OrgEditorForm : Form`
    - `OrgEditorForm(OrgData data)`: 복사본을 편집한다.
    - `public OrgData Result`: [저장]일 때만 채운다.
    - 시험용 멤버: `public ListBox Regions, Orgs`, `public Func<string,bool> Confirm`, `public Func<string> PickXlsx`, `public Func<string,string,string> Ask`
    - 동작 메서드
      - 지역: `void AddRegion(string name)`, `void RenameRegion(string name)`, `void DeleteRegion()`, `void MoveRegion(int delta)`
      - 기관: `void AddOrgs(string multiline)`, `void EditOrg(string name)`, `void DeleteOrgs()`, `void MoveOrgs(int delta)`
      - `void ImportXlsx()`, `void ResetDefault()`, `void SaveAndClose()`

규칙 (§9):
- 같은 이름의 지역은 거부한다.
- 기관 붙여넣기는 한 줄에 하나씩이다. 앞뒤 공백을 자르고, 빈 줄과 그 지역의 중복은 건너뛴다.
- `ImportXlsx`
  1. `PickXlsx()`로 경로를 받는다.
  2. `Confirm("엑셀의 직제로 전체를 바꿉니다. 계속할까요?")`
  3. `OrgData.FromRows(XlsxReader.ReadRows(path))`로 읽는다.
  4. `IOException`이면 `"엑셀에서 열려 있으면 닫고 다시 시도해 주세요."`, `InvalidDataException`이면 그 메시지를 보여 준다.
- `ResetDefault`: 확인 뒤 `OrgData.LoadDefault()`로 바꾼다. 저장해야 반영된다.
- 메인 화면에서는 [저장]이면 `OrgStore.Save`를 부르고 지역 상자를 새로 채운다. 고른 지역이 사라졌으면 첫 지역을 고른다.

- [ ] **Step 1: 실패하는 시험 작성** (`OrgEditorTests(dir)`)

```csharp
var ed = new OrgEditorForm(OrgData.LoadDefault()); ed.Confirm = _ => true; ed.Show();
ed.AddRegion("고교"); ed.AddOrgs("청주고\r\n\r\n 충주고 \r\n청주고");
Check("편집: 지역 추가·여러 줄 붙여넣기", ed.Regions.Items.Count == 11 && string.Join("|", ed.Orgs.Items.Cast<string>()) == "청주고|충주고");
ed.Orgs.SelectedIndex = 1; ed.MoveOrgs(-1); Check("편집: 기관 위로", (string)ed.Orgs.Items[0] == "충주고");
ed.AddRegion("고교"); Check("편집: 같은 지역 거부", ed.Regions.Items.Count == 11);
var x = Path.Combine(dir, "편집.xlsx"); MakeXlsx(x, "Sheet1", new[]{ new[]{"지역","기관"}, new[]{"가","가초"} });
ed.PickXlsx = () => x; ed.ImportXlsx(); Check("편집: 엑셀에서 불러오기", ed.Regions.Items.Count == 1);
ed.ResetDefault(); ed.SaveAndClose(); Check("편집: 기본값으로 후 저장", ed.Result.Regions.Count == 10);
```

- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현**
  - 왼쪽에 지역 `ListBox`와 버튼(추가, 이름 바꾸기, 삭제, ▲, ▼)을 둔다.
  - 오른쪽에 기관 `ListBox`(다중 선택), 붙여넣기용 여러 줄 `TextBox`와 [추가], 고치기, 삭제, ▲, ▼를 둔다.
  - 아래에 [엑셀에서 불러오기], [기본값으로 되돌리기], [저장], [취소]를 둔다.
- [ ] **Step 4: 실행해 통과 확인**
- [ ] **Step 5: 커밋** — `"직제 편집 창"`

---

### Task 11: 새 버전 확인, 아이콘, 문서, 최종 점검

**Files:**
- Create: `src/UpdateCheck.cs`, `file_renamer.ico`, `README.md`, `docs/change.md`, `images/screenshot.png`
- Modify: `src/Program.cs`, `src/MainForm.cs`(`CheckForUpdate`), `build.bat`(`/win32icon:file_renamer.ico`), `AGENTS.md`들

**Interfaces:**
- Consumes: 모든 이전 task
- Produces:
  - `UpdateCheck`: `edufine_recipients/src/UpdateCheck.cs`를 네임스페이스만 바꿔 옮긴다.
    - `VersionUrl = "https://raw.githubusercontent.com/2remind/file_renamer/main/version.json"`
    - `ReleasePage = "https://github.com/2remind/file_renamer/releases/latest"`
    - 배포 저장소를 따로 두기로 하면 첫 릴리즈 때 이 두 값을 고친다(§10).

- [ ] **Step 1: 실패하는 시험 작성** (`UpdateTests()`)
  - `edufine_recipients/tests/helper/UpdateTests.cs`의 `Newer` 시험을 옮긴다.
  - `MainForm.CheckForUpdate(Func<Version>)`가 새 버전일 때 `Confirm`을 부르는지 검사한다.
- [ ] **Step 2: 실행해 실패 확인**
- [ ] **Step 3: 구현**
  - `UpdateCheck`와 `MainForm.CheckForUpdate`를 만든다. 예를 누르면 `ReleasePage`를 연다.
  - `Program`에서 `Shown` 때 5초 시간 제한으로 부른다.
  - 아이콘은 PIL로 16–256px를 담은 `.ico`를 만든다. 파일 위에 이름표·화살표를 그린 단순한 모양이다.
- [ ] **Step 4: 전체 시험과 빌드**
  - `sh tests/helper/run.sh`: 기대 `FAIL 0`
  - `cmd //c build.bat`: 기대 `dist\FileRenamer.exe` 생성, 경고 외 오류 없음
- [ ] **Step 5: 실제 exe 백그라운드 점검** (작업 지침: 사용자 손을 빌리지 않음)
  - 임시 폴더에 예시 파일을 만들고 `dist\FileRenamer.exe`를 실행한다.
  - PowerShell UI Automation으로 다음을 확인한다. 이름 기준으로 컨트롤을 찾는다.
    - 창 제목
    - 표·탭·버튼 존재
    - [직제 편집…] 창 열고 닫기
  - 실제 끌어 놓기처럼 진짜 마우스가 꼭 필요한 동작만 사용자에게 마우스·키보드를 잠시 두라고 알리고 확인을 받은 뒤 한다.
- [ ] **Step 6: 문서**
  - `README.md`: `excel_merge/README.md` 형식을 따른다.
    - 내려받기와 처음 실행 경고 안내
    - 사용법: 불러오기 → 기능 적용 → 미리보기 → 실제 적용, 되돌리기 두 종류
    - 직제순 번호와 직제 편집
    - 저장 위치(`%APPDATA%\FileRenamer`)
    - 외부 전송 없음
  - `docs/change.md`: `1.0.0` 첫 버전
  - `images/screenshot.png`: Task 9 Step 5의 화면 사진 모드로 만든다.
  - `AGENTS.md`는 deepinit으로 갱신한다. Manual Notes는 보존한다.
- [ ] **Step 7: 커밋** — `"새 버전 확인, 아이콘, 문서"`
