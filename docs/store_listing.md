# Microsoft Store 등록 문구

파트너센터 제출 화면에 붙여 넣는 문구다. 값이 바뀌면(버전, 기능) 이 파일도 같이 고친다.

## 1. 제품 정보

| 항목 | 값 |
|---|---|
| 제품 이름(예약) | 파일명 변경 도우미 |
| 게시자 | 2remind |
| 카테고리 | 생산성 (Productivity) |
| 가격 | 무료 |
| 판매 시장 | 대한민국 |
| 검색 기능 | 스토어에서 검색되지 않고 직접 링크로만 설치 |
| 지원 언어 | 한국어 |
| 지원 연락처 | https://github.com/2remind/file_renamer/issues |
| 웹사이트 | https://github.com/2remind/file_renamer |
| 개인정보처리방침 URL | https://github.com/2remind/file_renamer/blob/main/docs/privacy.md |
| 개인정보 접근·수집·전송 질문 | 예(파일 이름을 읽으므로). 방침 URL을 함께 낸다 |
| 키워드 (최대 7개) | 파일명 변경, 파일 이름, 일괄 변경, 번호 붙이기, 직제순, 학교, 공문 |

## 2. 짧은 설명 (최대 200자)

파일 여러 개의 이름을 미리 보고 한꺼번에 바꿉니다. 파일 이름 속 학교·기관을 찾아 직제 순서대로 번호를 붙입니다. 인터넷에 접속하지 않습니다.

## 3. 설명

파일 여러 개의 이름을 한꺼번에 바꿔 주는 프로그램입니다. 바뀔 이름을 미리 보고 확인한 뒤 [실제 적용]을 눌렀을 때만 파일 이름이 바뀝니다.

※ 개인이 만든 비공식 프로그램이며 교육청 등 어느 기관과도 관련이 없습니다.

■ 이렇게 쓰세요
1. 파일이나 폴더를 창에 끌어다 놓습니다.
2. 교체·추가·지우기·숫자·번호·확장자 탭에서 기능을 골라 [미리보기에 반영]을 누릅니다.
3. 바뀔 이름을 확인하고 [실제 적용]을 누릅니다.

■ 주요 기능
- 문자열 교체, 앞·뒤에 추가, 지우기, 숫자 남기기·지우기, 확장자 일괄 변경
- 번호 붙이기: 파일 이름 속 학교·기관 이름을 찾아 직제 순서대로 번호를 붙입니다(충청북도 기본 직제 포함, 직접 편집 가능).
- 미리보기 되돌리기·다시 하기, 적용 되돌리기(마지막 1회), 다른 폴더로 옮기기
- 파일을 덮어쓰지 않으며, 하나라도 실패하면 바꾼 것을 모두 원래대로 되돌립니다.
- 인터넷에 접속하지 않습니다.

## 4. 새로운 기능

(첫 게시라 비운다. 다음 버전부터 `docs/change.md`의 해당 버전 내용을 옮겨 쓴다.)

## 5. 스크린샷

`images/store/1-main.png`, `images/store/2-org-editor.png`(1366×768). 만드는 법은 `tools/make_store_screenshots.py` 머리말을 본다. 화면의 파일 이름은 지어낸 것이다.

## 6. 인증 참고사항

> 별도 계정이나 서버 없이 바로 시험할 수 있습니다. 아무 파일 몇 개를 창에 끌어다 놓고 아래 탭에서 기능을 적용한 뒤 [실제 적용]을 누르면 됩니다.
> No account or server is needed. Drag a few files onto the window, apply a rename rule from the tabs at the bottom to preview, then press the Apply button (실제 적용) to rename them. The app makes no network connections.

## 7. runFullTrust 기능 사유 (500자 이내)

> Win32 desktop app (C#/.NET Framework) packaged as MSIX; runFullTrust is required to run the exe. It renames or moves only the files the user adds to the list, and only after the user presses Apply and confirms. Settings stay in app data; no network connections.

## 8. 연령 등급 설문 (IARC)

생산성 앱이라 모든 항목에 "아니오"로 답한다. 예상 등급은 전체 이용가(3+).

## 9. 제출 전 확인

- [x] 제품 이름 예약(2026-12-19, Store ID 9PNPTVR5L645), `msix/identity.json`의 `name`·`store_id` 입력
- [ ] 커밋·푸시한 코드에서 `build.bat` → `python tools/make_msix.py`
- [x] 점검용 MSIX 설치 점검(`--test`, 인증서 등록 전 사용자 확인)
- [ ] 개인정보처리방침 URL이 열린다
