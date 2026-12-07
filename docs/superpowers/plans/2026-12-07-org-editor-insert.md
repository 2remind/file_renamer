# 직제 편집 창: 기관 끼워 넣기 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task.

**Goal:** 기관이 많은 지역에서도 원하는 자리에 기관을 넣고 옮길 수 있게 한다.

**Architecture:** 데이터 조작은 `OrgEditorForm`의 공개 메서드로 두어 창 밖에서 시험한다. 끌기용 마우스·그리기 처리는 `ListBox`를 상속한 `DragListBox`에 둔다.

**Tech Stack:** C# 5, WinForms, .NET Framework 4 `csc.exe`

**Spec:** `docs/superpowers/specs/2026-12-07-org-editor-insert-design.md`

## Global Constraints
- C# 5 문법만 (`$""`, `?.`, `nameof`, 식 본문 멤버 금지). 외부 라이브러리 없음. 네임스페이스 `FileRenamer`.
- 저장 방식 그대로: [저장]해야 반영, [취소]하면 버림.
- 버전은 올리지 않는다.
- 시험: Git Bash `sh tests/helper/run.sh`, 마지막 줄 `PASS n / FAIL 0`.
- 시험은 실제 마우스·키보드를 쓰지 않는다.

## Review Focus
1. 이미 있는 기관만 붙여 넣으면 목록·선택·스크롤이 그대로여야 한다. (Task 1)
2. 자기 자리(선택 묶음 안이나 바로 앞뒤)에 놓으면 순서가 그대로여야 한다. (Task 2)
3. 떨어져 있는 여러 줄을 끌면 순서를 지킨 채 한 묶음으로 모여야 한다. (Task 2)
4. 여러 줄을 고른 뒤 그중 한 줄을 끌지 않고 클릭만 하면 그 줄만 선택돼야 한다. (Task 2, 실제 창 점검)
5. 기관 목록이 아닌 것(글자, 파일, 지역)을 끌어다 놓으면 아무 일도 없어야 한다. (Task 2)

---

### Task 1: 고른 기관 아래에 추가, 스크롤 유지

**Files:** Modify `src/OrgEditorForm.cs`, `tests/helper/OrgEditorTests.cs`

**Interfaces — Produces:**
- `AddOrgs(string multiline)` (서명 그대로): 선택이 있으면 가장 아래 선택 줄 다음에, 없으면 맨 끝에 입력 순서대로 넣는다. 넣은 줄만 선택하고 보이게 한다. 하나도 안 넣었으면 선택·`TopIndex` 그대로.
- `RefillOrgs(IList<int> select)`: 같은 지역을 다시 채울 때 `TopIndex`를 유지한다. 지역을 바꾸면 맨 위부터.
- `void EnsureVisible(int first, int last)`: 범위가 화면 밖일 때만 최소한으로 스크롤한다(범위가 화면보다 크면 `first`를 맨 위에). Task 2도 사용.

- [ ] **Step 1: 실패하는 시험 추가** — `OrgEditorTests` 끝에, 새 창에서 `청주`(148곳)를 고른 상태로:
  - `Orgs.SelectedIndex = 20; AddOrgs("새1\n새2")` → `Items[21]=="새1"`, `Items[22]=="새2"`, 선택 `{21,22}`
  - 이어서 `AddOrgs("새3")` → `Items[23]=="새3"`, 선택 `{23}`
  - `SelectedIndices.Clear(); AddOrgs("끝")` → 마지막 항목이 `끝`이고 보임
  - `TopIndex = 90; SelectedIndex = 100; MoveOrgs(-1)` → `TopIndex == 90`, 선택 99
  - `TopIndex = 90; SelectedIndex = 90; MoveOrgs(-1)` → `TopIndex == 89`
  - `TopIndex = 90; SelectedIndex = 100; DeleteOrgs()` → `TopIndex == 90`; `EditOrg("고침")` 뒤에도 90
  - `TopIndex = 90; SelectedIndex = 100;` 이미 있는 이름만 `AddOrgs` → 항목 수·선택·`TopIndex` 그대로
- [ ] **Step 2: `sh tests/helper/run.sh`로 새 시험이 FAIL 하는지 확인**
- [ ] **Step 3: 위 Interfaces 구현.** 안내 라벨 문구: `고른 기관 아래에 들어갑니다(없으면 맨 아래). 한 줄에 하나씩, 엑셀에서 복사해도 됩니다.` 창 최소 크기에서 잘리지 않아야 한다.
- [ ] **Step 4: 시험 `FAIL 0` 확인**
- [ ] **Step 5: Commit** `직제 편집: 고른 기관 아래에 추가하고 보던 위치 유지`

### Task 2: 끌어서 옮기기

**Files:** Create `src/DragListBox.cs`; Modify `src/OrgEditorForm.cs`, `tests/helper/OrgEditorTests.cs`, `README.md`(직제 편집 설명), `src/AGENTS.md`(파일 표). `build.bat`이 `src`의 새 파일을 포함하는지 확인.

**Interfaces — Consumes:** `EnsureVisible`, `RefillOrgs` (Task 1)

**Produces:**
- `public void MoveOrgsTo(int target)`: `target`은 옮기기 전 목록의 끼워 넣을 자리(0..Count). 선택한 기관을 순서대로 모아 그 자리로 옮기고 선택을 유지한다. 범위 밖이거나 선택이 없으면 아무것도 안 함.
- `public int OrgDropIndex(Point client)`: 줄 위쪽 절반이면 그 줄 번호, 아래쪽 절반이면 다음 번호, 마지막 줄 아래 빈 곳이면 `Count`.
- `class DragListBox : ListBox`: 선택된 줄을 조합키 없이 누르면 선택을 유지해 여러 줄 끌기를 시작할 수 있고, 끌지 않고 떼면 그 줄만 선택. `SystemInformation.DragSize`를 넘겨야 끌기 시작. 놓일 자리에 가로선을 그리고, 벗어남·놓기·취소 때 지운다. 위·아래 끝 한 줄 높이 안에서 끌면 자동 스크롤(약 60ms에 한 줄). Ctrl·Shift 선택은 기본 동작 그대로.
- 자기 `DragListBox`에서 시작한 끌기만 받는다. 다른 데이터는 `DragDropEffects.None`.

- [ ] **Step 1: 실패하는 시험 추가** — 항목 `가|나|다|라|마`인 지역에서:
  - 선택 `{3}`, `MoveOrgsTo(1)` → `가|라|나|다|마`, 선택 `{1}`
  - (원상태) 선택 `{0,2}`, `MoveOrgsTo(5)` → `나|라|마|가|다`, 선택 `{3,4}`
  - (원상태) 선택 `{1,2}`, `MoveOrgsTo(1)`, `(2)`, `(3)` 각각 → 순서 그대로
  - `MoveOrgsTo(-1)`, `MoveOrgsTo(6)` → 그대로
  - `OrgDropIndex`: 첫 줄 위쪽 → 0, 아래쪽 → 1, 목록 빈 곳 → 5
  - `저장` 후 `Result`에 옮긴 순서가 담김
- [ ] **Step 2: 시험 FAIL 확인**
- [ ] **Step 3: 구현**
- [ ] **Step 4: 시험 `FAIL 0`, `cmd /c build.bat` 성공 확인**
- [ ] **Step 5: Commit** `직제 편집: 기관을 끌어서 옮기기`

### 마지막: 실제 창 점검 (컨트롤러가 수행)
실제 마우스로 끌기, 자동 스크롤, 가로선, Review Focus 4를 확인한다. 시작 전에 사용자에게 마우스·키보드를 잠시 두라고 알려 확인받는다.
