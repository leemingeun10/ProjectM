# 그림·모델 제작 기록 조사 (2026-12-01)

주인공 3D 모델(Meshy)과 스토리 컷 일러스트를 만들기 전에, 지금까지 그림과 모델을 어떻게 만들었는지 저장소 안의 기록으로 정리한 문서다. 이번 조사에서는 아무것도 생성하거나 고치지 않았다. 유료 호출은 0회다.

근거로 쓴 것:
- `GeneratedAssets/` (Unity AI 생성기가 남긴 원본과 `.json` 기록, 87개 폴더, 기록 106개)
- 에셋 옆의 `*_Prompt.txt` 기록 6개, 커밋 기록
- 에디터에서 읽기 전용으로 읽은 임포트 설정, 메시, 아바타, 씬 참조 (Play 사용 안 함)

## 먼저 알아야 할 것 다섯 가지

1. **저장소에 Meshy로 만든 것은 없다.** 적 모델 3종은 모두 Unity AI 생성기의 Tripo(메시 `model3d-tripo3-1`, 리깅 `model3d-tripo-rigging-v1`)로 만들었다. Meshy라는 단어는 코드·문서·기록 어디에도 없다.
2. **지금 주인공은 Mixamo 기본 인형(Y Bot)이다.** 텍스처가 없고, 장별 외형은 색만 바꾼다. 삼각형이 55,320개로 적 모델(약 9,500개)의 여섯 배다.
3. **컷 화면은 정사각형(1:1)이다.** 그림 자리가 1080×1080이고 비율 보정이 없어서, 16:9 그림을 넣으면 세로로 늘어난다.
4. **아트 카탈로그는 만들어져 있지만 아무 데서도 읽지 않는다.** 스토리 재생기는 언제나 자리 표시를 띄운다.
5. **이미 있는 컷 5장은 지금 대본의 컷과 맞지 않는다.** 2026-11-15에 만든 시험 그림이고, 대본은 2026-11-25에 새로 들어왔다.

---

## 1. 기존 컷 일러스트

### 1-1. 파일 목록 (`Assets/StoryArt/Chapter1/`)

| 파일 | 크기 | 비율 | 무엇인가 | 대본의 어느 컷인가 |
|---|---|---|---|---|
| `Cut_1-1a_A1.png` | 1024×1024 | 1:1 | 화풍 A(컨셉과 같은 3D 렌더풍) 시험. 새벽 골목에 웅크린 소년 | 맞는 컷 없음 |
| `Cut_1-1a_B1.png` | 1024×1024 | 1:1 | 화풍 B(수묵·수채) 시험. 같은 장면. 그림이 가운데 띠(y 270~742)에만 있고 위아래는 빈 종이 | 맞는 컷 없음 |
| `Cut_1-1a_B1_169.png` | 1024×576 | 16:9 | 위 그림을 잘라 낸 것 (218~794행) | 맞는 컷 없음 |
| `Cut_1-2a_B1.png` | 1024×1024 | 1:1 | 화풍 B. 국밥집 뒷문에서 만두를 쥐고 달아나는 소년 | 맞는 컷 없음 (1-2의 컷은 "찜통 앞에 선 소년", "장작더미 틈에서 만두를 삼키는 소년") |
| `Cut_1-2a_B1_169.png` | 1024×576 | 16:9 | 위 그림을 잘라 낸 것 (205~781행). 소년의 앞발과 빗자루 끝이 잘림 | 맞는 컷 없음 |
| `Cuts_Prompt.txt` | | | 위 세 번의 호출 기록 (문구 전문, 결과 관찰) | |

- 폴더는 `Chapter1` 하나뿐이다. 2장, 3장, 서장, 종장 그림은 없다.
- 파일 이름의 `1-1a`, `1-2a`는 그때의 임시 이름이다. 지금 대본은 컷을 "스테이지 + 번호"로만 센다.
- 임포트 설정: 기본 텍스처, 최대 2048, 밉맵 켜짐, 압축 보통. 안드로이드 전용 설정은 없다.

### 1-2. 생성 기록

세 장 모두 기록이 있다. 생성 날짜는 모두 2026-11-15다.

| 그림 | 모델 | 방식 | 참조 이미지 | 요청 크기 → 실제 | 시드 | 기록 파일 |
|---|---|---|---|---|---|---|
| `Cut_1-1a_A1` | gemini-3.0-pro | GenerateImage | 1장: `Protagonist_Concept_A1_Front.png`, 강도 0.25 | 1024×576 → 1024×1024 (16:9 요청이 무시됨) | 무작위(-1) | `GeneratedAssets/7912302d…/01a1dbd2-….png.json` |
| `Cut_1-1a_B1` | gemini-3.0-pro | GenerateImage | 같은 1장, 강도 0.25 | 1024×1024 | 무작위(-1) | `GeneratedAssets/31e7baf8…/01a1dbdd-….png.json` |
| `Cut_1-2a_B1` | gemini-3.0-pro | GenerateImage | 같은 1장, 강도 0.25 | 1024×1024 | 무작위(-1) | `GeneratedAssets/d0305bf1…/01a1dbe6-….png.json` |

- 부정 문구는 없다. 그때 쓴 도구에 그 입력이 없었다.
- `_169` 두 장은 생성 기록이 없다. 로컬에서 잘라 만든 것이고 `Cuts_Prompt.txt`에만 적혀 있다.
- 문구 전문은 부록 A-23 ~ A-25에 있다.

### 1-3. 공통으로 쓴 화풍 지시 (화풍 B, 두 장에 같은 문장)

| 구분 | 문구 |
|---|---|
| 인물 고정 | "Use the reference only for who the boy is: thin teenage boy, messy black hair with a short ponytail low at the back, jade-green headband, gray-brown patched jacket and trousers, barefoot. Do not copy its 3D rendering." |
| 화풍 | "Draw a simple casual 2D illustration, not 3D, not photoreal: loose ink-wash and watercolor storybook style with visible brush strokes and simple shapes, flat muted colors." |
| 색 | "Palette: pale gray, faded ochre and blue-gray only, with the jade-green headband as the only saturated color." |
| 얼굴 | "Simple face(s) with few lines." |
| 글자 | "No text." |
| 화면 채우기 (1-2a에만) | "The illustration fills the entire canvas edge to edge: no border, no frame, no paper margin, no text." |

기록에 남은 결과와 교훈:
- 화면 채우기 문장이 없던 `1-1a_B1`은 테두리가 있는 가로 띠 그림이 나왔다. 문장을 넣은 `1-2a_B1`은 화면을 가득 채웠다.
- 옷은 회갈색을 요청했지만 두 장 모두 회색으로 나왔다.
- `1-2a_B1`에서는 꼬리머리가 보이지 않는다(짧고 뾰족한 머리). 인물 일관성이 한 번에 지켜지지 않았다.
- `1-2a_B1`의 주인은 소년이 아니라 가게 안쪽을 향해 빗자루를 든 것처럼 보인다.
- "한지"라는 지시는 어디에도 쓰지 않았다. 쓴 낱말은 ink-wash, watercolor, storybook, brush strokes다.
- 화풍 A와 B 중 어느 쪽으로 정했는지는 기록에 없다. 카탈로그에 등록된 것은 B 두 장이다.

---

## 2. 컷이 화면에 나오는 구조

### 2-1. 아트 카탈로그

- 형식: `Assets/Game.Client/Story/StoryArtCatalog.cs`. ScriptableObject이고 항목은 `key`(문자열)와 `image`(Texture2D)의 목록이다. `Find(key)`가 그림을 돌려주고, 키가 비었거나 없으면 null이다.
- 데이터: `Assets/Game.Client/Story/Data/StoryArtCatalog.asset`. 항목은 두 개다.

| key | image |
|---|---|
| `Cut_1-1a_B1` | `Assets/StoryArt/Chapter1/Cut_1-1a_B1.png` |
| `Cut_1-2a_B1` | `Assets/StoryArt/Chapter1/Cut_1-2a_B1.png` |

### 2-2. 스토리 재생기와 연결되지 않은 이유

