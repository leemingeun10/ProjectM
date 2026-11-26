# 소리 목록 (1부)

코드는 소리를 ID로만 부른다(`Sound.Play(SoundIds.X)`). ID마다 `Assets/Audio/Resources/SoundBank.asset`에 파일 칸이 있다(채운 칸과 빈 칸은 아래 "2차 생성"을 본다). 칸이 비면 아무 소리도 나지 않고 오류도 없다. 생성한 파일을 그 칸에 끼워 넣으면 바로 들린다(볼륨은 칸마다 0~1).

- 채널: 배경음(Music), 환경음(Ambience), 효과음(Effects), UI. `Assets/Audio/Resources/GameMixer.mixer`의 같은 이름 그룹으로 나간다.
- 설정 팝업의 배경음 볼륨은 배경음과 환경음에, 효과음 볼륨은 효과음과 UI에 걸린다. 값은 `audio_settings.json`(세이브 폴더 규칙을 따름)에 저장된다.
- 우선순위: 1 전투 효과음, 2 전투 배경음, 3 로비 배경음, 4 나머지. 만드는 순서다.
- 길이는 목표 길이(초)다. 반복 소리는 이음매 없이 이어져야 한다.
- 이 목록은 코드의 `SoundCatalog`와 같다. ID를 더하거나 빼면 둘 다 고친다(테스트가 둘이 맞는지 본다).

## 생성기 모델 (2026-11-27 확인)

Unity AI 생성기의 모델 목록을 조회만 했다. 창을 열어 Generate를 누르거나 생성 호출을 하지는 않았다.

| 용도 | 모델 ID | 최대 길이 | 1회 비용 |
|---|---|---|---|
| 효과음, 환경음 | `elevenlabs-sound-effects-v3` (ElevenLabs Sound Effects V3) | 30초, 이음매 없는 반복 지원 | 확인 안 됨 |
| 음악 (짧은 곡) | `google-lyria-3-clip` (Google Lyria 3 Clip) | 30초 (MP3, 반복용) | 확인 안 됨 |
| 음악 (긴 곡) | `google-lyria-3-pro` (Google Lyria 3 Pro) | 약 2분 | 확인 안 됨 |
| 음악 | `meta-musicgen` (Meta MusicGen) | 목록에 표기 없음 | 확인 안 됨 |

- 1회 비용: 모델 목록에는 비용이 나오지 않는다. 생성기 창의 비용 표시는 모델과 문구를 넣어야 보이는데, 이번에는 창을 열어 확인하지 않았다. 생성 전에 창에서 확인해야 한다.
- 음악은 90초·60초 목표라 Lyria 3 Pro가 맞다. Lyria 3 Clip을 쓰면 30초 반복이 된다.
- 음성(ElevenLabs Multilingual V2)은 이번 목록에 쓰지 않는다. 대사에는 목소리를 넣지 않는다.

## 소리 방향 (2026-11-27 2차: 쇳소리 금지)

들어 본 의견: 칼소리가 귀에 날카롭다. 쇳소리 계열을 모두 없앤다.

- 전투: 목검이나 나무 봉으로 겨루는 소리. 베기는 휘둘러 맞는 소리, 찌르기는 짧게 찌르는 소리, 막기는 정면으로 맞부딪히는 단단한 나무 소리, 카운터는 막고 되받아치는 두 번, 두 선이 닿음은 나무끼리 스치는 소리. 획이 그려짐은 굵은 붓이 한지를 한 번에 긋는 소리. 턴 시작은 낮은 북 한 번, 승리는 밝은 북 두 번, 패배는 낮고 긴 북 한 번. 판정 글자는 나무 도장(그대로).
- 그리기(무공 제작): 가는 붓과 한지. 그리는 동안은 조용히 계속되는 붓 소리(손을 떼면 바로 끊겨도 어색하지 않게), 획 완성은 붓을 떼는 소리, 턴 삭제는 한지를 가볍게 구기는 소리, 저장은 나무 도장.
- 상호작용(UI): 칼을 나무 칼집에 끝까지 넣을 때의 부드럽고 낮은 "딸깍" 하나를 버튼·탭·붓 획 전환(로딩 전환)이 함께 쓴다. 잠긴 버튼은 같은 칼집이 걸려 더 들어가지 않는 둔한 소리. 팝업은 한지 펼침(그대로). 효과음보다 작게, 고음을 깎아 날카롭지 않게.
- 음악과 의식음: 북, 목탁 같은 나무·가죽 소리. 징, 종, 심벌 금지.
- 쇳소리 금지: 칼날 부딪힘, 칼날 울림, 칼 휘두르는 쇳소리, 징, 종, 금속 물건. 대본 지문이 금속 물건 자체를 가리키는 컷 소리(종, 동전, 바닥에 떨어지는 검)는 나무로 흉내 내지 않고 칸을 비운다. 목록은 코드의 `SoundMetalAudit`에 있고, 테스트가 사운드뱅크에 그 파일이 남지 않았는지 본다.
- 공통: 전자음 금지. 휴대폰 스피커를 생각해 중음역 중심.

