# 주인공 3D 모델 (1장 외형) 작업 기록

브랜치 `feature/hero-model` (`feature/cut-art-test` 1bed82d에서 시작). 시작 때 에디터는 Play 중이 아니었다.

## 0. 조사 (무료)

### 적 모델 절차 (Survey.md 3-2 다시 읽음)
컨셉(gemini-3.0-pro) → 배경 제거(photoroom) → 메시(`model3d-tripo3-1`, 참조 = 배경 제거본, FBX) → 리깅(`model3d-tripo-rigging-v1`, 뼈 41개, 손가락 없음) → 후처리 `Assets/Editor/CharacterPipeline/`
(HumanoidSetup → TPoseSolver → MaterialStandard → HemWeights(이음매 용접) → BattlePrefab(키 배율, 원점, SwordSocket, Idle 높이) → CharacterInspector), 피격은 `HitReactionBaker`.

### 생성 도구에서 확인한 것
| 항목 | 결과 |
|---|---|
| 3D 생성 모델 | Tripo 3.1(단일/다시점), Tripo P1, Tripo P2(단일/다시점/쿼드), Hunyuan 3D 3.1 Pro(단일/다시점) |
| 면 수 지정 | 모델은 받지만(`face_limit`) **MCP 생성 명령에는 칸이 없다**. 패키지 소스상 자산별 설정 `useFaceLimit`의 기본값이 꺼짐이라 모델 기본값을 쓴다. Tripo 3.1 기본값은 "최대 10,000면"(적 3종 9,400~9,800 삼각형) |
| 리깅 | `model3d-tripo-rigging-v1` (2족 전용, 손가락 뼈 없음). 선택 옵션은 미리 정해진 동작 하나를 입히는 것뿐 |
| 배경 제거 | `photoroom-bg-removal` (RemoveImageBackground). 메시 생성은 배경이 투명한 참조만 받는다(패키지가 모서리 투명 여부를 검사) |
| 다시 짜기 | `model3d-tripo-retopo`, `model3d-tencent-smarttopology` |

### 견적 (생성 없이 받은 값, `AiAccountProbe.QueueQuote` 추가)
| 명령 | 모델 | 견적 |
|---|---|---|
| GenerateImage 1024 + 참조 | gemini-3.0-pro | 23 |
| RemoveImageBackground | photoroom-bg-removal | 3 |
| GenerateMesh + 참조 | model3d-tripo3-1 | **39** |
| GenerateMesh + 참조 | model3d-hunyuan-3d-pro-3-1 | 77 |
| GenerateMesh + 참조 | model3d-tripo-p2 | 186 |
| RigMesh | model3d-tripo-rigging-v1 | **42** |
| RetopologyMesh | model3d-tripo-retopo | 59 |

계획: 컨셉 23 + 배경 3 + 메시 39 + 리깅 42 = **107** (단계마다 한 번씩 다시 해도 최대 214). 한도 300, 시작 잔액 **347**.
메시는 적 모델과 같은 Tripo 3.1을 쓴다(면 수가 목표 범위 아래 끝인 약 1만으로 나오는 모델이고 가장 싸다).
