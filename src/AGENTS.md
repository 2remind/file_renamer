# src

**Parent context:** `../AGENTS.md`
**Generated:** 2026-12-07 · **Updated:** 2026-12-07

## Purpose
Windows Forms 프로그램 소스입니다. 화면이 없는 로직(이름 규칙, 직제, 목록 모델, 검사, 적용)과 화면을 파일별로 나눕니다.

## Key Files
| File | 설명 |
|---|---|
| `Program.cs` | 진입점. 창을 띄운 뒤 기본 직제 변경과 새 버전을 차례로 확인함 (시험 빌드에서는 빠짐) |
| `MainForm.cs` | 메인 화면: 목록 표, 기능 탭, 실제 적용·되돌리기, 새 버전 안내 (`Confirm`/`Notify`/`OpenPage`/`AskOrgUpdate`/`CurrentDefault` 시험용 연결부) |
| `OrgUpdateForm.cs` | 기본 직제가 바뀌었을 때 반영 방법을 고르는 창 |
| `OrgEditorForm.cs` | 직제 편집 창 (지역·기관 편집, 엑셀 불러오기·양식 저장, 기본값 복원. `ShowImportGuide`/`PickXlsx`/`AskImportMode`/`PickSavePath` 시험용 연결부) |
| `OrgImportForms.cs` | 직제 엑셀 불러오기의 작성 안내창과 반영 방법 선택창 |
| `DragListBox.cs` | 고른 줄을 끌어서 옮기는 목록 (놓을 자리 가로선, 자동 스크롤). 직제 편집 창의 기관 목록 |
| `NameParts.cs` | 파일 이름을 이름 부분(stem)과 확장자로 나누고 합치기 |
| `Rules.cs` | 이름 규칙: 교체, 앞·뒤 추가, 전체·선택 지우기, 숫자 남기기·지우기, 확장자 변경 |
| `NumberOptions.cs` | 번호 붙이기 설정 |
| `NaturalCompare.cs` | 탐색기와 같은 자연 정렬 |
| `FileEntry.cs` | 목록의 파일 한 줄 (현재 이름, 바뀔 이름, 직제 일치) |
| `RenameList.cs` | 파일 목록 모델, 번호 붙이기, 미리보기 되돌리기·다시 하기 |
| `OrgData.cs` | 직제 데이터(지역·기관), 공통 직제 데이터(`data/orgs.json`)의 기본 직제와 부서 판별 |
| `OrgMatcher.cs` | 파일 이름에서 직제 기관 찾기 |
| `OrgStore.cs` | 직제를 `%APPDATA%\FileRenamer\orgs.xml`에 저장·읽기 |
| `Settings.cs` | 마지막 설정을 `%APPDATA%\FileRenamer\settings.xml`에 저장·읽기 |
| `XlsxReader.cs` | 외부 라이브러리 없이 xlsx 읽기 (직제 불러오기용) |
| `XlsxWriter.cs` | 외부 라이브러리 없이 xlsx 쓰기 (직제 양식 저장용) |
| `Validator.cs` | 적용 계획을 세우고 문제(충돌·금지 문자 등) 찾기 |
| `Applier.cs` | 두 단계로 이름 변경·이동하고 실패 시 모두 되돌림 |
| `UpdateCheck.cs` | `version.json`을 읽어 새 버전 확인 (읽기만 함) |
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
