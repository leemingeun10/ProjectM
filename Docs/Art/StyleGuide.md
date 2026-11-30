# 스토리 컷 화풍 기준

스토리 컷 일러스트(1부 73장)를 한 벌처럼 보이게 하는 기준이다. 서장 테스트(2026-12-01)에서 처음 정했고, 테스트 결과는 `Docs/Art/PrologueTest/Report.md`에 있다.

## 1. 방향

수묵과 담채의 그림책풍이다. 붓 자국이 보이는 단순한 형태로 그리고, 색은 옅은 회색·바랜 황토·청회색으로 제한한다. 선명한 색은 주인공의 청록 머리띠뿐이다.

가장 중요한 세 가지:
1. AI로 만든 티가 나지 않을 것.
2. 모든 컷이 같은 화풍일 것.
3. 지문과 함께 볼 때 거부감이 없을 것.

## 2. 구도 규칙

| 규칙 | 이유 |
|---|---|
| 얼굴과 손의 클로즈업을 피한다 | 생성 그림이 가장 잘 무너지는 곳이고, AI 티가 가장 먼저 나는 곳이다 |
| 인물은 작게, 뒷모습·옆모습·실루엣 위주로 | 컷마다 얼굴이 달라지는 문제를 피한다. 인물은 옷 색과 머리띠로 알아본다 |
| 그림 안에 글자, 서명, 낙관, 테두리, 액자를 넣지 않는다 | 지문은 그림 아래에 따로 나온다 |
| 화면을 가장자리까지 채운다 | 컷 화면의 그림 자리는 정사각형(1080×1080)이고 빈 종이 여백이 그대로 보인다 |
| 매끈한 3D 렌더 느낌, 과한 세부 묘사, 화려한 빛 효과를 피한다 | 세 가지 모두 AI 티가 난다 |
| 넓은 여백(빈 하늘, 눈밭, 안개)을 둔다 | 수묵화의 여백이고, 지문과 함께 볼 때 눈이 쉰다 |
| 폭력은 그리지 않는다 | 대본 1절: 암전, 소리, 쓰러진 자세로 처리한다 |

## 3. 색 규칙

| 색 | 쓰임 |
|---|---|
| 옅은 회색, 바랜 황토, 청회색, 먹색 | 모든 컷의 바탕 |
| 청록 (물 빠진 청록 천) | 주인공의 머리띠, 설아의 댕기. **주인공이 나오는 컷에서 유일하게 선명한 색** |
| 붉은 매화색 | 대본이 붉다고 쓴 것에만 작게: 육소의 소매 끝 매화, 붉은 선, 등불에 물든 눈 |

- 한 컷에 선명한 색은 한 가지, 작은 면적으로만 쓴다.
- 붉은 매화색은 이 문서에서 더한 규칙이다. 처음 받은 방향에는 청록만 있었다. 서장의 컷 묘사("매화 소매")와 지문("붉은 매화", "붉은 선")이 붉은색을 이야기의 실마리로 쓰기 때문에 넣었다. 빼려면 3절의 이 줄과 문구의 강조색 문장만 지우면 된다.

## 4. 공통 화풍 문단 (모든 문구에 똑같이 붙인다)

```
Hand-painted East Asian ink-wash picture-book illustration with pale watercolor tints on absorbent paper. Loose visible brush strokes, uneven washes, bleeding edges, dry-brush texture, simple shapes, wide quiet empty areas. Not 3D, not photoreal, not anime, not smooth digital art; no glossy light effects, no fine detail. Palette: pale gray, faded ochre, blue-gray and soot-black ink only. People are small and distant, seen from behind, from the side or as silhouettes; no close-up faces or hands. Full-bleed square: paint reaches every edge; no border, frame, paper margin, text, seal or signature.
```

- 길이: 601자. 문구 전체는 **1024자 이하**로 쓴다. Unity AI 생성기는 문구를 1024자에서 자른다(`PromptUtilities.maxPromptLength`). 장면 문장에 쓸 수 있는 길이는 약 400자다.
- 기존 시험 그림의 문구(Survey.md 부록 A-24, A-25)에서 가져온 것: ink-wash, watercolor, visible brush strokes, simple shapes, 색 세 가지, "fills the entire canvas edge to edge: no border, no frame, no paper margin, no text".
- 새로 넣은 것: 사람을 작게·뒤나 옆에서, 얼굴과 손 클로즈업 금지, 낙관·서명 금지, 매끈한 디지털 그림과 빛 효과 금지, 번짐과 마른 붓 질감, 넓은 여백.
- 뺀 것: "storybook style … Simple face with few lines"(얼굴을 그리게 만든다), "Do not copy its 3D rendering"(3D 컨셉을 참조로 쓰지 않으므로 필요 없다).

### 문구의 짜임

```
[공통 화풍 문단] + Accent: [이 컷의 강조색 한 문장] + Scene: [컷 묘사에서 만든 장면 문장]
```

강조색 문장은 셋 중 하나다.

| 컷 | 문장 |
|---|---|
| 주인공이 나오는 컷 | `Accent: the only saturated color is the boy's small jade-green headband.` |
| 대본이 붉다고 쓴 것이 나오는 컷 | `Accent: the only saturated color is a small touch of plum red on …` |
| 둘 다 없는 컷 | `Accent: none, no saturated color at all.` |

### 참조 이미지