## 공통 방향 (모든 문구 끝에 붙인다)

> 효과음: Wood, leather, brush and paper only; no metal, no blade ring, no gong or bell, no electronic sounds. Mid-range, dry, close.
>
> 음악: Korean traditional instruments only (daegeum, gayageum, soft strings, buk). No gong, cymbal, bell or other metal percussion, no electronic sounds, no vocals.

음악 문구에는 다음을 붙인다: `No vocals. Seamless loop.` 실제 곡이나 작곡가 이름은 넣지 않는다.

## 배경음 (Music) · 6개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `bgm.lobby` | 타이틀, 로비, 아래 탭 화면, 걷는 맵이 없는 장의 지도 | 49 (반복) | 반복 | 3 | Calm martial-arts lobby theme, about 60 seconds, instrumental. Korean daegeum flute melody over gentle gayageum plucks, soft sustained strings and a light, sparse buk drum. Slow, 74 BPM, pentatonic, warm and quietly dignified. Even and steady: no big climax, no sudden accents. No gong, cymbal, bell or metal percussion, no electronic sounds, no vocals. (Lyria 3 Pro, 59.9초 중 0~51초를 1.5초 교차 페이드로 반복) |
| `bgm.field.ch1` | 스토리 맵 1장 (양양, 강가 저잣거리) | 90 | 반복 | 4 | Riverside market town in winter, a lonely beggar boy. Haegeum and gayageum, gentle walking pace, a little melancholy but warm, light buk on the off-beats, 80 BPM. |
| `bgm.field.ch2` | 스토리 맵 2장 (야곡, 골짜기 훈련장) | 90 | 반복 | 4 | Harsh hidden valley training camp. Low daegeum drones, tense haegeum, slow buk strikes, cold and oppressive, restrained, 66 BPM. |
| `bgm.field.ch3` | 스토리 맵 3장 (화산, 매화 핀 산) | 90 | 반복 | 4 | Sacred mountain sect among plum blossoms and pines. Clear daegeum over flowing gayageum, airy and solemn with an undercurrent of danger, 72 BPM. |
| `bgm.battle` | 일반 전투, 비무 | 60 | 반복 | 2 | Sword duel. Driving janggu and buk rhythm, sharp haegeum phrases, gayageum ostinato, focused and urgent, 120 BPM. |
| `bgm.battle.boss` | 보스·연전 전투 (1-6, 2-5, 2-7, 3-2, 3-7) | 60 | 반복 | 2 | Climactic boss duel. Heavy buk and jing hits, fierce haegeum and daegeum lines, relentless janggu, grand and dangerous, 128 BPM. |

보스·연전으로 본 스테이지: 스토리 데이터에서 종류가 boss인 1-6, 2-7, 3-7, 태그가 "중간 보스"인 3-2, 상대가 셋인 연전 2-5. 패배 전용 스테이지(1-7, 2-2)는 일반 전투 음악이다.

## 환경음 (Ambience) · 4개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `amb.ch1.river` | 1장 맵: 강물 | 30 | 반복 | 4 | Wide slow river flowing past wooden piers, gentle lapping water, faint distant market murmur, winter air. Seamless loop. |
| `amb.ch2.wind` | 2장 맵: 골짜기 바람 | 30 | 반복 | 4 | Wind moving through a narrow rocky valley, low hollow gusts, occasional loose pebbles, cold and empty. Seamless loop. |
| `amb.ch3.mountain` | 3장 맵: 산바람과 솔숲 | 30 | 반복 | 4 | High mountain wind through pine forest, soft needle rustle, distant birds, clean thin air. Seamless loop. |
| `amb.jail` | 2장 맵: 지하 뇌옥 안 | 30 | 반복 | 4 | Underground stone cell, damp silence, slow water drips echoing, faint draft, a distant chain shift. Seamless loop. |

