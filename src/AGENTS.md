# src

**Parent context:** `../AGENTS.md`
**Generated:** 2026-12-07 · **Updated:** 2026-12-07

## Purpose
Windows Forms 프로그램 소스입니다. 화면이 없는 로직(이름 규칙, 직제, 목록 모델, 검사, 적용)과 화면을 파일별로 나눕니다.

## Key Files
| File | 설명 |
|---|---|
| `Program.cs` | 진입점 (시험 빌드에서는 빠짐) |
| `NameParts.cs` | 파일 이름을 이름 부분(stem)과 확장자로 나누고 합치기 |
| `Rules.cs` | 이름 규칙: 교체, 앞·뒤 추가, 전체·선택 지우기, 숫자 남기기·지우기, 확장자 변경 |
| `AssemblyInfo.cs` | 제품명·버전 |
| `app.manifest` | 고해상도(DPI) 설정 |

## For AI Agents

### Working In This Directory
- 네임스페이스는 `FileRenamer`입니다.
- C# 5 문법만 씁니다.
- '확장자 변경'을 뺀 이름 규칙은 stem에만 작용합니다.

### Testing Requirements
- 저장소 최상위에서 `sh tests/helper/run.sh`

## Dependencies

### Internal
- 시험: `../tests/helper/`

## Manual Notes

이 제목 아래의 내용은 사람이 적은 것으로, 다시 생성할 때 보존합니다.