1. **카탈로그를 참조하는 곳이 없다.** `StoryArtCatalog`라는 이름은 자기 파일에만 나온다. 씬의 어떤 컴포넌트도 이 에셋을 가리키지 않는다.
2. **스토리 데이터에 그림 키가 없다.** `StoryStage.cuts`는 묘사 문장의 배열(`string[]`)이고, 각 지문·대사는 `cut`(배열 번호)만 가진다. 카탈로그의 주석은 `StoryCut.image`를 말하지만 그런 필드는 없다.
3. **재생기가 그림을 넣지 않는다.** `StoryStagePlayer.ShowArt`는 항상 `artImage.texture = null`, `artImage.enabled = false`로 두고 회색 배경과 글만 띄운다.
4. **키 규칙이 맞지 않는다.** 카탈로그 키는 옛 임시 이름(`Cut_1-1a_B1`)이고, 지금 데이터로 만들 수 있는 키는 "스테이지 ID + 컷 번호"(예: `1-1/1`)뿐이다.

커밋으로 보면 카탈로그와 시험 그림은 2026-11-18(`71d9cc6`, `7609bb4`)에 들어왔고, 재생기는 2026-11-25(`a398cd7`)에 새 대본에 맞춰 다시 만들어졌다. 그때 그림 연결은 넣지 않았다.

### 2-3. 컷 화면의 크기와 비율

씬 `StrokeCanvas/Screens/StoryScreen/StagePanel/CutView`를 읽은 값이다. 캔버스 기준 해상도는 1080×1920이고 가로에 맞춘다(match 0).

| 요소 | 값 |
|---|---|
| `ArtBackground` (그림 자리) | 위쪽에 붙고 가로를 꽉 채움. 1080×1080, 정사각형 |
| `ArtImage` (RawImage) | 그림 자리를 꽉 채움. `AspectRatioFitter` 없음, uvRect 전체 |
| `Caption` | 그림 자리 안쪽 (좌우 40, 위아래 32 여백) |
| 화자·대사 | 그림 자리 아래 `Say` 영역 |

- 가로에 맞추는 캔버스라서 그림 자리는 어느 휴대폰에서나 "화면 가로 × 화면 가로"의 정사각형이다. 1080 폭 기기에서 1080×1080 픽셀이다.
- 비율 보정이 없으므로 정사각형이 아닌 그림은 늘어난다. `_169` 두 장은 지금 구조에 맞지 않는다.
- 필요한 그림 규격: 1:1. 지금 시험 그림의 1024×1024는 1080 폭 기기에서 거의 1배다. 1440 폭 기기까지 보면 원본은 2048×2048로 두고 임포트에서 줄이는 편이 안전하다.

### 2-4. 자리 표시가 나오는 조건

지금은 **모든 컷이 언제나** 자리 표시다. 조건문이 없다.

| 경우 | 화면 |
|---|---|
| 지문·대사 | 회색(0.78) 배경에 "일러스트 자리 n/전체"와 그 컷의 묘사 문장 |
| 컷 묘사가 "암전" 한 낱말 (E-2의 1번) | 어두운 배경에 "암전" |
| 대본의 `[암전 …]` 지시 | 어두운 배경에 "암전"과 뒤따르는 설명 |

### 2-5. 필요한 컷 전체 목록

`Docs/Art/CutList.md`에 74장을 표로 정리했다. 대본의 `컷:` 줄과 스토리 데이터의 `cuts`가 74장 모두 같은 문장이다.

- 스테이지 25개 가운데 24개가 3장, 1-2만 2장이다. 합계 74장.
- E-2의 1번은 "암전"이라 그림이 필요 없다. **그려야 할 컷은 73장**이다.
- 종장 셋은 한 번의 진행에서 하나만 보인다. 한 번 깨는 데 보이는 컷은 68장(E-2 길은 67장)이다.

### 2-6. 새로 그려야 할 그림 수 추정

**같은 묘사가 두 번 나오는 컷은 없다.** 그래서 그대로 다시 쓸 수 있는 그림은 0장이고, 최소 73장을 새로 그려야 한다. 묶음은 "한 번 정해 두면 여러 컷에 쓰는 기준 그림"을 세는 데 쓴다. 분류는 컷 묘사 문장만 보고 한 것이라 추정이다.

**그림 종류별**

| 종류 | 장수 | 뜻 |
|---|---|---|
| 인물 | 44 | 얼굴이나 전신이 나온다. 인물 일관성이 필요하다 |
| 부분 | 11 | 손·발·등·눈처럼 몸 일부만. 옷과 소품 색만 맞으면 된다 |
| 소품 | 14 | 사람이 없다 (갈라진 장작, 가면, 봉서, 댕기 등) |
| 풍경 | 4 | 사람이 없다 (초가, 골짜기, 연무장, 돌계단) |
| 암전 | 1 | 그림 없음 |

인물 일관성 걱정 없이 그릴 수 있는 것이 18장(소품 14 + 풍경 4)이다.

**인물별 (컷 묘사에 나오는 횟수)**

| 인물 | 컷 수 | 기준 그림(컨셉) |
|---|---|---|
| 주인공(꼬리) | 26 (+ 서장의 여섯 살 아이 1) | 있음: 1장 외형만. 2장 지급복(검은 옷), 서장의 아이 모습은 없음 |
| 노팔 | 10 | 있음 (`Beggar_Concept_A1`) |
| 칠호 | 7 | 없음 |
| 설아 | 6 | 없음 |
| 묵야 / 허 의원 | 5 | 없음 |
| 육소 | 3 | 없음 (적 모델 매화검수 컨셉은 있지만 다른 인물) |
| 철면 교두 | 3 | 없음 |
| 마충 | 2 | 없음 (낭인 컨셉은 있지만 외눈 두목은 아님) |
| 흑의인, 매화검수 무리, 졸개, 왕가 주인 | 각 1~2 | 흑의검객·매화검수 컨셉을 참조로 쓸 수 있음 |

새로 필요한 인물 기준 그림은 **7~8장**이다: 주인공 2장 외형, 여섯 살 아이, 칠호, 설아, 묵야, 육소, 철면 교두, 마충.

**장소별**

| 묶음 | 장소 | 컷 수 | 스테이지 |
|---|---|---|---|
| A | 설야의 초가 | 3 | 0-0 |
| B | 양양 다리 (밑, 위, 밤) | 15 | 1-1, 1-4, 1-5, 1-6, 1-7 |
| C | 왕가포자와 객점 뒤 장작더미 | 5 | 1-2, 1-3 |
| D | 야곡 골짜기 | 3 | 2-1 |
| E | 야곡 연무장 (밤, 낮, 눈) | 12 | 2-2, 2-5, 2-6, 2-7 |
| F | 야곡 숙소 | 3 | 2-3 |
| G | 지하 뇌옥 | 3 | 2-4 |
| H | 화산 돌계단 | 3 | 3-1 |
| I | 산 중턱 너른 바위 | 3 | 3-2 |
| J | 솔숲 | 3 | 3-3 |
| K | 뒤뜰 담과 문 | 약 10 | 3-4, 3-5, 3-6, E-2 일부 |
| L | 매화나무 밑 | 약 8 | 3-7, E-1 일부, E-3 일부 |
| M | 산문 | 약 3 | E-1, E-2, E-3의 마지막 컷 |

장소 기준 그림은 **13곳**이다. B, E, K, L 네 곳이 45장쯤으로 전체의 60%를 차지하므로, 이 네 곳의 배경을 먼저 정하면 일관성을 잡기 쉽다.

**정리:** 컷 73장 + 인물 기준 7~8장 + 장소 기준 13장(선택) = 80~95장. 지난 시험에서는 3번 호출해 그대로 쓸 만한 것이 1장이었으므로 호출 수는 이보다 훨씬 많이 잡아야 한다.

---

## 3. 캐릭터 컨셉과 기존 3D 모델

### 3-1. 컨셉 이미지 (`Assets/CharacterArt/Concept/`)

모두 1024×1024이고 모델은 gemini-3.0-pro다. 시드는 모두 무작위(-1)다. 문구 전문은 부록 A와 각 폴더의 `*_Concept_Prompt.txt`에 있다.