## 효과음 · 전투 · 10개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.battle.turn_start` | 턴 시작 | 0.6 | 한 번 | 1 | One low barrel drum (Korean buk) struck once with a soft mallet: deep, round and short. |
| `sfx.battle.stroke_drawn` | 두 획이 그려짐 | 0.5 | 한 번 | 1 | A thick ink brush swept across hanji paper in one quick confident stroke: a soft papery whoosh with bristle texture. |
| `sfx.battle.lines_touch` | 두 선이 닿음 | 0.4 | 한 번 | 1 | Two wooden staffs grazing and sliding along each other: one short, dry wooden scrape. |
| `sfx.battle.hit_slash` | 베기 적중 | 0.5 | 한 번 | 1 | A wooden practice sword swung hard and striking a wooden staff: a short swish, then one solid wooden crack. |
| `sfx.battle.hit_thrust` | 찌르기 적중 | 0.5 | 한 번 | 1 | A quick short jab of a wooden staff tip into a wooden target: one tight, hard wooden tock. |
| `sfx.battle.guard` | 막기 (닿았지만 피해 없음) | 0.5 | 한 번 | 1 | Two heavy wooden practice swords meeting head-on in a block: one hard, dense wooden clack. |
| `sfx.battle.counter` | 카운터 성공 | 0.7 | 한 번 | 1 | Two separate wooden practice sword impacts, a quarter second apart: first a dull, heavy wooden block, then a quicker, sharper wooden counter-strike crack. (한 번만 나와 두 번 겹쳐 씀) |
| `sfx.battle.verdict` | 판정 글자 | 0.5 | 한 번 | 1 | A heavy wooden seal stamped onto paper, decisive. |
| `sfx.battle.win` | 승리 | 3 | 한 번 | 1 | Two bright Korean buk drum hits, the second a little stronger, open and triumphant. (한 번만 나와 0.42초 뒤 한 번 더 겹쳐 씀) |
| `sfx.battle.lose` | 패배·무승부 | 3 | 한 번 | 1 | One low Korean buk drum hit with a long slow decay, heavy and somber, a defeat. |

## 효과음 · 무공 제작 · 4개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.workshop.drawing` | 획을 그리는 동안 | 2 | 반복 | 4 | A thin ink brush moving steadily over hanji paper: quiet, continuous, even soft bristle scratch with no stroke starts or stops, seamless loop. |
| `sfx.workshop.stroke_done` | 획 완성 | 0.5 | 한 번 | 4 | Close-up foley: an ink brush quickly lifted off paper at the end of a stroke, one light, clearly audible papery flick, very short, then silence. |
| `sfx.workshop.turn_delete` | 턴 삭제 | 0.5 | 한 번 | 4 | A sheet of hanji paper lightly crumpled once in one hand: a short, soft crinkle. |
| `sfx.workshop.save` | 슬롯 저장 | 1 | 한 번 | 4 | A carved wooden seal stamp pressed firmly onto paper on a wooden desk: one solid, muted wooden thump. (두 번 나와 큰 쪽 하나만 씀) |

## 효과음 · 단련 · 3개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.cultivation.internal` | 내공 단련 시작 | 3 | 한 번 | 4 | Deep calm breathing in meditation, a low sustained daegeum tone swelling slowly, inner energy gathering. |
| `sfx.cultivation.external` | 외공 단련 시작 | 3 | 한 번 | 4 | Martial arts training on a wooden practice dummy: three solid wooden knocks of forearms and palms striking its arms, steady rhythm. |
| `sfx.cultivation.stat_up` | 수치 상승, 단계 상승 | 1.5 | 한 번 | 4 | A Korean moktak wooden temple block struck once: one clear, bright, hollow wooden tok with a short natural decay. |

## 효과음 · 걷는 맵 · 7개

