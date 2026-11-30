# 스토리 컷 화풍 기준

스토리 컷 일러스트(1부 73장)를 한 벌처럼 보이게 하는 기준이다.

- **기준 그림: `Assets/StoryArt/Cuts/Cut_0-0_1.png`** (서장 컷 1 "눈 덮인 초가와 등불", gemini-3.0-pro).
- **모델: gemini-3.0-pro.** 실제 비용은 참조 없이 21포인트, 참조를 넣으면 23포인트다. 1024×1024로 나온다.
- **인물 기준 그림: `Assets/StoryArt/Cuts/Cut_1-2_1.png`** (1-2/1 찜통 앞에 선 소년). 주인공의 겉모습은 이 그림을 따른다.
- 경과: 처음 gemini로 시작했다가 값 때문에 seedream-4-5로 바꿨고(2026-12-01), 1장에서 seedream의 실패율이 63%여서 gemini로 되돌렸다. seedream과 flux 그림은 `Assets/StoryArt/Cuts/_Unused/`에 남아 있고 게임에는 쓰지 않는다. 기록은 `Docs/Art/PrologueTest/`, `Docs/Art/PrologueFinal/`, `Docs/Art/Chapter1/`에 있다.

## 1. 방향

수묵과 담채의 그림책풍이다. 붓 자국이 보이는 단순한 형태로 그리고, 색은 옅은 회색·바랜 황토·청회색·먹색으로 제한한다. 한 컷에 선명한 색은 한 가지만 쓴다.

가장 중요한 세 가지:
1. 모든 컷이 같은 화풍일 것.
2. 지문과 함께 볼 때 거부감이 없을 것.
3. 시대에 맞지 않는 것이 없을 것.

## 2. 구도 규칙

| 규칙 | 이유 |
|---|---|
| 얼굴과 손의 클로즈업을 피한다 | 생성 그림이 가장 잘 무너지는 곳이다 |
| 인물은 작게, 뒷모습·옆모습 위주로 | 컷마다 얼굴이 달라지는 문제를 피한다. 인물은 옷 색과 머리띠로 알아본다 |
| 그림 안에 글자, 낙관, 테두리, 액자를 넣지 않는다 | 지문은 그림 아래에 따로 나온다 |
| 화면을 가장자리까지 채운다 | 컷 화면의 그림 자리는 정사각형(1080×1080)이다 |
| 옛 동아시아의 옷과 물건만 그린다 | 전봇대, 반소매 같은 것이 한 번 나왔다(seedream) |
| 넓은 여백을 둔다 | 지문과 함께 볼 때 눈이 쉰다 |
| 폭력은 그리지 않는다 | 대본 1절: 암전, 소리, 쓰러진 자세로 처리한다 |

## 3. 색 규칙

| 색 | 쓰임 |
|---|---|
| 옅은 회색, 바랜 황토, 청회색, 먹색 | 모든 컷의 바탕 |
| 청록 (물 빠진 청록 천) | 주인공의 머리띠, 설아의 댕기. 주인공이 나오는 컷에서 유일하게 선명한 색 |
| 붉은 매화색 | 대본이 붉다고 쓴 것에만 작게: 육소의 소매 끝 매화, 붉은 선, 등불 |

- 낮 장면의 하늘은 흐린 잿빛으로 적는다("gray overcast day"). 해 질 녘을 뜻하는 낱말은 쓰지 않는다. 노을이 따라온다.
- 밤 장면은 어두운 청회색으로 적는다("dark gray-blue").

## 4. 공통 화풍 문단 (모든 문구에 똑같이 붙인다)

```
Hand-painted East Asian ink-wash picture-book illustration with pale watercolor tints on absorbent paper: loose visible brush strokes, uneven bleeding washes, dry-brush texture, simple shapes, wide quiet empty areas. Palette of pale gray, faded ochre, blue-gray and soot-black ink. Old East Asian setting. Figures are small and distant, seen from behind or from the side. The painting fills the whole square to every edge.
```

- 길이: 422자. 문구 전체는 **1024자 이하**로 쓴다(생성기가 1024자에서 자른다).
- **금지 표현을 쓰지 않는다.** 그리지 않을 것을 늘어놓는 대신 그릴 것을 적는다. 서장 컷 1을 만든 처음 문단에는 "Not 3D…", "no border, frame, text, seal" 같은 금지 문장이 있었는데, 이번 문단에서는 모두 뺐다. "화면을 가장자리까지 채운다"와 "옛 동아시아 배경"처럼 바라는 모습으로 바꿔 적었다.
- 장면 문장도 같다: "무늬 없는 천막", "흙벽", "흐린 잿빛 낮"처럼 있어야 할 것을 적는다. 1-2/1이 이 방식으로 한 번에 나왔다.

### 문구의 짜임

```
[공통 화풍 문단] + Accent 문장 + 인물 한 줄 묘사(나오는 인물마다) + Scene 문장
```

| 강조색 | 문장 |
|---|---|
| 주인공이 나오는 컷 | `Accent: the only saturated color is the boy's small jade-green headband.` |
| 대본이 붉다고 쓴 것이 나오는 컷 | `Accent: the only saturated color is …` (붉은 것을 한 가지 적는다) |
| 둘 다 없는 컷 | `Accent: muted colors only.` |

### 참조 이미지

