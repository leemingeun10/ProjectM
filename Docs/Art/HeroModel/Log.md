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

## 5. 리깅과 아바타

### 리깅
- `RigMesh`, `model3d-tripo-rigging-v1`, 대상 `Assets/CharacterArt/Generated/Hero/Hero.prefab`(4절의 맞춘 메시). 실제 비용 **42** (282 → 240).
- 첫 호출은 "glTFast is required"로 검증에서 멈췄다(패키지 설치 여부를 비동기로 확인하는 중이었음). 비용 0, 바로 다시 호출해 성공. 다시 생성으로 세지 않는다.
- 결과는 FBX가 아니라 **GLB**(`Hero_Assets/selected.glb`)였다. 입력이 프리팹이면 생성기가 GLB로 내보내 올리고 GLB로 받는다. GLB에는 ModelImporter가 없어 기존 후처리(HumanoidSetup 등)가 그대로 돌지 않으므로, 같은 일을 하는 `HeroRig.cs`를 새로 만들었다(아래).
- 리깅 서비스가 모델을 다시 **1 m로 줄여** 돌려준다(적 모델과 같음).

**뼈대 구성** (Tripo 2족, 41개, 손가락 없음)
`Root` / `Hip` / { `Pelvis` / {`L_Thigh` / `L_Calf` / `L_Foot` / `L_ToeBase`, 같은 오른쪽, 넓적다리·종아리 비틀림 뼈 2개씩}, `Waist` / `Spine01` / `Spine02` / { `NeckTwist01` / `NeckTwist02` / `Head`, `L_Clavicle` / `L_Upperarm` / `L_Forearm` / `L_Hand`(+ 위팔·아래팔 비틀림 2개씩), 같은 오른쪽 } }.
Humanoid 매핑 22개(적과 같은 표): Hips, Spine, Chest, UpperChest, Neck, Head, 좌우 Shoulder/UpperArm/LowerArm/Hand, UpperLeg/LowerLeg/Foot/Toes.

### 후처리 (`Assets/Editor/CharacterPipeline/HeroRig.cs`, 적 모델 후처리와 같은 단계)
| 단계 | 결과 |
|---|---|
| 크기 | 1 m 정규화를 되돌림: 뼈 위치와 메시를 ×1.9457 (루트 배율 1 유지, 적은 루트 배율을 썼음) |
| 이음매 용접 (`HemWeights.WeldSeams`) | 713곳 가중치 평균 |
| T자 (`TPoseSolver`) | 전: 골반 4.9°, 척추 6.8°, 쇄골 11.2°/6.2°, 위팔 8.8°/7.0°, 아래팔 1.8°/2.2°, 넓적다리 5.7°/8.1°, 종아리 3.7°/2.3° → 후: 모두 0.00° |
| 원점 | 엉덩이 뼈 바로 아래 바닥 (x +0.9 cm, z -4.4 cm 옮김) |
| **관절 높이** | Tripo는 고관절을 골반 위(1.001 m)에, 발목을 발바닥(0.00 m)에 둔다. Mixamo 비율대로 고관절 **0.934 m**, 발목 **0.105 m**로 옮김(메시는 그대로). 이것만으로 Idle의 뜬 발이 8.4 → 4.9 cm로 줄었다 |
| 아바타 | `AvatarBuilder`로 T자 그대로 만듦 → `Hero_Avatar.asset` valid / human |
| 재질 | URP Lit, Smoothness 0.15, 색·노멀 2048 원본에 UV 섬 여백 16 px 채운 사본 `Hero_Color.png`/`Hero_Normal.png`, 게임 1024 (ASTC 6×6 / 4×4) |
| 칼 자리 `SwordSocket` | 손이 펴져 있어 주먹 구멍이 없다. Mixamo의 TempSword 쥐는 자리(손목→손끝의 43%)와 같은 비율로 손바닥 가운데에 둠 |
| 결과 | `Assets/CharacterArt/Generated/Hero/Hero_Player.prefab` (메시 1, 재질 1, 삼각형 9,400) |