발소리는 걷기 동작에서 발이 땅에 닿는 순간마다 한 번씩 낸다(같은 ID 최대 3개 겹침). 바닥 종류로 고른다: 흙·모래 → 흙, 돌바닥·바위·돌계단 → 돌, 나무 다리 → 나무.

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.field.step.earth` | 흙·모래 발소리 | 0.3 | 한 번 | 4 | One footstep of a straw-sandaled foot on packed earth, soft and dry. |
| `sfx.field.step.stone` | 돌바닥·바위·돌계단 발소리 | 0.3 | 한 번 | 4 | One footstep of a cloth shoe on stone steps, short gritty tap. |
| `sfx.field.step.wood` | 나무 다리 발소리 | 0.3 | 한 번 | 4 | One footstep on old wooden bridge planks, hollow knock with a slight creak. |
| `sfx.field.marker_near` | 표식에 다가감 (시작 버튼이 뜸) | 0.8 | 한 번 | 4 | (비움: 징 섞임 의심) 다음에 만든다면 목탁이나 가야금 한 음 |
| `sfx.field.stage_start` | 스테이지 시작 | 1.2 | 한 번 | 4 | One firm, resonant Korean buk drum hit, a scene beginning. |
| `sfx.field.jail_door` | 뇌옥 문 출입 | 1.5 | 한 번 | 4 | (비움: 쇠창살 문 소리) 다음에 만든다면 무거운 나무문이 돌바닥을 끄는 소리 |
| `sfx.field.chapter_clear` | 장 클리어 | 3 | 한 번 | 4 | Three Korean buk drum hits in a steady, slow rhythm, the last one strongest. (한 번만 나와 세 번 겹쳐 씀) |

## UI · 5개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `ui.button` | 버튼 | 0.15 | 한 번 | 4 | A wooden sword pushed all the way home into a wooden scabbard: one soft, low, short click as it seats. Small and muted. |
| `ui.tab` | 아래 탭 전환 | 0.2 | 한 번 | 4 | (ui.button과 같은 파일) 나무 칼집 딸깍 |
| `ui.popup` | 팝업 열림 | 0.3 | 한 번 | 4 | A sheet of hanji paper unfolding, soft and short. |
| `ui.brush_wipe` | 붓 획 전환 | 0.5 | 한 번 | 4 | (ui.button과 같은 파일) 나무 칼집 딸깍. 로딩 전환도 이 소리 |
| `ui.locked` | 잠긴 버튼을 누름 | 0.2 | 한 번 | 4 | A wooden sword in a wooden scabbard that catches and will not go further in: one dull, blocked, muffled knock. Small and quiet. |

## 효과음 · 비무 · 2개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.pvp.searching` | 상대 찾는 중 | 4 | 반복 | 4 | A slow patient janggu pulse with a soft haegeum drone, waiting. Seamless loop. |
| `sfx.pvp.matched` | 매칭 완료 | 1.2 | 한 번 | 4 | Two heavy, deep Korean buk drum hits close together, weighty and serious. (한 번만 나와 두 번 겹쳐 씀) |

## 효과음 · 컷 화면 · 13개

`Docs/Story/part1script.md`에서 소리를 가리키는 지문을 뽑았다. 대본과 스토리 데이터는 고치지 않았다. 해당 대사 줄이 나올 때 소리가 난다(`CutSoundCues`). 같은 종류는 한 ID로 묶었다. 대괄호 안 소리 묘사는 "[암전, 둔탁한 소리]" 둘이고, 나머지는 지문 속 소리 묘사다. "소리 없이 갈라졌다", 목소리, 웃음처럼 소리를 내지 않거나 목소리인 줄은 뺐다. 뽑은 지문은 15줄, ID는 13개다.

