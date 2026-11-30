# 서장 컷 테스트 결과 (2026-12-01)

서장(0-0)의 컷 3장을 만들어 컷 화면에서 지문과 함께 보는 테스트였다. **첫 장의 비용이 한도를 넘어 1장만 만들고 생성을 멈췄다.** 화풍 기준 문서, 컷 화면 연결, 공통 마감은 끝났고 그 1장으로 확인했다.

## 1. 비용

| 항목 | 값 |
|---|---|
| 시작 잔액 | 847포인트 |
| 1장 비용 (gemini-3.0-pro, 1024×1024, 참조 없음) | **21포인트** |
| 사용한 생성 횟수 | 1회 (허용 6회) |
| 끝 잔액 | 826포인트 |
| 한도 | 1장 6포인트. 넘었으므로 2회차(다른 해석), 컷 2, 컷 3은 만들지 않았다 |

### 더 싼 이미지 모델

생성기의 견적 기능(생성 창의 Generate 버튼에 뜨는 값)으로 같은 문구·같은 크기의 값을 받았다. 견적은 무료이고, 견적 전후 잔액이 826으로 같았다. 실제 비용은 견적과 조금 다를 수 있다(gemini-3.0-pro는 견적 23, 실제 21).

| 모델 | 견적 (1024×1024) | 참조 이미지를 넣었을 때 | 비고 |
|---|---|---|---|
| flux-2-pro | **6** | 확인 안 함 | 가장 쌈. 한도와 같음 |
| seedream-4-5 | **6** | 6 | 가장 쌈. 한도와 같음 |
| gemini-nano-banana-2-1 | 9 | 9 | gemini-3.0-pro의 후속 계열 |
| rpg-environment, dark-anime-2 | 9 | 확인 안 함 | 정해진 화풍 전용이라 맞지 않음 |
| gemini-3.1-flash-texture | 11 | 확인 안 함 | 텍스처용 |
| flux-2-dev | 15 | 15 | |
| gpt-image-1-5 | 18 | 확인 안 함 | |
| gemini-3.0-pro | 23 | 23 | 이번에 쓴 모델. 실제 21 |

한도(6포인트)를 넘지 않는 모델은 flux-2-pro와 seedream-4-5 둘이다. 이 두 모델이 같은 수묵 화풍을 내는지는 만들어 봐야 안다. 이번에 얻은 그림은 gemini-3.0-pro의 것이다.

### 전체를 만들 때의 예상 비용

- 남은 컷: 73장 가운데 1장을 만들었으므로 72장.
- 기준 그림: 인물 7~8장 + 장소 13곳 = 약 21장 (Survey.md 2-6절).
- 다시 그리기 25%를 더하면 컷만 90회, 기준 그림까지 117회다.

| 모델 | 1장 | 컷만 (90회) | 남는 잔액 | 컷 + 기준 그림 (117회) | 남는 잔액 | 캐릭터용 200 남기기 |
|---|---|---|---|---|---|---|
| gemini-3.0-pro | 21 | 1,890 | 부족 (-1,064) | 2,457 | 부족 | 불가능. 826포인트로 39장 |
| gemini-nano-banana-2-1 | 9 | 810 | 16 | 1,053 | 부족 | 불가능 |
| flux-2-pro / seedream-4-5 | 6 | 540 | 286 | 702 | 124 | **컷만 만들면 가능.** 기준 그림까지는 76포인트 모자람 |

200포인트를 남기면 쓸 수 있는 것은 626포인트다. 6포인트 모델로 104회이므로, 컷 90회에 기준 그림 14회까지 된다.

## 2. 정한 공통 화풍 문단

`Docs/Art/StyleGuide.md` 4절. 601자.

```
Hand-painted East Asian ink-wash picture-book illustration with pale watercolor tints on absorbent paper. Loose visible brush strokes, uneven washes, bleeding edges, dry-brush texture, simple shapes, wide quiet empty areas. Not 3D, not photoreal, not anime, not smooth digital art; no glossy light effects, no fine detail. Palette: pale gray, faded ochre, blue-gray and soot-black ink only. People are small and distant, seen from behind, from the side or as silhouettes; no close-up faces or hands. Full-bleed square: paint reaches every edge; no border, frame, paper margin, text, seal or signature.
```

문구 전체는 1024자 이하로 쓴다. 생성기가 1024자에서 자른다. 지난 적 컨셉 문구(1,500자 안팎)의 뒷부분 지시(옷 색, 강조색)가 무시된 것은 이 때문일 수 있다.

## 3. 서장 컷별 문구

| 컷 | 대본의 묘사 | 상태 | Accent + Scene 문장 |
|---|---|---|---|
| 1 | 눈 덮인 초가와 등불 | **만듦** (`Assets/StoryArt/Cuts/Cut_0-0_1.png`) | Accent: the only saturated color is a small touch of warm red lantern glow on the snowy eaves. Scene: a snowy winter night at the foot of a mountain range in old China. One small thatched cottage half buried in snow, low in the picture, with a single lantern hanging under its eaves. Snow is falling. Dark sky, pale snowfield and faint mountains fill most of the picture. No people. |
| 1 (다른 해석) | 같음, 먹 위주의 거의 흑백 | 안 만듦 | 화풍 문단만 StyleGuide.md 4절의 "다른 해석"으로 바꾸고 나머지는 같다 |
| 3 | 눈밭에 혼자 선 아이 | 안 만듦 | Accent: the only saturated color is the boy's small jade-green headband. Scene: after the snowfall, grey dawn. A six-year-old boy in a padded winter jacket stands alone in a wide empty snowfield, very small, seen from behind, a jade-green cloth band tied around his forehead with its ends hanging at the back of his head. A short trail of footprints behind him. Faint mountains far away. Nobody else. |
| 2 | 궤짝 틈으로 보이는 흰 옷의 등과 매화 소매 | 안 만듦 | Accent: the only saturated color is a small touch of plum red, plum blossoms embroidered at the end of one white sleeve. Scene: seen from inside a dark wooden chest through a narrow horizontal gap; the dark chest boards fill the top and bottom of the picture. Through the gap, in dim lantern light, the back of a standing man in a long white robe, seen from behind, no face. Beyond him only a dim room. No weapon raised, no violence. |