| 인물 | 파일 | 만든 방법 | 날짜 | 쓰임 |
|---|---|---|---|---|
| 주인공 | `Protagonist_Concept_A1.png` | 문구만으로 생성 (1번째) | 11-15 | 몸이 살짝 오른쪽을 봄 |
| 주인공 | `Protagonist_Concept_A2.png` | 같은 문구로 생성 (2번째) | 11-15 | A자 자세로 나옴. 안 씀 |
| 주인공 | `Protagonist_Concept_A1_Front.png` | A1을 편집 1회: 정면으로 돌림 | 11-15 | **컷 3장의 참조 이미지** |
| 노팔 | `Beggar_Concept_A1.png` | 문구만으로 생성 | 11-15 | 아직 안 씀 |
| 낭인 | `Ronin_Concept_A1.png`, `_A1_orig.png` | 문구만으로 생성 | 11-14 | 허리띠 매듭, 어두움 |
| 낭인 | `Ronin_Concept_A2.png` | A1을 편집 1회 (띠, 밑단, 밝기) | 11-14 | 승인본. 다른 두 적의 출발점 |
| 낭인 | `Ronin_Concept_A2_nobg.png` | 배경 제거 (photoroom) | 11-14 | **Ronin_V2 메시의 참조** |
| 흑의검객 | `BlackSwordsman_Concept_A1.png` | 문구만으로 생성 | 11-14 | 색이 지시와 달라 버림 |
| 흑의검객 | `…_B1_orig.png` → `…_B1.png` | 낭인 A2 복사 뒤 편집 2회 (옷 색, 얼굴) | 11-14 | 승인본 |
| 흑의검객 | `…_B1_nobg.png` | 배경 제거 | 11-14 | **BlackSwordsman_V2 메시의 참조** |
| 매화검수 | `PlumSwordsman_Concept_A1.png` | 문구만으로 생성 | 11-14 | 2D 그림으로 나와 버림 |
| 매화검수 | `…_B1_orig.png` → `…_B1_clothes.png` → `…_B1.png` | 낭인 A2 복사 뒤 편집 3회 (옷 색, 매화 문양, 얼굴) | 11-14 | 승인본 |
| 매화검수 | `…_B1_nobg.png` | 배경 제거 | 11-14 | **PlumSwordsman_V2 메시의 참조** |
| 비교 | `Compare_3.png`, `Compare_3_old.png` | 나란히 붙인 그림 | | 생성 기록 없음 |

질문에 대한 답:
- **주인공 컨셉이 있는가:** 있다. 1장 외형(누더기, 청록 머리띠, 맨발) 한 벌이고, 정면 T자 자세 한 장(`A1_Front`)이 3D 생성용으로 준비돼 있다. 옆모습·뒷모습은 없다.
- **장별 외형(1~3장) 컨셉이 있는가:** 없다. 2장(검은 지급복), 3장 외형의 그림은 없다. 지금 게임의 장별 외형은 색 세 가지뿐이다(3-3 참고).
- 주인공 컨셉의 알려진 차이: 머리띠 채도가 요청보다 낮고(채도 0.42), 끝이 한 가닥 늘어져 있다. 정면으로 돌린 뒤에는 꼬리머리가 앞에서 보이지 않는다. 낭인보다 만화풍이다(매끈한 피부, 큰 눈). 바닥에 옅은 그림자가 있고, 배경 제거본은 아직 없다.

컨셉 문구에서 되풀이해 쓴 문장(적 3종과 주인공에 공통):
- 자세: "Full-body front view, exact symmetrical T-pose, arms horizontal, legs straight, feet shoulder-width apart, hands in loose fists, palms down."
- 배경과 조명: "Plain light gray background, entire body visible, no props, no weapon, no text. … matte cloth, shadowless even front lighting."
- 화풍: "Stylized semi-realistic game character"
- 옷: 몸에 붙는 옷, 밑단은 엉덩이뼈까지, 늘어지는 것 없음 (띠 끝, 끈, 긴 소매 금지)
- 일부러 뺀 낱말: low-poly, faceted, flat-shaded, simplified face, mitten, fingers together, dramatic lighting, dusty/muted palette, tightly tied

### 3-2. 적 모델 3종이 만들어진 절차

지금 쓰는 것은 V2 세 벌이다(`Ronin_V2`, `BlackSwordsman_V2`, `PlumSwordsman_V2`). 세 벌 모두 2026-11-14 하루에 같은 순서로 만들었다.

| 단계 | 도구 | 내용 |
|---|---|---|
| 1. 컨셉 | GenerateImage / EditImageWithPrompt (gemini-3.0-pro) | 낭인은 생성 1 + 편집 1. 나머지 둘은 낭인 승인본을 복사해 옷 색과 얼굴만 편집 |
| 2. 배경 제거 | RemoveImageBackground (photoroom) | `_nobg.png`. 한 덩어리인지, 주먹 구멍과 상투가 남았는지 확인 |
| 3. 메시 | GenerateMesh, **`model3d-tripo3-1`** 기본값, FBX | 참조 = `_nobg.png`, 문구 "matte cloth, no specular highlights, flat even albedo colors", 면 수 제한 없음(faceLimit -1) |
| 4. 리깅 | RigMesh, **`model3d-tripo-rigging-v1`** | 뼈 41개. 손가락 뼈 없음 |
| 5. 후처리 | `Assets/Editor/CharacterPipeline/` (프로젝트 자체 도구) | 아래 표 |

**후처리 도구가 하는 일** (메뉴 Tools/Character Pipeline, 캐릭터마다 `*_Pipeline.asset` 설정 하나)

| 순서 | 파일 | 하는 일 |
|---|---|---|
| 1 | `HumanoidSetup` | 리깅된 FBX를 Humanoid로 임포트하고 자동 매핑을 .meta에 고정 |
| 2 | `TPoseSolver` | 아바타의 기준 뼈대를 정확한 T자로 고침 (골반 수평, 척추 수직, 팔 ±X) |
| 6 | `HemWeights` | UV 이음매에서 갈라진 정점의 가중치를 하나로 맞춤(이음매 용접). 옷 밑단 가중치를 골반으로 옮기는 기능도 있음 |
| 7 | `MaterialStandard` | 무광 재질(Smoothness 0.15), 색 보정한 텍스처 사본, UV 섬 바깥으로 색 번짐 채우기, 1024/ASTC 설정 |
| 4·5·8·9 | `BattlePrefab`, `SwordSocket` | `*_Fist.prefab` 생성: 목표 키 1.744m로 배율, 원점을 발바닥으로, 오른 주먹 구멍을 재서 `SwordSocket` 배치, Idle에서 발이 땅에 닿는 높이 측정 |
| 10 | `CharacterInspector` | 검수 보고서와 캡처 (`Logs/CharacterPipeline/<이름>/`) |

**결과 수치** (에디터에서 읽은 값)

| | 낭인 V2 | 흑의검객 V2 | 매화검수 V2 |
|---|---|---|---|
| 삼각형 / 정점 | 9,842 / 6,108 | 9,518 / 5,871 | 9,438 / 5,872 |
| 메시·재질 수 | 1 / 1 | 1 / 1 | 1 / 1 |
| 뼈 (스킨 / Humanoid 매핑) | 41 / 22 | 41 / 22 | 41 / 22 |
| 뼈 이름 | Tripo식: `Hip`, `Waist`, `Spine01`, `Spine02`, `NeckTwist01`, `Head`, `L_Clavicle`, `L_Upperarm`, `L_Forearm`, `L_Hand`, `L_Thigh`, `L_Calf`, `L_Foot`, `L_ToeBase` | 같음 | 같음 |
| 원본 텍스처 | 색 2048 + 노멀 2048 | 같음 | 같음 |
| 게임에서 쓰는 텍스처 | 색 1024 (ASTC 6×6) + 노멀 1024 (ASTC 4×4) | 같음 | 같음 |
| 원본 키 → 배율 | 1.00m → ×1.71 | 1.00m → ×1.73 | 1.00m → ×1.72 |
| Idle 높이 보정 | 2.9cm | 2.4cm | 2.3cm |
| 이음매 용접 | 켬 | 켬 (624곳) | 켬 (658곳) |
| 밑단 가중치 이동 | 끔 | 끔 | 끔 |
| 허리띠 다시 칠하기 / 바지 밝게 | 켬 / 켬 | 끔 / 끔 | 끔 / 끔 |

- **뼈대는 Mixamo가 아니다.** Tripo 자동 리깅이고, Unity의 Humanoid로 매핑해서 주인공과 같은 동작 클립을 쓴다.
- 손가락 뼈가 없어서 주먹을 쥔 채로 모델링돼 있다. 칼은 주먹 구멍에 맞춘 `SwordSocket`에 붙는다.