| ID | 쓰이는 곳 (스테이지: 지문) | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `cue.snow_steps` | 0-0: 바깥에서 눈 밟는 소리가 났다 | 3 | 한 번 | 4 | Several people walking slowly through deep snow outside a thatched hut at night, crunching steps approaching. |
| `cue.cough` | 0-0: 아버지가 기침을 했다 | 1.5 | 한 번 | 4 | A grown man's short wet cough, weak, in a small quiet room. |
| `cue.sword_drop` | 0-0: 기침 끝에 검이 바닥에 떨어졌다 (기침 1.2초 뒤) / E-2: 검이 한 번 떨어지는 소리 | 1.2 | 한 번 | 4 | (비움: 지문이 금속 물건 자체를 가리킴 - 바닥에 떨어지는 검) |
| `cue.clap` | 1-1: 다리 위에서 손뼉 소리가 났다 / 2-7: 손뼉 소리가 났다 | 1.5 | 한 번 | 4 | One person slowly clapping a few times outdoors, unhurried, slightly mocking. |
| `cue.dull_thud` | 1-1, 1-7: [암전, 둔탁한 소리] | 1 | 한 번 | 4 | A dull heavy blow to the head with a wooden club, muffled, then silence. |
| `cue.whistle` | 1-6: 뱃사람 하나가 휘파람을 불었다 | 1.5 | 한 번 | 4 | A boatman's short two-note whistle across water, impressed. |
| `cue.coin` | 1-6: 동전이 날아왔다 (휘파람 1초 뒤) | 0.8 | 한 번 | 4 | (비움: 지문이 금속 물건 자체를 가리킴 - 동전) |
| `cue.window_shut` | 1-5: 객점 이층의 창 하나가 조용히 닫혔다 | 0.8 | 한 번 | 4 | A paper-and-wood lattice window sliding shut quietly. |
| `cue.water_drip` | 2-4: 물 떨어지는 소리가 났다 | 3 | 한 번 | 4 | Slow water drops falling into a puddle in a stone cell, echoing. |
| `cue.bell` | 2-7: 골짜기 저편에서 종이 울렸다 / E-1: 산 위에서 종이 울리기 시작했다 | 4 | 한 번 | 4 | (비움: 지문이 금속 물건 자체를 가리킴 - 종) |
| `cue.paper_rustle` | 3-3: 옷 밑에서 종이 소리가 났다 | 1 | 한 번 | 4 | A folded letter rustling under cloth as a hand presses on it. |
| `cue.running_steps` | E-2: 작은 발소리가 뒤뜰 안쪽으로 달아났다 | 1.5 | 한 번 | 4 | A small child's quick footsteps running away over stone and snow. |
| `cue.limping_steps` | E-3: 절뚝이는 발소리가 올라왔다 | 3 | 한 번 | 4 | Uneven limping footsteps climbing stone steps, one foot dragging. |

## 1차 생성 계획 (ElevenLabs Sound Effects V3, 기록)

생성 도구(Unity AI 생성 명령)로는 한 번에 1~10초까지만 만들 수 있다. 그래서 환경음은 요청한 20~30초가 아니라 10초 반복으로 만든다. 짧은 소리는 여러 개를 한 번에 만들고(사이 무음) 잘라 쓴다. 성격이 같은 ID는 한 파일을 함께 쓰고, 재생할 때마다 음높이(±4~8%)와 볼륨(최대 −10%)을 조금씩 바꾼다. 아래 18회로 음악을 뺀 48개 ID를 모두 채운다. 다시 생성할 여유는 2회(한도 20회)다.

- 함께 쓰는 칸: `ui.popup` ↔ `cue.paper_rustle`(한지 소리), `amb.jail` ↔ `cue.water_drip`(뇌옥 물방울). 나머지 컷 소리는 전투·환경·UI로 대신할 수 없어(눈 밟는 여럿의 발소리, 기침, 종 등) 묶음 생성 세 번과 단독 한 번으로 만든다.
- 처리: 원본은 `Assets/Audio/Generated/`에 그대로 두고, 조각은 모노로 바꿔 앞뒤 무음을 자른다. 음량은 RMS 0.16에 맞추되 최고 0.95를 넘지 않게 한다. 자른 끝은 8ms, 반복 소리는 양끝 20ms 페이드한다. 결과는 `Assets/Audio/Clips/`(효과음·UI: 모노, Decompress On Load)와 `Assets/Audio/Ambience/`(Vorbis, Compressed In Memory)에 둔다.
- 다시 생성: 파형 분석에서 명백한 실패일 때만 한 번 한다. 거의 무음(최고 0.02 미만), 잘림(목표의 절반·0.2초 미만), 무음 90% 이상, 조각 수 부족이 그 경우다.
- 채널별 볼륨(SoundBank): 전투 타격 0.85~0.9, 그 밖 효과음 0.6~0.8, UI 0.45~0.5, 환경음 0.35.

