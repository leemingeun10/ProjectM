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

## 1. 기준 틀 측정 (Mixamo `Character_TPose.fbx` 바인드 자세)

도구: `Assets/Editor/CharacterPipeline/HeroFrame.cs` (`HeroFrame.WriteMixamoReference`). 메시를 BakeMesh로 굽고 Humanoid 뼈 위치를 읽는다. 높이는 발바닥(메시 최저점)에서 잰다.

| 항목 | 값 |
|---|---|
| 키 (메시 바닥~정수리) | **1.805 m** |
| 머리 뼈 / 목 뼈 높이 | 1.601 / 1.498 m |
| 어깨(위팔 뼈) 높이 | **1.436 m** (키의 0.796) |
| 엉덩이 뼈(Hips) / 골반(넓적다리 뼈) 높이 | 0.998 / **0.932 m** (키의 0.516) |
| 무릎 / 발목 높이 | **0.526** / 0.105 m |
| 어깨 너비 (좌우 위팔 뼈 사이) | **0.375 m** |
| 골반 너비 (좌우 넓적다리 뼈 사이) | 0.183 m |
| 두 손목 사이 | 1.476 m, 손끝까지 메시 폭 1.947 m |
| 팔 각도 | 위팔·아래팔 모두 **수평** (좌 -0.005°, 우 +0.005°), 앞뒤 기울기 0° |
| 손바닥 방향 | **정확히 아래** (아래 방향과 0.04°) |
| 손가락 | **펴고 붙임**: 가운뎃손가락 굽힘 0°, 검지-새끼 벌림 0°. 엄지는 손 방향에서 39° 앞쪽으로 벌어짐 |
| 다리 벌림 | **0°** (다리 곧게 아래로), 두 발목 사이 0.183 m = 골반 너비 |
| 발 방향 | 발끝이 +Z에서 바깥으로 1.5° |
| 정면 방향 | **+Z** |
| 원점 | **두 발 사이 바닥** (루트 y 0, 메시 바닥 -0.0001, 좌우 중심 x 0, Hips z 0, 두 발 중점 z -0.026) |
| 머리 | 목에서 머리 뼈가 17° 앞으로 (Mixamo 인형의 뼈 배치) |
| 삼각형 | 55,320 |

실루엣 (흰 배경, 검은 실루엣, 직교, 1024px = 2.2m, 바닥이 아래에서 5cm):
- `Docs/Art/HeroModel/reference/mixamo_front_silhouette.png`
- `Docs/Art/HeroModel/reference/mixamo_side_silhouette.png`

## 2. 컨셉 그림

### 1장 일러스트에서 확인한 주인공 (chapter1_overview.png, 16장)
- 밝은 회색의 깃을 여민 저고리, 엉덩이까지. 기운 자국. 소매는 손목 위로 조금 짧음.
- 회색 바지, 종아리 중간에서 해어진 밑단. 맨발.
- 청록 머리띠, 뒤에서 묶음(짧은 끝). 검은 머리를 뒤로 묶은 짧은 꼬리머리(목 언저리).
- 허리띠: 16장 중 몇 장(1-3/2, 1-5/1, 1-6/1 등)은 청록 띠, 나머지는 회색·어두운 끈. 화풍 규칙("채도 있는 색은 머리띠 하나")에 따라 **좁은 회색 천 띠**로 정했다.
- 마른 십대 소년. 다만 몸의 비율은 지시대로 Mixamo 실루엣(어른 비율)에 맞춘다.

### 생성
- `Hero_Concept_B1.png` (gemini-3.0-pro, 참조 = Mixamo 정면 실루엣 `Hero_PoseRef_Front.png`). 문구 전문: `Assets/CharacterArt/Concept/Protagonist/Protagonist_Concept_Prompt.txt`.
- 결과: 자세와 몸의 윤곽이 실루엣과 겹친다(`reference/concept_B1_vs_silhouette.png`: 회색 = 실루엣, 파랑 = 컨셉, 남색 = 겹침). 팔 높이·손 모양·다리 간격·키·머리 크기 일치.
- 어긋남: 머리가 꼬리머리가 아니라 **정수리 상투**로 나와 실루엣보다 약 10cm 높다. 허리띠 매듭 끝 두 가닥이 앞에 짧게 내려온다. 자세·비율이 맞으므로 다시 그리지 않았다.
- 배경 제거: `Hero_Concept_B1_nobg.png` (photoroom). 모서리 투명, 한 덩어리, 바닥 그림자 없어짐.

| 호출 | 실제 비용 | 잔액 |
|---|---|---|
| 컨셉 생성 (gemini) | 23 | 347 → 324 |
| 배경 제거 (photoroom) | 3 | 324 → 321 |

## 3. 3D 생성