### 두 아바타 비교 (T자 기준 자세, 월드 좌표 m)
| 뼈 | Mixamo | 새 모델 | 차이 | 다음 뼈 방향 차이 |
|---|---|---|---|---|
| Hips | (0, 0.998, 0) | (0, 1.001, 0) | 0.3 cm | 0.7° |
| Spine | (0, 1.097, -0.012) | (0, 1.001, 0) | 9.6 cm | 7.0° |
| Chest | (0, 1.214, -0.026) | (0, 1.095, 0) | 12.1 cm | 1.7° |
| Neck | (0, 1.498, -0.035) | (0, 1.446, 0) | 6.3 cm | 16.9° (Mixamo 머리가 앞으로 숙여짐) |
| L/R Shoulder | (∓0.061, 1.438) | (∓0.039, 1.445) | 4.0~4.5 cm | 11.7° |
| L/R UpperArm | (∓0.188, 1.436, -0.062) | (∓0.203, 1.445, 0) | 6.1~6.8 cm | **0.0°** (둘 다 수평) |
| L/R LowerArm | (∓0.462, 1.436) | (∓0.452, 1.445) | 6.0~6.7 cm | **0.0°** |
| L/R UpperLeg | (∓0.091, 0.931) | (∓0.104, 0.934) | 1.3~1.4 cm | 0.8° |
| L/R LowerLeg | (∓0.094, 0.525) | (∓0.104, 0.522) | 1.1~1.3 cm | 2.8° |
| L/R Foot | (∓0.091, 0.105, -0.026) | (∓0.104, 0.105, 0) | 2.7~2.8 cm | 발끝 방향 차이 있음 |
- 팔·다리는 두 아바타 모두 정확한 T자(팔 수평, 다리 수직)라 기준 자세가 같다. 앞뒤 3~6 cm 차이는 Mixamo 인형의 어깨가 뒤로(z -0.06) 가 있기 때문이다.
- humanScale: Mixamo 1.035, 새 모델 1.007.
- 척추 뼈 배치는 다르다(Tripo 척추가 엉덩이와 같은 높이에서 시작). 근육 값은 비율로 옮겨지므로 동작에는 큰 영향이 없다.

### 동작 재생 (`HeroClips.cs`, 그림 `motions_hero_1.png` / `motions_hero_2.png`: 줄마다 한 동작, 6프레임)
팔이 몸을 뚫는지: 손·아래팔 중간점이 척추 축(엉덩이→목)에서 가장 가까워지는 거리. 새 모델 몸통 반폭은 옷 포함 약 15 cm.
| 동작 | 새 모델 | Mixamo |
|---|---|---|
| 대기 Idle | 33.3 cm | 23.4 cm |
| 방어 Guard | 33.6 | 23.7 |
| 베기 Slash | 33.5 | 23.7 |
| 찌르기 Thrust | 24.9 | 21.5 |
| 좌→우 SlashLR | 34.1 | 28.1 |
| 우→좌 SlashRL | 32.1 | 26.1 |
| 내려베기 SlashDown | 27.5 | 24.9 |
| 반격 Counter | 37.7 | 31.8 |
| (컨트롤러 밖) SlashUp | 36.3 | 32.3 |
| 피격 Battle_Ready / Hit_Light / Hit_Heavy | 팔이 몸통 높이에 오지 않음 | 같음 |
| 단련 가부좌 / 팔굽혀펴기 / 목각인형 / 물구나무 | 36.6 / 29.2 / 몸통 높이에 안 옴 / 52.4 | 31.6 / 25.2 / 21.9 / 50.1 |
| 걷기 Walking | 30.3 | 31.4 |
- 모두 재생되고 팔이 몸을 뚫는 동작은 없다. 그림으로 어깨가 꺾이는 곳도 찾지 못했다. 근육 설정은 고치지 않았다.