| 번호 | 길이 | 반복 | 생성 문구 | 조각 → 채울 ID (볼륨, 음높이 흔들림) |
|---|---|---|---|---|
| 1 | 10초 |  | Five separate sword combat sounds with 0.6 seconds of silence between each: 1) a steel blade slicing through the air and cutting into cloth, 2) a short sharp sword thrust piercing in, 3) two steel blades clashing head-on with a short ring, 4) a parry that deflects a blade then a quick return slash, two beats, 5) one steel blade grazing and scraping along another. Real steel swords only, no electronic, synth or sci-fi metal sounds. Mid-range, dry, close; any blade ring is cut short, never shrill. | 1번 → `sfx.battle.hit_slash` (0.9, ±6%)<br>2번 → `sfx.battle.hit_thrust` (0.9, ±6%)<br>3번 → `sfx.battle.guard` (0.85, ±5%)<br>4번 → `sfx.battle.counter` (0.9, ±4%)<br>5번 → `sfx.battle.lines_touch` (0.75, ±6%) |
| 2 | 5초 |  | Three separate sounds with 0.6 seconds of silence between each: 1) a swordsman shifting his grip on a sword hilt, leather creak and a low single drum hit, 2) a fast ink brush swept across hanji paper, 3) a heavy wooden seal stamped onto paper. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `sfx.battle.turn_start` (0.8, ±4%)<br>2번 → `sfx.battle.stroke_drawn` (0.7, ±8%)<br>3번 → `sfx.battle.verdict` (0.85, ±3%) |
| 3 | 8초 |  | Two separate sounds with one second of silence between: 1) a sword slid firmly into its wooden scabbard, then a bright gong ring, triumphant, 2) a sword slid slowly into its scabbard, then a low dark gong, defeated. Real steel swords only, no electronic, synth or sci-fi metal sounds. Mid-range, dry, close; any blade ring is cut short, never shrill. | 1번 → `sfx.battle.win` (0.85)<br>2번 → `sfx.battle.lose` (0.85) |
| 4 | 6초 |  | Five very short quiet separate sounds with 0.5 seconds of silence between each: 1) a sword guard clicking into its scabbard, 2) a sword half drawn and pushed back in, 3) a sheet of hanji paper unfolding, 4) a big sword swing whooshing through the air, 5) a scabbard stuck, a dull blocked thud. Real steel swords only, no electronic, synth or sci-fi metal sounds. Mid-range, dry, close; any blade ring is cut short, never shrill. | 1번 → `ui.button` (0.45, ±6%)<br>2번 → `ui.tab` (0.45, ±5%)<br>3번 → `ui.popup`, `cue.paper_rustle` (0.45, ±8%)<br>4번 → `ui.brush_wipe` (0.5, ±5%)<br>5번 → `ui.locked` (0.45, ±4%) |
| 5 | 6초 |  | Six separate single footsteps of cloth shoes with 0.5 seconds of silence between each: two on packed earth, then two on stone steps, then two on old wooden bridge planks. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `sfx.field.step.earth` (0.55, ±8%)<br>3번 → `sfx.field.step.stone` (0.55, ±8%)<br>5번 → `sfx.field.step.wood` (0.55, ±8%) |
| 6 | 10초 |  | Four separate sounds with 0.6 seconds of silence between each: 1) a soft gayageum harmonic, 2) a single janggu stroke then a quick brush sweep, 3) a heavy wooden door with iron bars dragged open over stone, 4) a short resolved phrase of daegeum and gayageum ending on a soft gong. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `sfx.field.marker_near` (0.6)<br>2번 → `sfx.field.stage_start` (0.75)<br>3번 → `sfx.field.jail_door` (0.75)<br>4번 → `sfx.field.chapter_clear` (0.8) |
| 7 | 3초 | 반복 | A continuous soft ink brush moving on hanji paper, a steady faint scratch with no rhythm, seamless loop. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `sfx.workshop.drawing` (0.5) |
| 8 | 7초 |  | Four separate sounds with 0.6 seconds of silence between each: 1) a brush lifting off paper with a light ink flick, 2) a sheet of hanji paper torn once, 3) a wooden seal pressed onto paper then a soft gayageum pluck, 4) two sharp barrel drum hits and a short gong. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `sfx.workshop.stroke_done` (0.7, ±5%)<br>2번 → `sfx.workshop.turn_delete` (0.7, ±5%)<br>3번 → `sfx.workshop.save` (0.8)<br>4번 → `sfx.pvp.matched` (0.8) |
| 9 | 10초 |  | Three separate sounds with 0.6 seconds of silence between each: 1) deep calm meditative breathing with a low sustained daegeum tone swelling, 2) three solid strikes on a wooden training dummy, 3) a bright gayageum glissando ending on a soft gong shimmer. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `sfx.cultivation.internal` (0.75)<br>2번 → `sfx.cultivation.external` (0.8)<br>3번 → `sfx.cultivation.stat_up` (0.75) |
| 10 | 4초 | 반복 | A slow patient janggu pulse under a soft haegeum drone, waiting, seamless loop. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `sfx.pvp.searching` (0.5) |
| 11 | 10초 | 반복 | A wide slow river flowing past wooden piers, gentle lapping water, faint distant voices of a market, winter air, seamless loop. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `amb.ch1.river` (0.35) |
| 12 | 10초 | 반복 | Wind moving through a narrow rocky valley, low hollow gusts, an occasional loose pebble, cold and empty, seamless loop. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `amb.ch2.wind` (0.35) |
| 13 | 10초 | 반복 | High mountain wind through a pine forest, soft needle rustle, distant birds, thin clean air, seamless loop. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `amb.ch3.mountain` (0.35) |
| 14 | 10초 | 반복 | An underground stone cell, damp silence, slow water drops echoing, a faint draft, seamless loop. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `amb.jail`, `cue.water_drip` (0.35) |
| 15 | 8초 |  | Three separate sounds with 0.6 seconds of silence between each: 1) several people walking slowly through deep snow at night, crunching, 2) a grown man's short weak cough, 3) a sword falling onto a wooden floor, one dull clatter. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `cue.snow_steps` (0.7)<br>2번 → `cue.cough` (0.7)<br>3번 → `cue.sword_drop` (0.75, ±4%) |
| 16 | 8초 |  | Four separate sounds with 0.6 seconds of silence between each: 1) one person slowly clapping a few times outdoors, 2) a dull heavy blow of a wooden club, muffled, 3) a short two-note whistle across water, 4) one old brass coin landing and rolling on wooden planks. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `cue.clap` (0.7, ±4%)<br>2번 → `cue.dull_thud` (0.75)<br>3번 → `cue.whistle` (0.65)<br>4번 → `cue.coin` (0.65) |
| 17 | 9초 |  | Three separate sounds with 0.6 seconds of silence between each: 1) a paper and wood lattice window sliding shut quietly, 2) a large temple bell struck once far away, long low decay, 3) a small child's quick footsteps running away over stone. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 1번 → `cue.window_shut` (0.6)<br>2번 → `cue.bell` (0.7)<br>3번 → `cue.running_steps` (0.65) |
| 18 | 4초 |  | Uneven limping footsteps of one man climbing stone steps, one foot dragging. Real acoustic sounds only (Korean traditional instruments, ink, paper, wood, nature), no electronic or synth sounds. Mid-range, dry, close. | 전체 → `cue.limping_steps` (0.65) |