- 서장에는 암전 컷이 없다(컷 3장 모두 그림). 지문 사이의 `[암전]` 지시는 컷이 아니라 연출이다.
- 아이 모습이 보이는 컷은 3번뿐이라, 계획한 순서는 1 → 1의 다른 해석 → 3 → 2였다.
- 문구 전문과 결과 관찰은 `Assets/StoryArt/Cuts/Cut_0-0_Prompt.txt`에 있다.

### 만든 1장의 결과

- 수묵 담채로 나왔다. 번진 먹, 마른 붓 자국, 종이 결이 보이고 3D나 사진 느낌이 없다.
- 선명한 색은 붉은 등불 하나다. 테두리, 글자, 낙관이 없다.
- 대본과 다른 점: 지문은 "처마에 쌓인 눈이 등불 빛을 받아 붉었다"인데 그림은 등불만 붉고 처마의 눈은 희다.
- 다시 생성하지 않았다.

## 4. 다시 생성한 것

없다.

## 5. 컷 화면 연결과 공통 마감

| 항목 | 내용 |
|---|---|
| 그림 찾는 규칙 | 카탈로그 키 `<스테이지 ID>/<컷 번호>` (예: `0-0/1`). `StoryCutArt.Key` |
| 그림이 없을 때 | 지금까지와 같은 자리 표시 |
| 비율 | 정사각형 자리를 채우되 늘이지 않는다. 정사각형이 아닌 그림은 넘치는 쪽을 양쪽에서 같은 만큼 잘라 낸다 (`StoryCutArt.CoverUv`) |
| 공통 마감 | 그림 위에 한 겹: 한지색을 옅게 덮고(불투명도 약 10%), 구불구불한 섬유 결과 드문 티를 얹는다 (`CutFinish`). 그림 파일은 바꾸지 않는다 |
| 강도 조정 | `StoryStagePlayer`의 `finishStrength` (0~1, 지금 1) |
| 스토리 데이터, 대본 | 바꾸지 않았다 |
| 씬 | `StoryStagePlayer`에 카탈로그 참조와 강도 값 두 줄만 더했다 |

## 6. 캡처 (`Docs/Art/PrologueTest/`)

확인용 세이브, 오프라인으로 서장을 1/29부터 29/29까지 재생했다. 1080×1920으로 그렸다.

| 파일 | 내용 |
|---|---|
| `01_cut1_finish_on.png` | 컷 1 + 지문, 공통 마감 켬 |
| `02_cut1_finish_off.png` | 같은 화면, 공통 마감 끔 |
| `03_cut1_dialogue.png` | 컷 1 + 대사 (화자 "아버지") |
| `04_cut2_placeholder.png` | 컷 2: 그림이 없어 자리 표시 |
| `05_blackout.png` | `[암전]` |
| `06_cut3_placeholder.png` | 컷 3: 그림이 없어 자리 표시 |
| `00_first_try_grid_finish.png` | 고치기 전의 공통 마감. 섬유 결이 격자무늬로 보여 무늬를 바꿨다 |

- 두 화풍 해석을 비교한 캡처는 없다. 2회차를 만들지 않았다.
- 재생 기록: 1~9번 줄은 컷 1의 그림과 마감이 보였고, 10~26번은 컷 2 자리 표시, 27번은 암전, 28~29번은 컷 3 자리 표시였다.

## 7. 남은 문제

1. **화풍 두 해석 가운데 고르는 일과 서장의 남은 컷 2장은 하지 못했다.** 모델과 비용을 정한 뒤 다시 해야 한다.
2. **6포인트 모델이 이 화풍을 내는지 모른다.** 한 장씩 만들어 봐야 한다. 모델을 바꾸면 이미 만든 컷 1과 화풍이 달라질 수 있다.
3. **공통 마감의 섬유 결이 어두운 면에서 가는 물결선으로 보인다.** `01`과 `02`를 비교해 강도(`finishStrength`)를 정해야 한다.
4. **컷 그림의 임포트 크기를 1024로 잡았다.** 1440 폭 기기에서는 조금 흐릴 수 있다. 73장이 모두 1024(ASTC 6×6)이면 약 27MB가 는다.
5. **붉은 강조색 규칙은 내가 더한 것이다.** 처음 방향에는 청록만 있었다. StyleGuide.md 3절에서 정해 달라.
6. **에디터의 Game 창이 Simulator(2048×2732)로 바뀌어 있다.** 안드로이드로 플랫폼을 바꾼 뒤의 상태다. 캡처는 별도 카메라로 1080×1920에 그려 얻었다.
7. `Assets/Editor/AiAccountProbe.cs`에 견적 요청 기능을 더했다. 생성 전에 비용을 알 수 있다.
