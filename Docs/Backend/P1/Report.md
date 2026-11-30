# 백엔드 1단계 확인 기록

브랜치 `feature/backend-p1`. 클라우드는 development 환경만 쓴다 (`AuthProfileRules.EnvironmentName`).

## 2026-11-30 (2차): development 환경에서 온라인 확인

- 환경: development `61279e96-0500-497a-ab56-b9c19e2b557f` (에디터 대상 환경도 development). production은 건드리지 않았다.
- 배포: ProjectMTraining 모듈 (Train, GetTrainingStatus, ImportDeviceCultivation). 2회 배포 (보호 데이터로 옮기기 전, 후).
- 단련 데이터: Cloud Save **Protected** player data의 `cultivation` 키. 클라이언트는 읽기만 되고 (SDK에 Protected 쓰기 옵션이 없음), 모듈이 서비스 토큰으로 쓴다.

### verify 플레이어
| 플레이어 ID | 무엇 |
|---|---|
| `wvTwtQKahNnoLw5Dqa5rkoZZdZsS` | 첫 게스트, 이후 아이디 `verify_p1` 연결. storymap cleared 2, Protected cultivation 내공 10 (20261130) |
| `kbStR02M09SzRuQeUIXVuzEw0Abx` | 로그아웃 뒤 새 게스트. storymap cleared 1 |

`wvTw…`의 Default 영역에는 조작 시험으로 쓴 `cultivation` (990/990) 키가 남아 있다. 서버는 이 키를 읽지 않는다.

### Play 확인 (확인용 모드, verify 프로필)
| 세션 | 확인 | 결과 | 캡처 |
|---|---|---|---|
| A | 새 세이브 → 게스트 로그인 → 서장, 1-1 → 단련 1회 | 서장·1-1 클리어(전투 포함), 내공 +10 서버 승인 | 07 |
| A2 | 클라우드 직접 읽기 | Default storymap cleared 2, Protected cultivation 내공 10 | - |
| A2 | 조작 후 같은 날 다시 단련 (Default에 990 쓰기, 기기 세이브 500/500·어제 날짜) | 서버 거절 "already_trained_today", 기기 값이 서버 값(내공 10)으로 돌아감 | 08 |
| B | 기기 세이브를 비우고 다시 시작 | storymap 클라우드→기기, 내공 10 복원, 로비 "1-2", "오늘은 마쳤다" | 09 |
| B | 계정 만들기 → 로그아웃 → 기기 세이브 비우기 → 같은 아이디로 로그인 | 같은 플레이어 ID 유지, 진행·단련 복원, 장면 다시 불러옴 | 10, 12 |
| B | 틀린 비밀번호 | 처음엔 "서버 문제"로 안내됨 → 분류를 고침 (세션 C에서 다시 확인) | - |
| C | 새 게스트에서 이미 있는 아이디로 계정 만들기 | "이미 있는 아이디입니다." (409 ENTITY_EXISTS) | 13 |
| C | 틀린 비밀번호로 로그인 | "아이디 또는 비밀번호가 맞지 않습니다." (400 WRONG_USERNAME_PASSWORD), 게스트로 돌아감 | 11 |
| C | 다른 계정(verify_p1)으로 로그인 | 장면 다시 불러옴, 로비·스토리 탭이 계정 진행(2/23, 1-2)으로 바뀜 | 14 |

### 서버 호출 수 (Cloud Code + Cloud Save)
| 세션 | Cloud Save | Cloud Code | 합계 |
|---|---|---|---|
| A | 3 | 2 | 5 |
| A2 | 6 (게임 1 + 확인 도구 5) | 2 | 8 |
| B | 2 | 2 | 4 |
| C | 3 | 2 | 5 |

한 세션 최대 8회 (한도 100). 인증 요청은 별도: 게스트 로그인 4, 계정 만들기 2, 아이디 로그인 4, 실패 뒤 게스트 복귀 1.

## 2026-11-30 (1차): development 환경이 없던 때
- 환경 목록에 production만 있어 development 로그인이 `400 invalid environment name provided`로 거절되었다.
- 오프라인 경로만 확인했다: 로비 "오프라인", 단련 "온라인 필요", 오프라인 서장 클리어와 무공 슬롯 저장, 계정 입력 규칙 안내 (캡처 01~06).