### 발 높이 (적 모델 때의 방식: 모델별로 발을 땅에 붙여 구운 클립 + override 컨트롤러)
| 클립 | 원래 클립을 새 모델에 그대로 | 새로 구운 클립 |
|---|---|---|
| Idle | 한 발 4.4~4.9 cm 뜨고 다른 발 0.7~0.9 cm 묻힘 | 낮은 발 0.00 cm, 두 발 높이 차 최대 0.8 cm |
| Guard | 낮은 발이 최대 22.4 cm 뜸 | 낮은 발 0.00 cm, 두 발 높이 차 최대 1.8 cm |
- 굽는 법(`HeroClips.BakeGrounded`): 원래 클립을 Foot IK를 켜고 재생(클립의 발 목표 = Mixamo의 땅에 붙은 발)한 자세를 Humanoid 근육 값으로 다시 적고, 낮은 발이 바닥에 닿도록 몸을 내린다. 결과 `Clips/Hero_Idle.anim`, `Clips/Hero_Guard.anim`.
- **다시 구운 피격 클립 3개**: `HitReactionBaker.BakePrefab`(새로 추가한 한 모델용 입구)로 새 모델의 Guard에서 `HitReactions/Hero/Battle_Ready`, `Hit_Light`(머리 7.4 cm·14°), `Hit_Heavy`(17.6 cm·31.8°), 발 움직임 0 mm. 기존 `HitReactions/Player`는 CharacterB(비무의 Mixamo 인형)가 계속 쓰므로 그대로 둠.
- `Hero_Animator.overrideController`: Idle, Guard, Battle_Ready, Hit_Light, Hit_Heavy 다섯 상태를 새 클립으로 바꿈.

### 걷기 미끄럼
- 걷기 클립을 제자리 재생할 때 디딘 발이 뒤로 가는 속도: Mixamo **0.910** humanoid 단위/초(2026-11-27 Play에서 잰 `walkClipSpeed` 0.91과 같음, 측정 방법 확인), 새 모델 **0.943**. 0.91 그대로면 새 모델의 디딘 발이 약 3.5% 미끄러지므로 6단계에서 0.943으로 바꾼다.
- 디딘 발목 높이 평균: Mixamo 10.2 cm, 새 모델 10.3 cm.

## 6. 게임에 연결 (Survey.md 4-3절 목록대로)

| 곳 | 바꾼 것 |
|---|---|
| `CharacterAppearances.asset` (외형 표) | 세 줄의 prefab: `Character_TPose` → `Hero_Player` / `Hero_Player_Ch2` / `Hero_Player_Ch3`. tint: #9E7A57 / #333345 / #E6DBD1 → 모두 흰색(색 곱하기 없음) |
| 씬 `CharacterA` (전투의 주인공) | Mixamo 인스턴스를 풀고(unpack) 그 안을 바꿈: 새 뼈대 `Armature`와 `Body`를 CharacterA 바로 아래에, Animator의 아바타 `Hero_Avatar`, 컨트롤러 `Hero_Animator.overrideController`. `TempSword`(+`SwordTip` 궤적)를 `R_Hand/SwordSocket`으로(칼 중심이 소켓 앞 0.4 m, `CharacterModelSwitcher`와 같은 규칙). `WorldHpBar`를 키 차이만큼 0.15 m 올림(2.10 → 2.25). Mixamo의 `Alpha_Joints`, `Alpha_Surface`, `mixamorig:Hips` 삭제. CharacterA 오브젝트와 그 컴포넌트는 그대로라 밖에서 가리키는 4곳(BattleReplayController.characterA·worldHpA, StrokeAnimationPlayer.motionPlayer, BattleCameraRig.characterA)은 바뀌지 않음. 도구: `HeroSceneHookup.cs` |
| 로비 `LobbyScreenController.idleClip` | `Idle.fbx` → `Hero_Idle.anim` (발이 땅에 붙은 대기) |
| 단련 `CharacterInfoScreenController.idleClip` | 같음 |
| 스토리 맵 `StoryFieldController.idleClip` | 같음. NPC용 `actorIdleClip`은 그대로 |
| 스토리 맵 `walkClipSpeed` | 0.91 → **0.943** (5절 측정) |
| 색 입히는 코드 (`CharacterInfoStage.ApplyTint`, `FieldFigure.Tint`) | 코드는 고치지 않음. 흰색 tint에서는 아무것도 바꾸지 않는다(재질 하나, 밝기 비율 1) |
| 테스트 `CharacterAppearanceTests` | "모델 하나, 색으로만 구분" 테스트를 "모델이나 색이 다르다"로 바꾸고, "세 줄이 같은 메시, 1장은 흰색" 테스트를 더함 |
| CharacterB | 바꾸지 않음 (비무 상대 = Mixamo 인형, `HitReactions/Player` 피격 클립) |