**동작을 입힌 방법**
- 전용 동작은 따로 만들지 않았다. `*_Fist.prefab`의 Animator에 주인공과 같은 `CharacterAnimator.controller`를 넣고 Humanoid 리타게팅으로 재생한다.
- 적마다 `EnemyFootFix/<이름>/<이름>_Animator.overrideController`가 있어 다섯 상태만 바꿔 끼운다: `Idle`, `Guard`(발 보정본), `Battle_Ready`, `Hit_Light`, `Hit_Heavy`(모델별로 구운 피격 동작).
- 연결: `CharacterB`의 `CharacterModelSwitcher`에 프리팹·높이 보정·컨트롤러가 적 종류별로 들어 있고, `EnemyLooks.ByChapter`가 장마다 적을 고른다(1장 낭인, 2장 흑의검객, 3장 매화검수).

**그때 생긴 문제와 고친 내용**

| 문제 | 고친 내용 | 커밋 |
|---|---|---|
| 컨셉에서 띠 끝이 늘어지고 그림이 어두움 | 편집 1회로 띠를 납작하게, 옷을 밝게. 그 뒤 문구에서 "tightly tied"를 뺌 | `873c2b3` |
| 문구만으로 만든 흑의검객·매화검수 컨셉이 지시와 다름 (색, 2D 그림) | 승인된 낭인 그림을 복사해 옷 색과 얼굴만 편집하는 방식으로 바꿈 | `c36ba12` |
| 자동 리깅이 UV 이음매의 정점마다 다른 가중치를 줘서 굽힐 때 피부가 갈라짐 | 같은 위치의 정점 가중치를 평균으로 통일 | `873c2b3`, `5df5fa1` |
| 밑단 가중치를 옮겼더니 내려베기·찌르기에서 띠 아래가 찢어짐 | 낭인 V2에서 밑단 이동을 끄고 이음매 용접만 남김 | `5df5fa1` |
| 리깅 결과의 기준 자세가 정확한 T자가 아님 | 아바타 기준 뼈대를 T자로 다시 씀 | `2593d6e` |
| 재질이 번들거리고 텍스처가 어두움 | 무광 재질, 밝기 보정한 텍스처 사본, 1024/ASTC | `4cc63d7` |
| 1024로 줄이면 UV 섬 사이 빈 곳이 밝은 줄로 번짐 | 섬 바깥으로 색을 넓혀 채움 | `873c2b3` |
| 리타게팅한 모델의 발이 Idle에서 몇 cm 땅에 묻힘 | 적 종류마다 높이 보정값(2.3~2.9cm) | `4cc63d7` |
| Idle·Guard에서 한쪽 발이 뜸 (발 높이 수정) | 다리 IK로 두 발바닥이 닿게 구운 `Idle.anim`, `Guard.anim`을 적마다 만들고 override 컨트롤러로 끼움 | `e5fa0e6` (11-20) |
| 맞는 쪽이 헛스윙을 함 | 모델별 대기 자세와 피격 클립을 `HitReactionBaker`로 구움 | `3693289` (11-21) |

**옛 모델 (V1, 지금은 안 씀)**: 2026-10-19에 `model3d-tripo-p2`로 만든 `Ronin`, `BlackSwordsman`. 컨셉을 "저폴리 3D 렌더"로 다시 그리게 한 뒤 메시를 만들었다. 프리팹은 남아 있고 Unused 표시가 돼 있다.

### 3-3. 지금 주인공 모델

| 항목 | 값 |
|---|---|
| 파일 | `Assets/CharacterArt/Character_TPose.fbx` (2026-10-01 커밋, 1.9MB) |
| 출처 | Mixamo 기본 인형 (메시 이름 `Alpha_Surface`, `Alpha_Joints`, 뼈 이름 `mixamorig:*`). 내려받은 기록은 저장소에 없음 |
| 뼈대 | Mixamo. 스킨 뼈 52개, 손가락 포함. Humanoid 매핑 52개, 아바타 `Character_TPoseAvatar` (이 파일에서 생성) |
| 삼각형 | **55,320** (몸 34,480 + 관절 20,840), 정점 35,387 |
| 메시·재질 | 스킨 메시 2개, 재질 2개 (`Alpha_Body_MAT`, `Alpha_Joints_MAT`), **텍스처 없음** |
| 키 | 메시 높이 약 1.80m, 배율 1, 원점은 발 |

**쓰는 동작 클립** (모두 Humanoid 클립이다)

| 쓰임 | 클립 | 출처 |
|---|---|---|
| 대기 | `Idle.fbx` (2.00초, 반복) | Mixamo FBX. 아바타는 `Character_TPose.fbx`에서 복사 |
| 전투: 방어 자세 | `Guard.fbx` (0.50초) | Mixamo FBX, 같은 방식 |
| 전투: 옛 베기 | `Slash.fbx` (1.27초) | Mixamo FBX. 컨트롤러에 상태는 남아 있음 |
| 전투: 찌르기 | `Combat/Combat_Thrust.anim` (1.00초) | Unity AI 동작 생성(`uthana-text-to-motion-3`) 4초 원본에서 잘라 냄 |
| 전투: 좌→우, 우→좌 베기 | `Combat/Combat_SlashLR.anim`, `Combat_SlashRL.anim` | AI 대각 베기 원본에서 잘라 냄 |
| 전투: 내려베기 | `Combat/Combat_SlashDown.anim` | AI `VerticalSlash2B`에서 잘라 냄 |
| 전투: 반격 | `Combat/Combat_Counter.anim` | AI 원본에서 잘라 냄 |
| 전투: 맞을 때 | `HitReactions/Player/Battle_Ready.anim`, `Hit_Light.anim`, `Hit_Heavy.anim` | `HitReactionBaker`가 주인공 모델의 Guard 자세에서 구움 |
| 단련: 내공 | `AI/Cultivation/MeditationIdle.anim` (4초, 반복) | AI 동작 생성 |
| 단련: 외공 1단 | `AI/Cultivation/PushUpsAI.anim` (8초) | AI 동작 생성 |
| 단련: 외공 2단 | `Cultivation/DummyStrikes.anim` (2.8초) | 손으로 키를 잡아 만듦 |
| 단련: 외공 3단 | `Cultivation/HandstandPushUps.anim` (4.9초) | 손으로 키를 잡아 만듦 |
| 걷기 (스토리 맵) | `Field/Walking.fbx` (1.40초, 반복) | Mixamo FBX. 아바타는 이 파일 자체에서 생성 |

- 전투 컨트롤러 `CharacterAnimator.controller`의 상태는 11개다: Idle, Slash, Guard, Combat_Thrust, Combat_SlashLR, Combat_SlashRL, Combat_SlashDown, Combat_Counter, Hit_Light, Hit_Heavy, Battle_Ready. 파라미터는 없고 코드가 상태 이름으로 재생한다.
- `Combat_SlashUp.anim`, `Thrust.fbx`, `Combat/Moving/*`, `Combat/_Unused/*`는 파일만 있고 컨트롤러 상태에는 없다.
- 로비·단련·스토리 맵은 컨트롤러 없이 클립을 직접 재생한다(PlayableGraph).

**장별 외형이 적용되는 방식: 색만 바꾼다**

`Assets/Game.Client/Character/Data/CharacterAppearances.asset` (세 줄 모두 같은 모델):

| 줄 | 입는 시점 | 이름 | 모델 | 색 |
|---|---|---|---|---|
| 0 | 처음부터 | 1장 길바닥 | `Character_TPose.fbx` | #9E7A57 (갈색) |
| 1 | 2장 첫 스테이지부터 | 2장 암살단 | `Character_TPose.fbx` | #333345 (검푸른색) |
| 2 | 3장 첫 스테이지부터 | 3장 화산 | `Character_TPose.fbx` | #E6DBD1 (미색) |

- 색은 재질 에셋을 건드리지 않고 `MaterialPropertyBlock`으로 기본색에 입힌다. 어두운 재질(관절)은 밝기 비율만큼 더 어둡게 남는다 (`CharacterInfoStage.ApplyTint`, `FieldFigure.Tint`).
- 표는 줄마다 프리팹을 따로 가질 수 있게 돼 있다. 지금은 세 줄이 같은 모델을 가리킬 뿐이다.
- **전투 화면의 주인공은 이 표를 쓰지 않는다.** 씬에 박아 둔 `CharacterA`(같은 FBX의 인스턴스)가 색 변경 없이 그대로 나온다. 표를 쓰는 곳은 로비, 단련(캐릭터 정보), 스토리 맵 셋이다.

---

## 4. 새 주인공 모델이 지켜야 할 조건

### 4-1. 기존 동작 클립을 그대로 쓰려면