- **모든 생성에 기준 그림(`Cut_0-0_1.png`)을 참조 이미지로 넣는다.** 강도는 도구 기본값 0.25이고 바꿀 수 없다.
- gemini는 참조에서 화풍만 따라오고 구도는 가져오지 않았다(1-2/1에서 확인).

## 5. 반복 인물의 한 줄 묘사 (나오는 모든 문구에 똑같이 넣는다)

| 인물 | 문구에 넣는 줄 | 근거 |
|---|---|---|
| 주인공 (꼬리, 1장) | `Boy: thin teen about a fifth of the picture height, short black ponytail ending at the neck, jade-green headband, patched gray jacket, frayed gray trousers, barefoot.` | 대본 1절(청록 천 머리띠, 뒤로 묶은 짧은 꼬리머리). 옷과 맨발은 1-2/1 그림을 따름. 1-2/1에서 인물이 화면 높이의 40%로 크고 꼬리머리가 등까지 내려와서, 크기(화면 높이의 1/5)와 머리 길이(목에서 끝남)를 숫자와 위치로 적었다 |
| 노팔 | `Beggar: lean man near fifty, messy gray topknot, short gray beard, worn indigo jacket, straw-rope belt, straw sandals, staff.` | 대본 4절(마른 40대 후반, 잿빛 머리와 수염, 낡은 남색 겉옷, 새끼줄 허리띠, 짚신). 지팡이는 1-5 |
| 마충 | `Boss: big one-eyed man with a black eyepatch, topknot, dark robe, sabre.` | 대본 4절(낭인 두목, 외눈). 옷 색은 대본에 없어 어두운 색으로 정함 |
| 허 의원 | `Doctor: mild man in a plain gray robe, topknot, wooden medicine box on his back.` | 1-3 "침통을 멘 떠돌이 의원. 얼굴이 순했다". 옷은 대본에 없어 회색으로 정함 |
| 왕가 주인 | `Shop owner: stout man in an apron, topknot.` | 대본에 겉모습이 없다 |
| 낭인·졸개 | 장면 문장에 `ruffians in dull robes with topknots` | 1-1 "허리에 녹슨 칼을 찬 낭인들" |
| 흑의인 | 장면 문장에 `swordsmen in black robes` | 1-7 "검은 옷이었다" |

- 2장부터 주인공의 옷은 검은 지급복으로 바뀐다(대본 2-3). 그때 주인공 줄을 새로 정한다.

## 6. 공통 마감 (게임 안에서 덧씌움)

| 요소 | 내용 |
|---|---|
| 색 보정 | 한지색(따뜻한 미색)을 옅게 덮는다. 채도와 대비가 조금 내려가 모든 컷이 같은 종이 위에 놓인 것처럼 보인다 |
| 종이 질감 | 고운 얼룩과 종이의 이, 드문 티. 섬유 결은 뺐다(매끄러운 면에서 물결선으로 보였다) |
| 느린 움직임 | 같은 그림이 오래 머물 때 아주 느리게 조금 다가가고 옮긴다. `StoryStagePlayer`의 `driftStrength`(0~1) |
| 강도 | `StoryStagePlayer`의 `finishStrength`(0~1) |

## 7. 주인공 확인 목록

| 때 | 확인할 것 | 대본 근거 |
|---|---|---|
| 서장 | 여섯 살 사내아이, 이마에 푸른 천 | "여섯 살 난 사내아이였다", "이마에 푸른 천이 매여 있었다" |
| 1장 | 청록 천 머리띠(물이 빠진 청록), 뒤로 묶은 짧은 꼬리머리 | 1절, 1-1 "물 빠진 청록 천" |
| 2장부터 | 검은 옷 위아래 한 벌에 띠 하나, 머리띠는 그대로 | 2-3 |
| 3장 | 설아의 댕기와 색이 똑같다 | 3-4 |

## 8. 다시 생성하는 기준

명백한 실패일 때만, 그림당 한 번까지 다시 만든다.
- 글자, 낙관, 테두리가 들어감 (테두리만 문제면 잘라 내고 실패로 세지 않는다)
- 대본과 다른 장소나 장면
- 현대 물건이나 옷
- 손이나 얼굴이 무너짐
- 반복 인물의 겉모습이 다름
- 화풍이 뚜렷이 다름

## 9. 파일과 기록 규칙

| 항목 | 규칙 |
|---|---|
| 저장 폴더 | `Assets/StoryArt/Cuts/`. 쓰지 않는 그림은 `Assets/StoryArt/Cuts/_Unused/` |
| 파일 이름 | `Cut_<스테이지 ID>_<컷 번호>.png`. 여러 컷이 한 그림을 쓰면 첫 컷의 번호로 이름 붙인다 |
| 컷과 그림의 표 | `Assets/Game.Client/Story/Data/StoryArtCatalog.asset`. 키는 `<스테이지 ID>/<컷 번호>`이고, 여러 키가 같은 그림을 가리킬 수 있다. 표에 없는 컷은 자리 표시가 나온다 |
| 크기 | 1024×1024 (gemini가 주는 크기 그대로). 임포트 최대 1024, 안드로이드 ASTC 6×6 |
| 생성 기록 | `GeneratedAssets/<guid>/`의 `.json`만 저장소에 둔다. 그 옆의 원본은 `D:\ProjectM_ArtOriginals\GeneratedAssets\<guid>\`로 옮긴다 |
| 문구 기록 | 그림 옆 `Cut_<장>_Prompt.txt`에 문구 전문, 참조, 실제 비용, 결과 관찰을 적는다 |