## 2차 생성 (2026-11-27, 쇳소리 없애기)

한 번에 소리 하나씩 생성했다(1차의 "무음 간격으로 묶기"는 조각이 모자라게 나와 쓰지 않음). 문구 끝에는 효과음 공통 방향을 붙였다. 계획은 `SoundGenerationPlan.Round2`에 있다.

- 비용: 효과음(ElevenLabs SFX V3) 1~1.5초짜리 약 2포인트, 3~4초짜리 약 3포인트(20회 45포인트, 다시 생성 2회 4포인트). 음악(Lyria 3 Pro, 59.9초) 1회 11포인트. 잔액 907 → 847.
- 다시 생성 2회(한도 4): 33 획 완성(거의 무음, 최고 0.02), 27 카운터(두 번을 요청했는데 한 번만 나옴, 다시 생성해도 한 번).
- 생성기는 "두 번/세 번 치는 북"을 한 번만 냈다(승리, 장 클리어, 매칭 완료, 카운터). 다시 생성하지 않고 같은 한 번을 정해진 시각에 겹쳐 썼다(`SoundSlicing.Repeat`): 승리 0/0.42초, 장 클리어 0/0.65/1.3초, 매칭 0/0.3초, 카운터 0/0.18초. 뒤엣것을 더 크게.
- 버튼 딸깍은 칼집에 미끄러져 들어가는 소리 끝에 딸깍이 붙어 나와, 가장 큰 순간 앞 0.03초·뒤 0.15초만 남겼다. 저장 도장은 두 번 찍혀 나와 큰 쪽 하나만 남겼다.
- 처리: 각 원본의 최고를 0.9로 맞춘 뒤 앞뒤 무음을 자르고(조용한 붓 소리가 덜 잘리게), RMS 0.16으로 맞춘다. UI는 3.5kHz 위를 깎고(12dB/옥타브) 칸 볼륨을 0.45 → 0.3으로 낮췄다. 반복 소리(그리는 동안)는 이음매를 80ms 교차 페이드하고, 손을 떼면 60ms에 걸쳐 줄어든다(`SoundRules.LoopStopSeconds`).
- 새 파일은 `Assets/Audio/Clips/<ID>.r2.wav`, 음악은 `Assets/Audio/Music/bgm.lobby.wav`(스테레오, Vorbis, 스트리밍). 1차 파일은 그대로 남아 있고 칸에서만 빠졌다.
- 로비 음악: 원곡 59.9초는 57초부터 페이드아웃, 52~56초가 가장 크다. 50~51초의 쉼(처음과 비슷한 크기)에서 끊고 1.5초 교차 페이드로 처음에 잇는다. 반복 길이 49.4초. 칸 볼륨 0.3, 음량 기준도 효과음보다 낮다(RMS 0.1).