| 조건 | 근거 |
|---|---|
| **Humanoid 아바타가 유효해야 한다** | 쓰는 클립 전부가 Humanoid(근육) 클립이다. Generic 리그로는 재생되지 않는다 |
| 뼈 이름은 무엇이든 된다 | 코드는 뼈를 이름이 아니라 Humanoid 자리로 찾는다(`GetBoneTransform`). `mixamorig` 이름에 기대는 코드는 없다. Tripo 뼈대인 적 3종이 같은 클립을 쓰고 있다 |
| 필수 뼈에 더해 발가락 뼈가 있으면 좋다 | 코드가 찾는 자리: Hips, Head, RightHand, LeftFoot, RightFoot, LeftToes, RightToes. 발가락이 없으면 스토리 맵의 발 놓기가 기본 길이(12cm)로 대신한다 |
| 기준 자세는 정확한 T자, 정면은 +Z, 원점은 발바닥 | 외형 표의 설명("Humanoid model in its bind T-pose, root at the feet, facing +Z")과 칼 붙이는 규칙이 이 자세를 전제로 한다. 자동 리깅 결과는 `TPoseSolver`로 고칠 수 있다 |
| 키는 지금과 비슷하게: 1.74~1.80m | 주인공 메시는 약 1.80m, 적은 1.744m에 맞춰져 있다. 전투 간격, 카메라, 체력 막대 위치가 이 키를 기준으로 잡혀 있다 |
| 팔다리 비율은 어른 몸에 가깝게 | 동작은 리타게팅되지만 칼끝 궤적과 발 위치는 팔다리 길이를 따른다. 컨셉의 16세 소년 비율(팔 길이/키 0.80)은 지금 인형과 다르므로 칼끝 높이, 두 사람 사이 거리, 단련의 목각인형 타격 위치를 다시 봐야 한다 |
| 오른손은 칼을 쥔 주먹, 손바닥 아래 | 손가락 뼈가 없는 리그면 주먹을 쥔 채로 만들어야 한다(적 3종과 같은 방식). 주먹 구멍이 있으면 `SwordSocket`을 자동으로 잴 수 있다. 손가락 뼈가 있으면 클립의 손가락 값이 그대로 적용된다 |
| 늘어지는 옷과 머리띠 끝은 피한다 | 옷 밑단과 띠가 다리 뼈에 붙어 찢어진 일이 있다(3-2). 컨셉의 머리띠 끝 한 가닥과 꼬리머리는 뼈가 없으면 굳은 채로 움직인다 |
| 메시 1개, 재질 1개 | 적 3종과 같은 구성. 후처리 도구(이음매 용접, 재질 표준화)가 이 구성을 전제로 한다 |

**새 모델에 맞춰 다시 만들어야 하는 것** (클립은 그대로 쓰되 모델에 맞춰 구운 것들)
- `HitReactions/Player/*` 3개: 주인공 모델의 Guard 자세에서 구운 것이다. `HitReactionBaker`로 다시 굽는다.
- Idle·Guard의 발 높이: 리타게팅하면 발이 몇 cm 뜨거나 묻힌다. 적처럼 높이 보정값이나 발 보정 클립이 필요할 수 있다. 지금 주인공의 Guard는 끝에서 17cm 떠 있는 것을 피격 클립이 보정하고 있다.
- 걷기 속도: 보폭 계산은 `humanScale`을 읽어 자동으로 맞춘다. 0.91이라는 계수는 지금 인형에서 잰 값이라 발 미끄러짐을 다시 확인해야 한다.

**지워지면 안 되는 것:** `Idle.fbx`, `Guard.fbx`, `Slash.fbx`, `Thrust.fbx`는 아바타를 `Character_TPose.fbx`에서 복사해 온다. 주인공 모델을 바꿔도 `Character_TPose.fbx`는 클립의 기준으로 프로젝트에 남아 있어야 한다.

**Meshy 쪽은 확인하지 못했다.** 저장소에 Meshy 기록이 없어서, Meshy 자동 리깅의 뼈 개수와 이름, 손가락 뼈 유무, 기준 자세, 면 수 지정 방법은 이 조사로 알 수 없다. 생성 전에 Meshy 문서로 확인해야 한다. 어느 쪽이든 Unity에서 Humanoid로 매핑되기만 하면 위 조건은 같다.

### 4-2. 삼각형 수와 텍스처 크기 권장

지금 편집 상태의 씬에는 인형 두 벌(각 55,320)이 있다. 전투에서는 상대가 적 모델로 바뀌므로 주인공 55,320 + 적 약 9,500 + 배경이고, 알려 주신 약 8만과 맞는다. **화면 삼각형의 약 70%가 주인공 한 명이다.**

| 항목 | 권장 | 이유 |
|---|---|---|
| 삼각형 | **10,000~15,000** (상한 20,000) | 적 3종이 9,400~9,800이다. 주인공은 로비와 단련에서 크게 보이므로 조금 더 준다. 15,000이면 전투 화면이 약 8만에서 약 4만으로 준다 |
| 메시·재질 | 1개 / 1개 | 드로우 콜 2 → 1 |
| 텍스처 | 원본 2048, 게임에서는 **1024** (색 ASTC 6×6, 노멀 ASTC 4×4) | 적 3종과 같은 설정. 세로 1920 화면에서 전투 중 인물 키는 수백 픽셀이다. 로비에서 거칠어 보이면 주인공만 색 텍스처를 2048로 올린다 |
| 뼈 | 60개 이하, 정점당 가중치 4개 | 지금 52개, 적 41개 |
| 장별 외형 | 모델 1개 + 색 텍스처 3장, 또는 모델 3개 | 3장을 다 써도 1024 ASTC 텍스처는 한 장에 1MB 안팎이다 |

### 4-3. 모델을 바꿀 때 손봐야 할 곳

| 곳 | 무엇을 | 종류 |
|---|---|---|
| `CharacterAppearances.asset` | 세 줄의 `prefab`을 새 모델로. `tint`는 흰색으로 (지금 색을 그대로 두면 텍스처 위에 갈색·검푸른색이 곱해진다) | 데이터 |
| `CharacterInfoStage.ApplyTint`, `FieldFigure.Tint` | 텍스처가 있는 모델에서 색 입히기를 계속 쓸지 결정. 장별로 다른 텍스처를 쓰려면 표에 재질이나 텍스처 칸이 필요하다 | 코드 |
| 씬 `CharacterA` (전투의 주인공) | 씬에 박힌 `Character_TPose` 인스턴스다. 그 오른손 뼈 밑에 `TempSword`와 `SwordTip`(궤적)이 직접 달려 있고 `WorldHpBar`도 붙어 있다. 모델을 바꾸면 이것들을 옮겨야 한다. 전투에서 장별 외형을 보이려면 외형 표를 읽는 코드도 새로 필요하다 | **씬 수정** (확인 필요) |
| 씬 `CharacterB`의 기본 모델 | 같은 인형이 박혀 있고, 비무의 상대(`EnemyLooks.Sparring = Default`)로 그대로 나온다. 비무 상대를 무엇으로 보일지 정해야 한다 | 씬 + 기획 |
| `CharacterModelSwitcher` | 칼 붙이는 규칙의 상수(오른쪽 0.0767m, 앞 0.4m)가 지금 인형 기준이다. 새 모델에 `SwordSocket`을 넣으면 그쪽을 쓴다 | 확인 |
| 로비 (`LobbyScreenController`) | 외형 표 + `Idle` 클립. 카메라 구도와 발 위치 확인 | 확인 |
| 단련 (`CharacterInfoScreenController`, `CharacterInfoStage`) | 외형 표 + 가부좌, 팔굽혀펴기, 목각인형 치기, 물구나무. 손이 바닥과 목각인형에 닿는 위치는 팔 길이에 따라 달라진다 | 확인, 조정 가능성 큼 |
| 스토리 맵 (`StoryFieldController`, `FieldFigure`, `FieldFootPlacement`) | 외형 표 + `Idle`, `Walking`. 보폭 계수 0.91, 계단에서 발 놓기, 머리 위 표시 위치 | 확인 |
| 전투 피격 클립 | `HitReactionBaker` 다시 실행 (씬의 `CharacterA`를 읽는다) | 에디터 도구 |
| `CharacterInspector.ReferenceModel` | 적 모델 검수 보고서가 `Character_TPose.fbx`와 비율을 비교한다. 기준을 새 모델로 바꿀지 결정 | 에디터 도구 |
| `CharacterPipelineConfig` | 새 주인공용 설정 에셋 하나 (목표 키, 띠·바지 보정 끔) | 데이터 |
| `Cultivation/CultivationScreenController`, `CultivationStage` | 옛 단련 화면 코드. 씬에서 쓰는 곳은 보이지 않지만 `characterPrefab` 칸이 있다 | 확인 |
| 테스트 | `CharacterAppearanceTests`, `EnemyLookTests`, `StoryMappingTests` | 확인 |

