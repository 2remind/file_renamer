# 직제 업데이트 선택·엑셀 안내 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development.

**Goal:** 업데이트·엑셀 불러오기 때 직제를 어떻게 반영할지 고르고, 엑셀 형식을 화면에서 알 수 있게 한다.

**Architecture:** 합치기·비교는 `OrgData`, 기준 직제 보관은 `OrgStore`, 창은 별도 Form. 창을 띄우는 부분은 기존처럼 `Func` 연결부로 두어 시험에서 바꿔 끼운다.

**Tech Stack:** C# 5, WinForms, .NET Framework 4 `csc.exe`

**Spec:** `docs/superpowers/specs/2026-12-07-org-update-choice-design.md`

## Global Constraints
- C# 5 문법만. 외부 라이브러리 없음. 네임스페이스 `FileRenamer`. 버전 올리지 않음.
- 읽지 못하는 `orgs.xml`은 절대 덮어쓰지 않는다.
- 시험: Git Bash `sh tests/helper/run.sh` → `FAIL 0`. 시험은 실제 `%APPDATA%`와 실제 마우스·키보드를 쓰지 않는다.
- 새 창은 PerMonitorV2에서 글자가 커져도 잘리지 않게 AutoSize 배치를 쓴다.

## Review Focus
1. 기존 1.0.0 `orgs.xml`(기준 없음)을 새 버전이 읽어도 내 직제가 그대로여야 한다. (Task 1)
2. 내가 지운 기관·지역이 '새 기관만 추가'로 되살아나면 안 된다. (Task 1)
3. 선택창에 답하지 않았는데 편집 창에서 저장해도 다음에 다시 물어야 한다. (Task 1·2)
4. 저장·백업이 실패해도 프로그램이 죽지 않고 알려야 한다. (Task 2)
5. `& < >`가 든 기관명을 양식으로 저장했다가 불러와도 같아야 한다. (Task 3)

---

### Task 1: 합치기와 기준 직제

**Files:** Modify `src/OrgData.cs`, `src/OrgStore.cs`, `build.bat`, `tests/helper/run.sh`, `tests/helper/OrgTests.cs`; Create `data/orgs_1.0.0.tsv`(지금 `orgs_default.tsv`의 복사본, 앞으로 고치지 않음. 리소스 이름 `FileRenamer.orgs_1.0.0.tsv`)

**Produces:**
- `static OrgData OrgData.LoadLegacyDefault()`
- `static OrgData OrgData.Merge(OrgData mine, OrgData incoming, OrgData baseline)` — 입력은 바꾸지 않고 새 객체 반환. 넣는 것 = incoming에 있고 mine에 없고 (`baseline != null`이면) baseline에도 없는 것. 위치 규칙은 Spec '합치는 규칙'이며 지역에도 같다. baseline에 있는데 mine에 없는 지역은 그 안의 새 기관도 넣지 않는다.
- `static List<string> OrgData.Missing(OrgData from, OrgData into)` — from에는 있고 into에는 없는 `"지역 · 기관"` 목록(from 순서). 새 기관 = `Missing(new, baseline)`, 없어진 기관 = `Missing(baseline, new)`.
- `bool OrgData.SameAs(OrgData other)` — `ToTsv()` 비교
- `OrgData OrgStore.LoadBaseline()` — 파일이 없으면 `null`, `<base>`가 없으면 `LoadLegacyDefault()`, 읽지 못하면 `InvalidDataException`
- `void OrgStore.Save(OrgData data)` — 기존 기준을 유지(파일이 없으면 현재 기본 직제를 기준으로)
- `void OrgStore.Save(OrgData data, OrgData baseline)`
- `void OrgStore.Backup()` — `orgs.xml`을 같은 폴더 `orgs.backup.xml`로 복사(덮어씀)
- 파일 형식: `<orgs><region name=".."><org/></region>…<base><region …/></base></orgs>` (1.0.0은 `<base>`를 무시하고 읽는다)

- [ ] 시험 먼저: 앞/뒤/맨끝 위치(`mine 가,다` + `incoming 가,나,다` → `가,나,다`; `mine 다` + `incoming 가,다` → `가,다`; 겹치는 것이 없으면 맨 뒤), 지운 기관·지역 비부활, 새 지역 삽입, baseline null이면 mine에 없는 것 모두, Missing 양방향, 기준 없는 파일, Save가 기준 유지, 왕복, 망가진 파일, Backup
- [ ] FAIL 확인 → 구현 → `FAIL 0` → `cmd /c build.bat` → Commit

### Task 2: 업데이트 선택창

**Files:** Create `src/OrgUpdateForm.cs`; Modify `src/MainForm.cs`, `src/Program.cs`, `tests/helper/FormTests.cs`, `README.md`, `src/AGENTS.md`

**Consumes:** Task 1 전부

