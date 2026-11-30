# 백엔드 1단계 확인 기록 (2026-11-30)

브랜치 `feature/backend-p1`. 클라우드는 development 환경만 쓰도록 코드에 고정했다 (`AuthProfileRules.EnvironmentName`).

## 막힌 곳: development 환경이 없다
- 에디터에서 받아 온 환경 목록(프로젝트 ce4694cc-…)에는 `production` 하나만 있다.
- 실제로 development에 로그인하면 서버가 거절한다.
  `400 INVALID_PARAMETERS "invalid environment name provided"`
  (requestId 785f3827-68c9-4b71-b96d-38fe25858354, 15368892-23d9-42e2-b172-982d67dd1557, b873fdfa-089a-4a11-8ed2-943bcbfcb008, 1e73e59f-3326-4e7c-858c-bc31e8d2757c)
- 그래서 Cloud Code 배포와 온라인 Play 확인(클라우드 업로드·복원, 서버 거절, 계정 만들기·로그인)은 하지 못했다.
- production에는 아무것도 배포하거나 쓰지 않았다. 배포 도구(`Tools/Backend/단련 모듈 development 배포`)는 development가 아니면 배포를 거부한다.

## Play 확인 (확인용 모드, verify 프로필, 빈 Temp/VerifySave)
| 확인 | 결과 | 캡처 |
|---|---|---|
| 시작 시 게스트 로그인 시도 → 실패 시 기기 세이브로 진행 | 실패(환경 없음) 후 오프라인으로 정상 시작 | 01 |
| 로비 상단 온라인/오프라인 표시 | "오프라인" | 01 |
| 단련 카드 / 단련 화면 | "온라인 필요", 두 버튼 잠김, 잠긴 버튼을 눌러도 저장·호출 없음 | 01, 04 |
| 설정 > 계정 (오프라인) | 상태 문구, 계정 만들기·로그아웃 잠김 | 02 |
| 아이디·비밀번호 규칙 위반 안내 | 한국어 안내 (예: "아이디는 3~20자로 정하세요.") | 03 |
| 무공 제작 (오프라인) | 1턴 그리고 슬롯 1 저장, 저장 번호 1 | 05 |
| 스토리 (오프라인) | 서장 클리어, storymap.json cleared 1 | 06 |
| 로그인 실패 흉내 (ProjectM.ForceOffline) | 서비스 초기화 없이 오프라인, 로비 "오프라인" | - |

서버 호출(Cloud Code + Cloud Save): 0회. 인증 요청은 4회(게스트 3, 아이디 로그인 1)였고 모두 환경 오류로 거절되었다.