---

## 5. 찾지 못한 기록

| 무엇 | 상태 |
|---|---|
| Meshy로 만든 것 | 저장소에 전혀 없음 |
| `Character_TPose.fbx`, `Idle/Guard/Slash/Thrust.fbx`, `Walking.fbx`의 출처 | 이름과 구조로 Mixamo임을 알 수 있을 뿐, 어느 캐릭터·어느 동작을 받았는지 기록 없음 |
| 16:9로 자른 컷 2장의 생성 기록 | 없음. `Cuts_Prompt.txt`에 자른 행 번호만 있음 |
| 실제로 쓰인 시드 | 모든 이미지가 무작위(-1)로 기록돼 있어 다시 만들 수 없음 |
| 컷 화풍을 A와 B 중 무엇으로 정했는지 | 기록 없음 |
| 주인공 2장·3장 외형 컨셉, 서장의 아이 모습 | 없음 |
| 묵야, 칠호, 설아, 육소, 철면 교두, 마충, 아버지의 컨셉 | 없음 |
| 주인공 컨셉의 배경 제거본, 옆·뒤 모습 | 없음 |
| 낭인 문구가 말하는 "stage-0 survey의 common generation block" | 그 조사 문서는 저장소에 없음 |
| 캐릭터 후처리 검수 보고서 | 설정 에셋의 `lastReport`가 비어 있음. 캡처는 `Logs/CharacterPipeline/`에 있지만 git에서 제외된 폴더라 이 PC에만 있음 |
| V2 리깅 전 원본 | `*_V2_PreRig~/` 폴더로 이 PC에만 있음 (git 미추적) |
| `Compare_3.png`를 만든 방법 | 기록 없음 |
| 컷의 "한지" 지시 | 쓴 적 없음 |

---

## 부록 A. 이미지 생성 문구 전문 (`GeneratedAssets` 기록, 시간순)

참조 이미지가 1인 것은 편집이거나 참조를 준 생성이다. 기록의 방식 칸은 편집도 `Generation`으로 적힌다.

### A-1. BlackSwordsman_Front.png (2026-10-19 08:09)
- 자산: `Assets/CharacterArt/Generated/BlackSwordsman/BlackSwordsman_Front.png`
- 기록: `GeneratedAssets/0c251e1665b239540b7448f3b6606def/01a15146-b31e-7ec4-974f-80e30baec3b7.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body character concept art of a wuxia swordsman in black, front view, symmetrical T-pose with arms straight out horizontally, palms down, legs slightly apart, standing straight, facing camera directly. Slim athletic young man, black hair tied up in a topknot with a black cloth band. Wears a fitted black martial arts outfit (close-fitting jacket with cross-collar, black trousers tucked into black cloth boots), dark leather belt with simple silver buckle, black wrist guards. Clothing is tight to the body, no long robes, no loose sleeves, no cape, no flowing cloth. Empty hands, no sword, no weapons, no accessories hanging. Plain neutral light gray background, even studio lighting, no shadows on background. Stylized semi-realistic game character, clean readable silhouette, entire body visible from head to feet, suitable as reference for 3D model generation.

### A-2. BlackSwordsman_Front.png (2026-10-19 08:14)
- 자산: `Assets/CharacterArt/Generated/BlackSwordsman/BlackSwordsman_Front.png`
- 기록: `GeneratedAssets/0c251e1665b239540b7448f3b6606def/01a1514b-bf32-71d2-a5c5-fe38b909aba7.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Redraw this exact character as a stylized low-poly 3D game character render. Keep the same symmetrical T-pose, same front view, same proportions, same outfit design (black cross-collar martial arts jacket, dark leather belt with silver buckle, black wrist guards, black trousers, black cloth boots, topknot with black headband). Use simplified faceted geometry with clean flat planes, flat-shaded solid colors, minimal texture detail, slightly simplified stylized face, hands as simple mitten-like shapes with fingers together. Shorten the jacket hem to just below the belt line and remove the hanging belt tail. Plain neutral light gray background, even lighting, full body visible head to feet, no weapons.

### A-3. BlackSwordsman_Front.png (2026-10-19 08:15)
- 자산: `Assets/CharacterArt/Generated/BlackSwordsman/BlackSwordsman_Front.png`
- 기록: `GeneratedAssets/0c251e1665b239540b7448f3b6606def/01a1514c-4103-72fd-a9a3-21fcd0e26309.png.json`
- 모델: (기록 없음) / 방식: RemoveBackground / 기록된 크기: 0x0 / 참조 이미지 수: 0
- 문구: (없음: 배경 제거)

### A-4. Ronin_Front.png (2026-10-19 09:56)
- 자산: `Assets/CharacterArt/Generated/Ronin/Ronin_Front.png`
- 기록: `GeneratedAssets/162d0913605cd6745a5929177271e599/01a151a8-9b98-7148-9651-5a4a1519c42e.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body character concept art of a wandering ronin swordsman from an East Asian wuxia world, front view, symmetrical T-pose with arms straight out horizontally, palms down, fingers together, legs slightly apart, standing straight, facing the camera directly. Lean, battle-hardened man in his thirties: messy long black hair tied in a loose low ponytail with a few loose strands framing the face, light stubble, a thin scar across the left cheek, tired but sharp eyes. Outfit: weathered, faded indigo-gray cross-collar jacket ending at the hips with frayed, patched edges, sleeves ending at the forearm; forearms wrapped in worn off-white cloth bandages; a dark brown cloth sash tied at the waist with a rope cord; fitted dark charcoal trousers tapered and wrapped with cloth bindings from knee to ankle; simple straw-and-cloth sandals over dark socks. Clothing stays close to the body: no long robes, no loose flowing sleeves, no cape, no hat, nothing hanging below the hips. Empty hands, no sword, no weapons. Stylized semi-realistic game character, high detail, rich fabric texture, worn and dusty materials, muted earthy palette. Plain neutral light gray background, even studio lighting, entire body visible from head to feet, suitable as reference for 3D model generation.

### A-5. Ronin_Front.png (2026-10-19 09:56)
- 자산: `Assets/CharacterArt/Generated/Ronin/Ronin_Front.png`
- 기록: `GeneratedAssets/162d0913605cd6745a5929177271e599/01a151a9-5763-790a-a651-439ad250ef6f.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Re-render this exact same character as a high-quality stylized semi-realistic 3D game character render (like a modern action game character model), not a sketch. Keep the same design, pose, proportions and outfit: symmetrical T-pose facing the camera, messy black hair in a loose low ponytail, stubble, cheek scar, faded indigo-gray patched cross-collar jacket ending at the hips, bandage-wrapped forearms, brown cloth sash with rope tie, dark charcoal trousers, cloth leg wrappings, straw sandals. Remove ALL text, labels, annotation lines and the parchment paper. Remove the rope ends and bandage strips hanging down: the rope knot is short and tight to the sash, bandage ends tucked in. Fingers held together. Plain neutral light gray background, even studio lighting, soft realistic materials with fabric detail, entire body visible from head to feet, nothing else in the image.

### A-6. Ronin_Front.png (2026-10-19 09:57)
- 자산: `Assets/CharacterArt/Generated/Ronin/Ronin_Front.png`
- 기록: `GeneratedAssets/162d0913605cd6745a5929177271e599/01a151a9-d57c-73fb-9f83-b24b3da11db9.png.json`
- 모델: (기록 없음) / 방식: RemoveBackground / 기록된 크기: 0x0 / 참조 이미지 수: 0
- 문구: (없음: 배경 제거)