| 번호 | 길이 | 칸 (볼륨) | 비고 |
|---|---|---|---|
| 21 | 1초 | `ui.button`, `ui.tab`, `ui.brush_wipe` (0.3) | 딸깍만 0.18초 |
| 22 | 1초 | `ui.locked` (0.3) | |
| 23 | 1초 | `sfx.battle.stroke_drawn` (0.65) | |
| 24 | 1초 | `sfx.battle.hit_slash` (0.85) | |
| 25 | 1초 | `sfx.battle.hit_thrust` (0.85) | |
| 26 | 1초 | `sfx.battle.guard` (0.85) | |
| 27, 27b | 1.5초, 1초 | `sfx.battle.counter` (0.9) | 27b를 두 번 겹침 |
| 28 | 1초 | `sfx.battle.lines_touch` (0.7) | |
| 29 | 1.5초 | `sfx.battle.turn_start` (0.75) | |
| 30 | 3초 | `sfx.battle.win` (0.85) | 두 번 겹침 |
| 31 | 4초 | `sfx.battle.lose` (0.85) | |
| 32 | 3초 반복 | `sfx.workshop.drawing` (0.4) | |
| 33, 33b | 1초 | `sfx.workshop.stroke_done` (0.6) | 33b 사용 |
| 34 | 1초 | `sfx.workshop.turn_delete` (0.65) | |
| 35 | 1초 | `sfx.workshop.save` (0.75) | 큰 쪽 하나 |
| 36 | 3초 | `sfx.cultivation.external` (0.8) | 다섯 번 침 (요청은 세 번) |
| 37 | 1.5초 | `sfx.cultivation.stat_up` (0.7) | |
| 38 | 1.5초 | `sfx.field.stage_start` (0.75) | |
| 39 | 3초 | `sfx.field.chapter_clear` (0.8) | 세 번 겹침 |
| 40 | 2초 | `sfx.pvp.matched` (0.8) | 두 번 겹침 |
| music01 | 59.9초 | `bgm.lobby` (0.3) | 0~51초 반복 |

비운 칸: `sfx.field.marker_near`, `sfx.field.jail_door`(쇳소리, 이번 생성 목록에 없음), `cue.sword_drop`, `cue.coin`, `cue.bell`(대본 지문이 금속 물건 자체). 배경음은 `bgm.lobby` 말고 모두 비어 있다.

## 개수

| 채널 | ID 수 |
|---|---|
| 배경음 | 6 |
| 환경음 | 4 |
| 효과음 (전투 10, 무공 제작 4, 단련 3, 걷는 맵 7, 비무 2, 컷 13) | 39 |
| UI | 5 |
| 합계 | 54 |