**Produces:**
- `enum OrgUpdateChoice { Later, AddNew, Keep, Replace }`
- `class OrgUpdateForm : Form` — `OrgUpdateForm(IList<string> added, IList<string> removed)`, 결과 `Choice`(닫기·Esc는 `Later`). 라디오: `새 기관만 추가 (내 순서·수정은 그대로)`(기본), `내 직제 유지`, `새 직제로 바꾸기 (내가 고친 내용은 사라집니다)`; [확인], [나중에]. 제목 줄 `기본 직제가 바뀌었습니다.`, `새 기관 n곳 · 없어진 기관 m곳`(둘 다 0이면 `기관 순서가 바뀌었습니다.`), [자세히]는 목록을 읽기 전용 칸에 펼침.
- `public Func<IList<string>, IList<string>, OrgUpdateChoice> MainForm.AskOrgUpdate`
- `public void MainForm.CheckOrgUpdate()` — `Program.cs`에서 `Shown` 때 새 버전 확인보다 먼저 호출. 흐름: 직제 읽기 오류였거나 기준이 null이거나 기준이 현재 기본과 같으면 끝. 내 직제가 현재 기본과 같으면 묻지 않고 기준만 갱신. `Later`면 아무것도 안 함. `Keep`은 내 직제+새 기준 저장. `AddNew`/`Replace`는 `Backup()` 후 저장하고 지역 상자를 새로 채움(`DoEditOrgs`의 채우기 부분을 함수로 뽑아 공용). 저장·백업의 `IOException`/`UnauthorizedAccessException`은 `Notify`로 알리고, 백업이 실패하면 직제를 바꾸지 않는다.
- 시험용으로 현재 기본 직제를 바꿔 끼울 수 있게 `public Func<OrgData> MainForm.CurrentDefault` (기본 `OrgData.LoadDefault`). `Save(data)`의 "파일이 없을 때 기준"은 Task 1 그대로.

- [ ] 시험 먼저: 위 흐름의 분기마다 하나(파일 없음, 같음, 내 직제=새 기본, Later 두 번 호출 시 다시 물음, Keep, AddNew, Replace+백업, 망가진 파일, 저장 실패 알림), `OrgUpdateForm` 기본 선택과 닫기=`Later`
- [ ] FAIL 확인 → 구현 → `FAIL 0` → Commit

### Task 3: 엑셀 안내·양식·선택

**Files:** Create `src/XlsxWriter.cs`, `src/OrgImportForms.cs`; Modify `src/OrgEditorForm.cs`, `tests/helper/OrgEditorTests.cs`, `tests/helper/OrgTests.cs`, `README.md`, `src/AGENTS.md`

**Consumes:** `OrgData.Merge`, `OrgData.Missing`

**Produces:**
- `static void XlsxWriter.Write(string path, IList<string[]> rows)` — 시트 이름 `기관현황`, 문자열 셀만, Excel이 복구 경고 없이 여는 최소 구성. 임시 파일에 쓴 뒤 바꾼다. `XlsxReader.ReadRows`로 같은 값이 읽혀야 한다.
- `public Func<bool> OrgEditorForm.ShowImportGuide` — 안내창. [파일 고르기]=true. 창 안의 [양식 저장]은 `public void OrgEditorForm.SaveTemplate()`를 부른다(저장 위치는 `public Func<string> PickSavePath`, 기본 파일명 `직제 양식.xlsx`; 1행 `지역`,`기관`, 이어서 편집 중인 직제). 쓰기 실패는 `Notify`. 직제가 비어 있으면 예시 두 줄(`청주`,`○○초` / `청주`,`△△초`)을 넣는다.
- 안내 문구: `1행은 제목, A열은 지역, B열은 기관 이름입니다. 위에서부터 직제순으로 적어 주세요.` 와 3행 예시 표
- `enum OrgImportChoice { Cancel, AddNew, Replace }`, `public Func<int, OrgImportChoice> OrgEditorForm.AskImportMode` (인자: 새 기관 수 `Missing(loaded, data).Count`). 라디오 `새 기관만 추가`(기본) / `전체 바꾸기 (엑셀에 없는 지역·기관은 사라집니다)`.
- `ImportXlsx()` 흐름: 안내 → 파일 고르기 → 읽기(기존 오류 처리) → 선택 → `AddNew`는 `Merge(data, loaded, null)`, 보던 지역 유지 / `Replace`는 지금과 같음. 기존 `Confirm` 질문은 없앤다. 결과를 아래 메시지 줄에 `새 기관 n곳을 추가했습니다.`로 알림.

- [ ] 시험 먼저(기존 `편집: 엑셀…` 시험은 새 연결부에 맞게 고침): 왕복(`&<>"`, 앞뒤 공백 없는 한글), 안내에서 취소면 파일을 묻지 않음, AddNew/Replace/Cancel, 양식 저장 왕복, 쓰기 실패 알림
- [ ] FAIL 확인 → 구현 → `FAIL 0` → `cmd /c build.bat` → Commit

### 마지막 (컨트롤러)
전체 검토 1회. 만든 양식 xlsx를 실제 Excel(COM, 보이지 않게)로 열어 확인. 새 창 세 개를 창 밖에서 그려 화면 확인.