### 장별 외형 처리
- 텍스처 모델에 표의 색을 곱하면 피부·머리·머리띠까지 같이 어두워지거나 바랜다. 그래서 **옷만 바꾼 텍스처 사본**을 쓴다(`HeroLooks.cs`).
  - 옷 = 머리 상자(바닥 위 1.58 m 이상, 좌우 ±0.14 m) 밖의 삼각형이 덮는 텍셀 가운데 채도가 낮은(회색) 텍셀. 피부·머리카락·청록 머리띠는 채도나 밝기로 빠진다.
  - 새 색 = 장의 색 × (그 텍셀 밝기 / 옷 평균 밝기, 대비 60%로 줄임). 주름과 기운 자국의 명암이 남는다.
  - 2장 `Hero_Color_Ch2.png` 검푸른 #333345, 3장 `Hero_Color_Ch3.png` 미색 #E6DBD1. 재질과 프리팹 변형(`Hero_Player_Ch2/Ch3.prefab`) 하나씩. 메시·뼈대·동작은 같은 것.
- 미리보기: `Docs/Art/HeroModel/chapter_looks_preview.png` (왼쪽부터 1·2·3장).

## 7. 확인

### EditMode 전체
- **1,172 통과, 실패 0, 건너뜀 5** (어제 1,171 + 새 외형 테스트 1).
- 첫 번째 전체 실행은 `SoundTests.Facade_OutsidePlay_LogsTheCallsAndPlaysNothing` 1개 실패: Play를 끝낸 직후라 정적 `Sound.Current`에 Play 중에 파괴된 오브젝트가 남아 있었다("Expected null, But was <null>"). 스크립트 도메인을 다시 불러온 뒤 전체를 다시 돌려 0 실패. 이번 변경과 관계없음.
- 콘솔 오류 6개는 모두 온라인 테스트가 일부러 남기는 로그(인증 프로필, PvP 재생 불일치).

### Play (확인용 세이브 `Temp/VerifySave`, 오프라인 강제)
| 항목 | 결과 |
|---|---|
| 로비 (대기) | 새 모델이 `Hero_Idle`로 서 있음. 확인용 세이브가 3장 진행이라 3장 외형(미색)이 나옴 |
| 스토리 전투 한 판 (1장 낭인, 슬롯 1 무공) | CharacterA가 `Hero_Idle` → `Combat_SlashLR` → `Battle_Ready` → `Hit_Light` → `Combat_Counter` 재생. 칼과 궤적이 오른손에 붙어 따라감 |
| 비무 한 판 | 실제 비무는 서버 판정이라 오프라인 확인 모드에서는 할 수 없다. 서버 경로와 같은 화면 설정(비무 무대, CharacterB 기본 Mixamo 인형)에 `BattleMatchups.Sparring`으로 로컬 계산한 판(슬롯 1 대 슬롯 2)을 재생: 새 모델 동작 정상, CharacterB는 바뀌지 않음 |
| 단련 한 번 | 실제 단련도 서버를 거쳐야 해서 오프라인에서는 시작되지 않는다. 단련 화면이 쓰는 `CharacterInfoStage`를 같은 클립·Foot IK 설정으로 따로 만들어 외공 3단(팔굽혀펴기, 목각인형 치기, 물구나무)과 내공(가부좌)을 재생: 모두 끝까지 재생. 물구나무는 Mixamo 인형과 같은 한 손 자세(오른손 바닥, 머리 0.34~0.35 m)이고 오른손이 바닥보다 4.1 cm 낮음(Mixamo 1.9 cm) |
| 1·2·3장 맵 걷기 | 세 장 모두 지도에 들어가 걸음. 3장은 산문 앞에서 돌계단을 올라 2.65 m까지 오름. 디딘 발목이 그 아래 땅에서 평지 평균 10.3 cm(바인드 발목 높이 10.5 cm = 발바닥이 땅에 닿음), 계단 평균 14.6 cm, 최대 28.8 cm(계단 모서리) |