- `GenerateMesh`, `model3d-tripo3-1`, 참조 `Hero_Concept_B1_nobg.png`, 문구 "matte cloth, no specular highlights, flat even albedo colors", FBX. 결과 `Assets/CharacterArt/Generated/Hero_V1/Hero_V1.prefab` (guid ef5365910434ea547b789b3a4928eaca). 생성기 원본 FBX는 `D:\ProjectM_ArtOriginals\GeneratedAssets\ef53…\`로 옮김.
- 실제 비용 **39** (321 → 282). 100 미만이라 계속.
- 면 수는 지정하지 못했다(0절). 결과 **삼각형 9,400**, 정점 6,295. 목표(10,000~15,000)보다 6% 적다. 적 3종(9,438~9,842)과 같은 수준.
- 메시 1개, 재질 1개(URP Lit), 텍스처 색 2048 + 노멀 2048.
- 원본 크기 1.0 m, 루트 회전 (270, 90, 0)으로 +Z를 봄.

**겉모습 점검** (`hero_v1_raw_views.png`: 정면·옆·뒤·3/4, 아래 줄은 머리 앞뒤와 손 확대)
| 항목 | 결과 |
|---|---|
| 일러스트와 맞는가 | 밝은 회색 깃 여민 저고리, 기운 자국, 회색 띠, 종아리 중간에서 해어진 바지, 맨발, 청록 머리띠: 맞음. **머리는 정수리 상투**(일러스트는 목까지 오는 꼬리머리) |
| 손가락 | 네 손가락이 붙은 납작한 손 + 엄지 (지시대로 붙임). 손가락 사이는 텍스처의 선뿐. 무너짐 없음 |
| 머리띠 | 이마를 두르는 띠가 온전함. 뒤 매듭 끝 없음 |
| 얼굴 | 무너짐 없음. 컨셉보다 조금 단순 |
| 좌우 대칭 | 정점마다 좌우 거울 위치의 가장 가까운 정점까지: 중앙값 4 mm, 90% 8 mm, 99% 13 mm (키 1 m 기준). 2 cm 넘는 곳 10개는 모두 앞 허리띠 매듭 |
| 조각 | 한 덩어리 (떠 있는 조각 없음) |

## 4. Mixamo 틀에 맞추기 (리깅 전)

도구: `Assets/Editor/CharacterPipeline/HeroFit.cs`. 뼈가 없으므로 두 모델 모두 같은 방법(정면 실루엣 2048px에서 잰 표지점)으로 비교했다.

**맞춘 방법**
1. 루트 회전을 정점에 구워 넣어 루트 회전 0, +Z 정면.
2. 키 대신 **어깨선(팔 중심 높이)을 Mixamo와 같게** 균일 배율 ×1.9468. 머리 위 상투(약 10 cm) 때문에 전체 키를 1.805 m에 맞추면 어깨가 10 cm 낮아져 모든 팔 동작의 손 위치가 달라지므로, 동작에 중요한 어깨와 골반을 기준으로 삼았다.
3. 다리 높이: 사타구니 높이를 Mixamo와 같게 다리를 ×1.019 늘이고 그만큼 몸통을 ×0.974 줄임(어깨 위는 그대로).
4. 원점: 좌우 중심 x=0, 바닥 y=0, 발 부분(바닥에서 12 cm 아래 정점) 앞뒤 중심을 Mixamo 발과 같은 z로 (-5.7 mm 이동).
5. 메시 1개·재질 1개 그대로(합칠 것 없음). 결과 `Assets/CharacterArt/Generated/Hero/Hero.prefab` + `Hero_Mesh.asset`.

**맞춘 뒤 수치** (Mixamo → 새 모델)
| 항목 | Mixamo | 새 모델 | 차이 |
|---|---|---|---|
| 팔 중심 높이 (어깨선) | 1.437 | 1.441 / 1.438 (좌/우) | +0.4 / +0.1 cm |
| 어깨 윗선 (x=±0.11H) | 1.516 | 1.522 | +0.6 cm |
| 사타구니 | 0.843 | 0.845 | +0.2 cm |
| 팔 기울기 (아래로) | 0.2° / 0.1° | 0.6° / 0.5° | 0.4° (리깅 뒤 T자 보정으로 0) |
| 다리 벌림 | -1.0° | -0.8° | 0.2° |
| 발목 사이 | 0.177 | 0.172 | -0.5 cm |
| 손끝 사이 반폭 | 0.972 / 0.973 | 0.971 / 0.972 | -0.1 cm |
| 몸통 폭 (0.62H, 옷 포함) | 0.233 | 0.298 | +6.5 cm (옷 두께, 맞추지 않음) |
| **키 (정수리)** | **1.805** | **1.942** | **+13.7 cm (상투 약 10 cm + 머리가 조금 큼)** |
| 정면 | +Z | +Z | 같음 |

- 뒤집힌 면: 꼭짓점 법선과 반대인 삼각형 19개(0.2%)를 찾았으나 모두 옷 주름·띠 접힌 곳의 가는 삼각형(법선과 90~148°, 넓이 1.4 cm² 이하)이라 실제로 뒤집힌 면은 아니다. 고치지 않았다.
- 떠 있는 조각: 없음.
- 겹침 그림 (회색 = Mixamo, 파랑 = 새 모델, 남색 = 겹침, 왼쪽 눈금 10 cm): `Docs/Art/HeroModel/hero_fit_vs_mixamo_front.png`, `hero_fit_vs_mixamo_side.png`.