- 화풍을 맞추려고 **첫 컷의 결과를 참조 이미지로** 넣는다(강도는 도구 기본값 0.25).
- 3D 렌더풍 컨셉(`Protagonist_Concept_A1_Front.png`)은 컷의 참조로 쓰지 않는다. 지난 시험에서 렌더 느낌이 따라왔다.
- 참조를 넣으면 결과 크기가 참조 크기를 따른다. 정사각형 참조만 쓴다.

### 다른 해석 (서장 테스트 2회차용)

같은 컷을 "먹 위주, 거의 흑백"으로 한 번 더 만들어 비교한다. 공통 문단에서 화풍과 색 문장만 바꾼다.

```
Hand-painted East Asian monochrome ink painting on absorbent paper, almost black and white. Bold soot-black brush strokes, pale gray ink washes, bleeding edges, dry-brush texture, simple shapes, large areas of bare paper. Not 3D, not photoreal, not anime, not smooth digital art; no glossy light effects, no fine detail. Palette: black ink and gray washes only, no watercolor tints. People are small and distant, seen from behind, from the side or as silhouettes; no close-up faces or hands. Full-bleed square: paint reaches every edge; no border, frame, paper margin, text, seal or signature.
```

## 5. 공통 마감 (게임 안에서 덧씌움)

컷 그림 위에 모든 컷에 같은 값으로 한 겹을 덧씌워, 그림마다 다른 색감을 묶는다. 그림 파일은 건드리지 않는다.

| 요소 | 내용 |
|---|---|
| 색 보정 | 한지색(따뜻한 미색)을 옅게 덮는다. 채도와 대비가 조금 내려가고 모든 컷이 같은 종이 위에 놓인 것처럼 보인다 |
| 한지 결 | 밝은 섬유 결과 어두운 티를 불규칙하게 얹는다 |
| 강도 | `StoryStagePlayer`의 `finishStrength`(0~1) 하나로 조절한다. 0이면 마감이 없다 |

## 6. 주인공 확인 목록

대본에서 확인한 것만 적었다. 대본 1절: "주인공의 외모는 바꾸지 않는다. 청록 천 머리띠, 뒤로 묶은 짧은 꼬리머리."

### 서장 (0-0): 여섯 살 아이

| 확인할 것 | 대본 근거 |
|---|---|
| 여섯 살 난 사내아이 | "여섯 살 난 사내아이였다." |
| 이마에 푸른 천을 맸다 (아버지의 두건을 찢은 반쪽) | "한 쪽은 아이의 이마에 맸다", "이마에 푸른 천이 매여 있었다" |
| 마지막 컷에서는 눈밭에 혼자 서 있다 | 컷 묘사 "눈밭에 혼자 선 아이", "눈이 그쳤을 때 아이는 혼자였다" |
| 다른 반쪽은 갓난 누이의 손목에 있다 (서장 컷에는 나오지 않는다) | "강보에 싸인 갓난것의 손목에 감았다" |

- 서장의 지문은 천을 "푸른 두건", "푸른 천"이라고만 쓴다. 십 년 뒤(1-1)에는 "물 빠진 청록 천"이다. 컷에서는 같은 천이므로 서장에서도 청록으로 그리되 더 선명하게 그린다(바래기 전).
- 서장의 아이에게 꼬리머리가 있다는 말은 대본에 없다. 서장 컷에서는 요구하지 않는다.
- 옷에 대한 묘사는 대본에 없다. 겨울 솜옷으로 그린다(문구에서 정한 것).

### 1장부터: 소년 "꼬리"

| 확인할 것 | 대본 근거 |
|---|---|
| 청록 천 머리띠 (물이 빠진 청록) | 1절, 1-1 "물 빠진 청록 천" |
| 뒤로 묶은 짧은 꼬리머리 | 1절. 이름 "꼬리"의 까닭 |
| 2장부터 검은 옷 위아래 한 벌에 띠 하나, 머리띠는 그대로 | 2-3 "검은 옷이 나왔다. 위아래 한 벌, 띠 하나", 컷 "검은 옷과 청록 두건" |
| 설아의 댕기와 색이 똑같다 | 3-4 "물이 빠진 정도까지 꼬리의 것과 같았다" |

- 1장의 옷(누더기, 맨발)은 대본에 없고 컨셉 그림(`Protagonist_Concept_A1`)에서 정한 것이다.
- 나이는 대본에 "십 년 전"(서장)만 있다. 1장은 열여섯 살쯤이다.

## 7. 다시 생성하는 기준

명백한 실패일 때만 다시 만든다.
- 테두리, 액자, 종이 여백, 글자, 낙관이 들어감
- 대본 묘사와 다름
- 인물 특징 누락 (주인공인데 머리띠가 없음 등)
- 손이나 얼굴이 무너짐
- 3D 렌더나 사진처럼 나옴

취향 차이(구도가 조금 다름, 색이 조금 다름)로는 다시 만들지 않는다. 공통 마감이 묶어 준다.

## 8. 파일과 기록 규칙

| 항목 | 규칙 |
|---|---|
| 저장 폴더 | `Assets/StoryArt/Cuts/` |
| 파일 이름 | `Cut_<스테이지 ID>_<컷 번호>.png` (예: `Cut_0-0_1.png`). 다른 해석이나 버린 것은 뒤에 `_alt`, `_x1`을 붙인다 |
| 카탈로그 키 | `<스테이지 ID>/<컷 번호>` (예: `0-0/1`). `StoryCutArt.Key`가 만든다 |
| 기록 | 그림 옆 `Cut_<스테이지 ID>_Prompt.txt`에 문구 전문, 모델, 참조, 날짜, 결과 관찰을 적는다 |
| 크기 | 1:1. 생성 크기 1024×1024 |