### 걷기 미끄럼 (Play)
- 이동 속도 3.6 m/s(게임 값): 디딘 발이 땅에서 1.97~2.21 m/s 움직임. 걷기 클립 재생 배율이 상한 1.89배(= `WalkClipPace` 1.8 / (0.943 × humanScale 1.007))라 3.6 m/s에서 미끄러지는 것은 `FieldTuning`에 적혀 있던 기존 상태와 같다(전에도 3.6 m/s에서 미끄러짐을 재고 고치지 않음).
- 이동 속도 1.8 m/s(클립이 맞춰진 속도)로도 재 보니 0.82 m/s가 나왔다. 제자리 재생에서는 디딘 발 속도가 클립 1초당 0.943 단위로 맞는데, 지도 위의 수치에는 방향 전환·가감속·대기와의 섞임이 들어가 있다. 기기에서 눈으로 확인할 것(남은 문제).

### 삼각형 수 (화면에 보이는 메시, 카메라 시야 안)
| 화면 | 전 (Mixamo) | 후 (새 모델) |
|---|---|---|
| 전투 (1장 낭인) | 86,920 | **41,000** (주인공 9,400 + 낭인 9,842 + 무대) |
| 로비 무대 (`CharacterInfoCamera`) | 55,334 | **9,414** |
| 로비 뒤 전투 카메라 (로비 UI 아래에서 계속 그림) | 83,136 | 37,216 |
- "전"은 같은 장면에서 새 모델 9,400을 Mixamo 인형 55,320(몸 34,480 + 관절 20,840)으로 바꿔 계산했다. 바뀐 것은 이 모델뿐이다.
- Unity 프레임 통계(그림자 패스 포함)는 전투에서 84,362 (후).

### 캡처 (`Docs/Art/HeroModel/`)
| 내용 | 파일 |
|---|---|
| 로비 대기 | `capture_lobby_idle.png` |
| 전투 (공격 중) | `capture_battle_attack.png` |
| 피격 순간 | `capture_battle_hit.png` |
| 비무 | `capture_sparring.png` |
| 단련 (외공 3단 × 2프레임 + 내공) | `capture_training.png` |
| 걷는 맵 (1장, 2장) | `capture_map_ch1_walk.png`, `capture_map_ch2_walk.png` |
| 3장 계단 | `capture_map_ch3_stairs.png` |
| 장별 외형 세 가지 (로비 무대에서) | `capture_chapter_looks_lobby.png` (+ `chapter_looks_preview.png`) |
| Mixamo 캐릭터와 겹침 비교 | `hero_player_vs_mixamo_front.png`, `hero_player_vs_mixamo_side.png` (리깅 뒤 최종), `hero_fit_vs_mixamo_*.png` (리깅 전) |
| 기타 | `hero_v1_raw_views.png`, `hero_player_tpose_views.png`, `motions_hero_1.png`, `motions_hero_2.png`, `reference/` |

### 세이브 해시 비교
- 백업: `D:\ProjectM_SaveBackup_HeroModel_20261202` (945개, Play 전).
- 끝난 뒤: 944개 같음, 1개 다름(Unity Insights 자체 기록), 없어진 것 0, 새로 생긴 것 40개(Unity Editor Analytics `ArchivedEvents`). 게임 세이브(progress, storymap, cultivation, pvp_record, technique_*, cloud_sync, audio_settings) 모두 같음.
- 테스트가 다시 쓴 `TestResults.xml`은 백업에서 되돌렸다. 새 Unity 분석 파일은 삭제 금지 규칙에 따라 그대로 둠.

## 비용 합계
| 단계 | 호출 | 실제 비용 | 잔액 |
|---|---|---|---|
| 2 컨셉 | gemini-3.0-pro 1회 | 23 | 347 → 324 |
| 2 배경 제거 | photoroom 1회 | 3 | 324 → 321 |
| 3 메시 | tripo3-1 1회 | 39 | 321 → 282 |
| 5 리깅 | tripo-rigging-v1 1회 (+ 검증에서 멈춘 0포인트 1회) | 42 | 282 → 240 |
| 합계 | 4회 | **107** (한도 300) | **347 → 240** |
다시 생성 0회.