### A-7. Ronin_Concept_A1.png (2026-11-14 03:22)
- 자산: `Assets/CharacterArt/Concept/Ronin/Ronin_Concept_A1.png`
- 기록: `GeneratedAssets/8ea7409efc9c10a478d96bfe3a1316d2/01a1d625-3edb-79e5-ba0f-157e8683e37c.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body front view, exact symmetrical T-pose, arms perfectly horizontal, legs straight, feet parallel shoulder-width apart. Both hands closed into loose fists as if gripping a round sword handle, thumbs wrapped over the index fingers, palms facing down, hands proportional and not oversized. Hair neatly tied in a compact topknot, solid hair mass, no loose strands. Close-fitting clothing, nothing hanging (no sash tails, ropes, ribbons, capes, long sleeves). Mid-value base colors, no pure black. Clear, evenly lit face, eyes open and visible, no shadow on the face. Stylized semi-realistic game character, matte cloth, no specular highlights, no wet or glossy look, shadowless even front lighting, albedo-like colors. Plain light gray background, entire body visible, no props, no weapon. Character: a wandering masterless swordsman (rōnin-style martial arts drifter), weathered gaunt face with short stubble, plain worn wrap-style robe in faded earthy gray-brown, one saturated accent: a tightly tied rust-red waist band with no hanging ends.

### A-8. Ronin_Concept_A2.png (2026-11-14 03:47)
- 자산: `Assets/CharacterArt/Concept/Ronin/Ronin_Concept_A2.png`
- 기록: `GeneratedAssets/6cfd263a9ecdb2544abf206e27154d5a/01a1d63c-073a-7662-b6cf-3084cd2f78fe.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Keep the character, pose, T-pose, face, closed fists, topknot hair, robe design and the plain light gray background exactly as they are. Change only these: (1) the red waist band: make it a narrow flat band wrapped around the waist, ends tucked in flat, no knot, no tails, nothing hanging below the belt line; (2) if any robe panel or hem hangs below the hips, shorten the robe so its hem ends at the hips with no hanging lower panels; (3) lighten the robe to a light warm stone-gray and the trousers to a medium gray-brown, keep the hair very dark brown not black; (4) eyes clearly open and visible, not squinting. Keep flat even front lighting, matte cloth, no highlights.

### A-9. Ronin_Concept_A2_nobg.png (2026-11-14 03:59)
- 자산: `Assets/CharacterArt/Concept/Ronin/Ronin_Concept_A2_nobg.png`
- 기록: `GeneratedAssets/dfbb4bd7aa82e994e890abf0586ebf03/01a1d647-0c06-7be0-8538-38b60baffc77.png.json`
- 모델: (기록 없음) / 방식: RemoveBackground / 기록된 크기: 0x0 / 참조 이미지 수: 0
- 문구: (없음: 배경 제거)

### A-10. BlackSwordsman_Concept_A1.png (2026-11-14 17:22)
- 자산: `Assets/CharacterArt/Concept/BlackSwordsman/BlackSwordsman_Concept_A1.png`
- 기록: `GeneratedAssets/e5ccec306424d8d41a1f319e6c8da13c/01a1d926-2bb3-7074-bc14-0f23f8dbbfe7.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body front view of a single character, standing straight in a relaxed A-pose with both arms held slightly away from the body, legs straight, feet shoulder-width apart. Both hands closed into loose fists with palms facing down, hands proportional and not oversized, empty hands, no sword, no weapon, no props. Realistic adult human proportions: arms long enough that the fists reach mid-thigh, shoulders of normal width, not broad or bulky. Hair neatly tied in a compact topknot, solid hair mass, no loose strands. Close-fitting clothing: a short wrap-style jacket whose hem ends at the hip bone, trousers fully visible from the hips down, nothing hanging (no ropes, sash tails, ribbons, capes, long robes or long sleeves). Flat, shadowless, even front lighting, albedo-like colors, matte cloth, no specular highlights, no rim light, no smoke, no dust, no wind. Plain light gray background, entire body visible from head to feet. Stylized semi-realistic game character. Character: a skilled, composed swordsman dressed in black, a sharp, cold and calm face with eyes clearly open, upright posture with neat squared shoulders. Jacket and trousers in a soft charcoal gray, lighter than pure black, with visible fabric folds. Close-fitting black leather wrist guards at the sleeve ends. One accent color only: a flat golden-yellow sash wrapped around the waist, ends tucked in, no knot, no tails.

### A-11. PlumSwordsman_Concept_A1.png (2026-11-14 17:22)
- 자산: `Assets/CharacterArt/Concept/PlumSwordsman/PlumSwordsman_Concept_A1.png`
- 기록: `GeneratedAssets/0531c19d0a02cd24689c68cceccc37a4/01a1d926-e86a-7a8b-adbd-0a2729ab1696.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body front view of a single character, standing straight in a relaxed A-pose with both arms held slightly away from the body, legs straight, feet shoulder-width apart. Both hands closed into loose fists with palms facing down, hands proportional and not oversized, empty hands, no sword, no weapon, no props. Realistic adult human proportions: arms long enough that the fists reach mid-thigh, shoulders of normal width, not broad or bulky. Hair neatly tied in a compact topknot, solid hair mass, no loose strands. Close-fitting clothing: a short wrap-style jacket whose hem ends at the hip bone, trousers fully visible from the hips down, nothing hanging (no ropes, sash tails, ribbons, capes, long robes or long sleeves). Flat, shadowless, even front lighting, albedo-like colors, matte cloth, no specular highlights, no rim light, no smoke, no dust, no wind. Plain light gray background, entire body visible from head to feet. Stylized semi-realistic game character. Character: a dignified, disciplined young swordsman of a mountain plum-blossom sword sect, a calm and refined face with eyes clearly open. Short wrap jacket in bright ivory white with visible fabric folds. Trousers in deep navy blue, clearly much darker than the jacket. A narrow flat ivory sash around the waist, ends tucked in, no knot, no tails. A thin plain dark headband around the topknot with no hanging ends. One accent color only: a small pale plum-blossom pink flower embroidered on the left side of the chest, and no pink anywhere else.

### A-12. BlackSwordsman_Concept_B1.png (2026-11-14 19:26)
- 자산: `Assets/CharacterArt/Concept/BlackSwordsman/BlackSwordsman_Concept_B1.png`
- 기록: `GeneratedAssets/274462fb1f5784c48b4a88ce0c6da247/01a1d997-c282-7f67-87d0-a69c2d1b7dc0.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Recolor the clothing only: the jacket and the trousers become dark charcoal cloth (a dark grey with visible fabric texture, not pure black), and the waist sash becomes a flat gold-yellow band. Keep the face, hair, pose, outstretched arms, fists, body proportions, fabric texture, lighting and background exactly the same.

### A-13. PlumSwordsman_Concept_B1.png (2026-11-14 19:26)
- 자산: `Assets/CharacterArt/Concept/PlumSwordsman/PlumSwordsman_Concept_B1.png`
- 기록: `GeneratedAssets/e04003e8f64cf1c4f94eb31478072209/01a1d998-421b-7333-aa45-00b8413e75c2.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Recolor the clothing only: the jacket and the waist sash become ivory off-white cloth, and the trousers become deep navy blue. Keep the face, hair, pose, outstretched arms, fists, body proportions, fabric texture, lighting and background exactly the same.

### A-14. BlackSwordsman_Concept_B1.png (2026-11-14 19:27)
- 자산: `Assets/CharacterArt/Concept/BlackSwordsman/BlackSwordsman_Concept_B1.png`
- 기록: `GeneratedAssets/274462fb1f5784c48b4a88ce0c6da247/01a1d999-5de0-7928-baf2-b94b54e8b2d5.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Change the face to a younger, clean-shaven man with narrow sharp eyes and a cold, calm expression; keep the clothing exactly the same. Keep the hair, pose, outstretched arms, fists, body proportions, fabric texture, lighting and background exactly the same.

### A-15. PlumSwordsman_Concept_B1.png (2026-11-14 19:28)
- 자산: `Assets/CharacterArt/Concept/PlumSwordsman/PlumSwordsman_Concept_B1.png`
- 기록: `GeneratedAssets/e04003e8f64cf1c4f94eb31478072209/01a1d999-dfa4-7dea-8b53-0c5e8d35c5c8.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Add one small five-petal plum-blossom emblem, embroidered in soft pink, on the left chest of the jacket. Keep the face, hair, pose, outstretched arms, fists, body proportions, fabric texture, lighting and background exactly the same.

