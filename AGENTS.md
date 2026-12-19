# file_renamer

**Generated:** 2026-12-07 · **Updated:** 2026-12-19

## Purpose
파일 여러 개를 불러와 이름 바꾸기 기능(직제순 번호 붙이기 포함)으로 바뀔 이름을 미리 보고, [실제 적용] 때만 한꺼번에 바꾸는 Windows 프로그램 '파일 이름 일괄 변경 도우미'(C# WinForms, `FileRenamer.exe`)의 저장소입니다.

## Key Files
| File | 설명 |
|---|---|
| `build.bat` | Windows에 들어 있는 .NET Framework 컴파일러로 `dist\FileRenamer.exe` 빌드 (아이콘·직제 데이터 포함) |
| `version.json` | 버전 정보 (`src/AssemblyInfo.cs`와 맞춤) |
| `file_renamer.ico` | 프로그램 아이콘 (`tools/make_icon.py`로 생성) |
| `README.md` | 사용자용 안내 (내려받기, 사용법, 저장 위치, 외부 전송 없음) |
| `LICENSE` | MIT |
| `msix/identity.json` | 스토어 제품 ID(파트너센터에서 예약한 값) |
| `.gitattributes` | `*.sh`는 LF로 유지 (Git Bash에서 실행) |

## Subdirectories
| Directory | 설명 |
|---|---|
| `src/` | 프로그램 코드 (`src/AGENTS.md`) |
| `tests/` | 시험 (`tests/AGENTS.md`) |
| `data/` | `orgs.json`: 기본 직제(exe에 리소스로 포함). `cbe_orgs` 저장소에서 복사한 것이라 여기서 고치지 않음(`cbe_orgs`의 `직제.xlsx`를 고치고 `python sync.py`). `orgs_1.0.0.tsv`: 옛 직제 파일의 기준 |
| `tools/` | 보조 도구: `make_icon.py`(아이콘 `file_renamer.ico`·`images/icon.png`), `make_msix.py`(스토어 제출용 MSIX), `make_store_screenshots.py`(스토어 화면 사진) |
| `images/` | `screenshot.png`(README용 화면 사진, `Tests.exe screen`으로 만듦), `store/`(스토어 화면 사진) |
| `docs/` | 설계서·구현 계획서(`docs/superpowers/`), 진행 상황(`progress.md`), 버전 이력(`change.md`), 개인정보처리방침(`privacy.md`), 스토어 문구(`store_listing.md`) |

## For AI Agents

### Working In This Directory
- 설계서 `docs/superpowers/specs/2026-12-07-file-renamer-design.md`가 기준이고, 구현 계획서 `docs/superpowers/plans/2026-12-07-file-renamer.md`가 Task 순서를 정합니다.
- 파일을 실제로 바꾸는 프로그램입니다. 덮어쓰기, 일부만 바뀐 채 남기, 미리보기와 다른 결과는 실패로 봅니다.

### Testing Requirements
- Git Bash에서 `sh tests/helper/run.sh` (마지막 줄 `PASS n / FAIL 0`)
- 빌드: `cmd /c C:\Dev\file_renamer\build.bat`
- 스토어 포장: 빌드 뒤 `python tools/make_msix.py`(Windows SDK, Pillow 필요)
- 스토어로만 배포하므로 새 버전 확인 등 인터넷에 접속하는 코드를 넣지 않습니다.

## Dependencies

### External
- .NET Framework 4 컴파일러(`csc.exe`)와 Windows Forms. 외부 라이브러리 없음.

## Manual Notes

이 제목 아래의 내용은 사람이 적은 것으로, 다시 생성할 때 보존합니다.

- 작업 지침은 상위 작업 폴더의 `CLAUDE.md`(별도 저장소)를 따릅니다.
- 컴파일러가 C# 5까지만 지원합니다: `$"..."`, `?.`, `nameof`, 식 본문 멤버, `using static` 금지.
- 버전을 올려 푸시하기 전에 `version.json`, `README.md`, `docs/change.md`, `images/screenshot.png`를 살펴보고 필요한 것은 함께 커밋합니다.
