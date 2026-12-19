# tests

**Parent context:** `../AGENTS.md`
**Generated:** 2026-12-07 · **Updated:** 2026-12-19

## Purpose
`src/Program.cs`를 뺀 소스와 함께 컴파일해 실행하는 시험입니다.

## Subdirectories
| Directory | 설명 |
|---|---|
| `helper/` | `run.sh`(빌드·실행), `TestMain.cs`(`Check`, `Main`, `NewTempDir`, `screen` 모드), 영역별 시험: `RulesTests.cs`(이름 규칙), `OrgTests.cs`(직제·저장소·xlsx), `ListTests.cs`(목록·번호·검사), `ApplyTests.cs`(적용·되돌리기), `FormTests.cs`(메인 화면), `OrgEditorTests.cs`(직제 편집 창), `VersionTests.cs`(version.json과 프로그램 버전 일치) |

## For AI Agents

### Working In This Directory
- 새 시험 영역은 `static partial class Tests`에 `static void XxxTests()`로 만들고 `TestMain.cs`의 `Main`에서 부릅니다.
- 실제 파일을 다루는 시험은 `NewTempDir()`로 만든 임시 폴더에서만 합니다.

### Testing Requirements
- 저장소 최상위에서 `sh tests/helper/run.sh` (Git Bash). 결과물은 `dist/test/`

## Dependencies

### Internal
- `../src/`

## Manual Notes

이 제목 아래의 내용은 사람이 적은 것으로, 다시 생성할 때 보존합니다.