### A-16. PlumSwordsman_Concept_B1.png (2026-11-14 19:45)
- 자산: `Assets/CharacterArt/Concept/PlumSwordsman/PlumSwordsman_Concept_B1.png`
- 기록: `GeneratedAssets/e04003e8f64cf1c4f94eb31478072209/01a1d9a9-3ddc-7125-acca-6b0be5880da3.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Change the face to a calm, dignified man with greying temples and a short, neat, thin moustache and goatee; keep the clothing exactly the same. Keep the hair style, pose, outstretched arms, fists, body proportions, fabric texture, lighting and background exactly the same.

### A-17. BlackSwordsman_Concept_B1_nobg.png (2026-11-14 19:45)
- 자산: `Assets/CharacterArt/Concept/BlackSwordsman/BlackSwordsman_Concept_B1_nobg.png`
- 기록: `GeneratedAssets/3608e6a28a543ac4c98eb3ce73f3218f/01a1d9a9-94bc-7ec5-9cf4-0d5ea0fe2cd6.png.json`
- 모델: (기록 없음) / 방식: RemoveBackground / 기록된 크기: 0x0 / 참조 이미지 수: 0
- 문구: (없음: 배경 제거)

### A-18. PlumSwordsman_Concept_B1_nobg.png (2026-11-14 23:09)
- 자산: `Assets/CharacterArt/Concept/PlumSwordsman/PlumSwordsman_Concept_B1_nobg.png`
- 기록: `GeneratedAssets/a6f21007f220e38449a1ae205f6b684f/01a1da64-3306-76c9-9291-87fed71e1d12.png.json`
- 모델: (기록 없음) / 방식: RemoveBackground / 기록된 크기: 0x0 / 참조 이미지 수: 0
- 문구: (없음: 배경 제거)

### A-19. Protagonist_Concept_A1.png (2026-11-15 04:47)
- 자산: `Assets/CharacterArt/Concept/Protagonist/Protagonist_Concept_A1.png`
- 기록: `GeneratedAssets/7a2ecc3c8ab8912489d8a4a187b2df24/01a1db99-adef-7125-b676-65fa7d04d549.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body front view, exact symmetrical T-pose, arms horizontal, legs straight, feet shoulder-width apart, hands in loose fists, palms down. Plain light gray background, entire body visible, no props, no weapon, no text. Stylized semi-realistic game character, matte cloth, shadowless even front lighting. Character: a thin 16-year-old boy, slender youthful build with narrow shoulders, smooth beardless face, eyes clearly open. Worn gray-brown clothes with visible sewn patches on the sleeves and trouser knees: a short close-fitting jacket ending at the hips and close-fitting trousers, nothing hanging. Messy short ponytail at the back of the head, not a topknot. A bright saturated jade-green headband tied flat across the forehead, no hanging ends. Barefoot.

### A-20. Protagonist_Concept_A2.png (2026-11-15 04:48)
- 자산: `Assets/CharacterArt/Concept/Protagonist/Protagonist_Concept_A2.png`
- 기록: `GeneratedAssets/db3131742daa70b4f84766eeef197898/01a1db9a-482f-7cbf-9337-e52c191ecb8c.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body front view, exact symmetrical T-pose, arms horizontal, legs straight, feet shoulder-width apart, hands in loose fists, palms down. Plain light gray background, entire body visible, no props, no weapon, no text. Stylized semi-realistic game character, matte cloth, shadowless even front lighting. Character: a thin 16-year-old boy, slender youthful build with narrow shoulders, smooth beardless face, eyes clearly open. Worn gray-brown clothes with visible sewn patches on the sleeves and trouser knees: a short close-fitting jacket ending at the hips and close-fitting trousers, nothing hanging. Messy short ponytail at the back of the head, not a topknot. A bright saturated jade-green headband tied flat across the forehead, no hanging ends. Barefoot.

### A-21. Protagonist_Concept_A1_Front.png (2026-11-15 05:28)
- 자산: `Assets/CharacterArt/Concept/Protagonist/Protagonist_Concept_A1_Front.png`
- 기록: `GeneratedAssets/cd34d0002ba91024f8186269f56cf44d/01a1dbbf-157c-70f1-8285-20889e04b5c2.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Turn the character to face exactly front, body and face symmetrical toward the viewer, arms still in the same horizontal T-pose. Keep the clothes, patches, hair, headband, colors and background unchanged.

### A-22. Beggar_Concept_A1.png (2026-11-15 05:48)
- 자산: `Assets/CharacterArt/Concept/Beggar/Beggar_Concept_A1.png`
- 기록: `GeneratedAssets/489824bd9099db145883cef1b5bef24e/01a1dbd1-5ca1-7183-bef8-12dafa52c539.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 0
- 문구: Full-body front view, exact symmetrical T-pose, arms straight out horizontally, legs straight, feet shoulder-width apart, hands in loose fists, palms down. Plain light gray background, entire body visible, no props, no weapon, no text. Stylized semi-realistic game character, matte cloth, shadowless even front lighting. Character: a lean wiry man in his late 40s, weathered tanned face, short graying stubble, calm sharp eyes. Gray-streaked messy hair tied up with a rag. Faded indigo ragged short jacket with rust-brown patches, torn trousers rolled to the calf, a frayed rope belt with several knots hanging from it. Straw sandals. Not resembling a young boy or a topknot swordsman.

### A-23. Cut_1-1a_A1.png (2026-11-15 05:49)
- 자산: `Assets/StoryArt/Chapter1/Cut_1-1a_A1.png`
- 기록: `GeneratedAssets/7912302da2f76e24e8c40827c912798b/01a1dbd2-2328-788e-8d36-629612ad9285.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x576 / 참조 이미지 수: 1
- 문구: The boy must match the reference image exactly: same face, messy black hair with a short ponytail tied at the back, jade-green headband, gray-brown patched jacket and trousers, barefoot. Scene: a cold dawn in a narrow alley of an old Chinese market town, wooden shop fronts and packed-earth walls, blue-gray mist, faint warm light from a distant window. The thin teenage boy sits crouched against a wall hugging his knees, small in the frame, looking at the ground. Wide shot, no text. Same stylized semi-realistic game rendering style as the reference.

### A-24. Cut_1-1a_B1.png (2026-11-15 06:01)
- 자산: `Assets/StoryArt/Chapter1/Cut_1-1a_B1.png`
- 기록: `GeneratedAssets/31e7baf8b996dd249ae9f7cbb36dc393/01a1dbdd-e753-751b-ae82-071f82e024c1.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Use the reference only for who the boy is: thin teenage boy, messy black hair with a short ponytail low at the back, jade-green headband, gray-brown patched jacket and trousers, barefoot. Do not copy its 3D rendering. Draw a simple casual 2D illustration, not 3D, not photoreal: loose ink-wash and watercolor storybook style with visible brush strokes and simple shapes, flat muted colors. Palette: pale gray, faded ochre and blue-gray only, with the jade-green headband as the only saturated color. Scene: cold dawn in a narrow alley of an old Chinese market town, simple wooden shop fronts and an earthen wall drawn with loose brush lines, soft misty washes. The boy sits crouched against the wall hugging his knees, looking at the ground, small in the lower left with lots of quiet empty space. Simple face with few lines. No text. Keep the whole boy inside the middle horizontal band of the image, leaving the top 20% and bottom 20% free of him.

### A-25. Cut_1-2a_B1.png (2026-11-15 06:10)
- 자산: `Assets/StoryArt/Chapter1/Cut_1-2a_B1.png`
- 기록: `GeneratedAssets/d0305bf125eaf004394ba9fe90bc7a68/01a1dbe6-1fb0-7b13-a5dc-ee0685c41413.png.json`
- 모델: gemini-3.0-pro / 방식: Generation / 기록된 크기: 1024x1024 / 참조 이미지 수: 1
- 문구: Use the reference only for who the boy is: thin teenage boy, messy black hair with a short ponytail low at the back, jade-green headband, gray-brown patched jacket and trousers, barefoot. Do not copy its 3D rendering. Draw a simple casual 2D illustration, not 3D, not photoreal: loose ink-wash and watercolor storybook style with visible brush strokes and simple shapes, flat muted colors. Palette: pale gray, faded ochre and blue-gray only, with the jade-green headband as the only saturated color. Scene: the back door of a soup shop in an old Chinese market town at early morning, steam pouring from the doorway drawn as soft washes, wet packed-earth ground. The thin teenage boy sprints away from the door clutching a steamed bun, glancing back over his shoulder in fear. Behind him at the doorway, only the back and raised arm of the shop owner swinging a straw broom is visible, face hidden. Simple faces with few lines. Wide dynamic composition. The illustration fills the entire canvas edge to edge: no border, no frame, no paper margin, no text.
