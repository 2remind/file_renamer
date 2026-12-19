# Microsoft Store 게시 준비 설계 (2026-12-19)

## 목적
파일 이름 일괄 변경 도우미 1.0.0을 Microsoft Store에 '직접 링크로만 설치'로 낼 수 있게 한다.

## 접근
- 고른 것: 지금의 exe를 MSIX로 감싼다(`cbe_pa_summary/tools/make_msix.py`를 고쳐 씀). 서명은 스토어가 한다.
- 버린 것: exe 설치 파일을 직접 제출하는 방식. 코드 서명 인증서를 따로 사야 한다.

## 할 일
1. 새 버전 확인 삭제: `src/UpdateCheck.cs`, `MainForm`의 관련 코드, `Program.cs`의 호출, `tests/helper/UpdateTests.cs`. GitHub 릴리즈를 한 적이 없으므로 넣지 않는다. `version.json`과 프로그램 버전이 같은지 보는 시험은 남긴다.
2. 포장: `tools/make_msix.py`, `msix/identity.json`, 아이콘 `images/icon.png`(`tools/make_icon.py`에서 함께 생성).
3. 문서: `docs/store_listing.md`, `docs/privacy.md`, `images/store/`의 스크린샷(1366×768 이상), `LICENSE`(MIT), README(스토어 설치 기준), `docs/change.md`, `AGENTS.md`.

## 정한 것
- 스토어 이름: 파일 이름 일괄 변경 도우미. 버전 1.0.0. 무료, 대한민국, 직접 링크만.
- 게시자 값은 다른 앱과 같다(`CN=5BFA4F3C-12B6-4F3C-BF41-9D2759511C18`, `2remind`). `name`과 `store_id`는 파트너센터에서 이름을 예약한 뒤 채운다.
- 개인정보처리방침과 지원 주소는 이 공개 저장소를 쓴다.

## 제약
- 프로그램은 인터넷에 접속하지 않아야 한다.
- 스토어 앱은 `%APPDATA%`가 앱 전용 공간으로 바뀌어, 제거하면 직제 편집 내용과 설정이 지워진다. 방침과 README에 적는다.

## 점검
- `sh tests/helper/run.sh` 실패 0, `build.bat` 성공.
- 점검용 MSIX 설치(`--test`)는 인증서 등록 전에 사용자 확인을 받는다.
