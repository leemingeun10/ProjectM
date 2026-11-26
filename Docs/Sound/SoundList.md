# 소리 목록 (1부)

코드는 소리를 ID로만 부른다(`Sound.Play(SoundIds.X)`). ID마다 `Assets/Audio/Resources/SoundBank.asset`에 파일 칸이 있고, 지금은 모두 비어 있다. 칸이 비면 아무 소리도 나지 않고 오류도 없다. 생성한 파일을 그 칸에 끼워 넣으면 바로 들린다(볼륨은 칸마다 0~1).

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

## 공통 방향 (모든 문구 끝에 붙인다)

> Korean traditional instruments and textures only (daegeum, haegeum, gayageum, buk, janggu, jing; ink, hanji paper, wood). No electronic sounds, no synths, no metallic sci-fi sounds. Mid-range focused so it reads on a phone speaker. Dry, close, natural room.

음악 문구에는 다음을 붙인다: `No vocals. Seamless loop.` 실제 곡이나 작곡가 이름은 넣지 않는다.

## 배경음 (Music) · 6개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `bgm.lobby` | 타이틀, 로비, 아래 탭 화면, 걷는 맵이 없는 장의 지도 | 90 | 반복 | 3 | Calm, dignified martial-arts hall theme. Slow daegeum melody over soft gayageum plucks, sparse janggu heartbeat, quiet and hopeful, 70 BPM. |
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
| `sfx.battle.turn_start` | 턴 시작 | 0.6 | 한 번 | 1 | A single dry janggu stroke announcing a new round, short and crisp. |
| `sfx.battle.stroke_drawn` | 두 획이 그려짐 | 0.5 | 한 번 | 1 | A fast ink brush swept across hanji paper, a soft papery whoosh. |
| `sfx.battle.lines_touch` | 두 선이 닿음 | 0.4 | 한 번 | 1 | Two ink brush strokes crossing on paper: a short papery snap with a tiny wooden click. |
| `sfx.battle.hit_slash` | 베기 적중 | 0.5 | 한 번 | 1 | A sword slash landing on cloth: quick swish then a muffled cut, with a short buk thump underneath. |
| `sfx.battle.hit_thrust` | 찌르기 적중 | 0.5 | 한 번 | 1 | A straight sword thrust striking home: a tight piercing whoosh ending in a dull thud, short buk accent. |
| `sfx.battle.guard` | 막기 (닿았지만 피해 없음) | 0.5 | 한 번 | 1 | Two blades meeting and holding: a dull wooden-edged clack, not ringing, quickly damped. |
| `sfx.battle.counter` | 카운터 성공 | 0.7 | 한 번 | 1 | A parry turned into a strike: a quick deflecting clack, then a sharp return slash and a strong buk hit. |
| `sfx.battle.verdict` | 판정 글자 | 0.5 | 한 번 | 1 | A heavy brush stamp pressed onto paper with a short janggu accent, decisive. |
| `sfx.battle.win` | 승리 | 3 | 한 번 | 1 | Short victory phrase: rising daegeum line over a buk roll ending in a soft jing hit. No vocals. |
| `sfx.battle.lose` | 패배·무승부 | 3 | 한 번 | 1 | Short defeat phrase: a falling haegeum line, a single low buk, fading into silence. No vocals. |

## 효과음 · 무공 제작 · 4개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.workshop.drawing` | 획을 그리는 동안 | 2 | 반복 | 4 | Continuous soft brush on hanji paper, steady faint scratch, no rhythm. Seamless loop. |
| `sfx.workshop.stroke_done` | 획 완성 | 0.5 | 한 번 | 4 | A brush lifting off paper with a light ink flick, small and satisfying. |
| `sfx.workshop.turn_delete` | 턴 삭제 | 0.5 | 한 번 | 4 | A sheet of hanji paper torn once and crumpled, short. |
| `sfx.workshop.save` | 슬롯 저장 | 1 | 한 번 | 4 | A carved wooden seal pressed on paper, then a soft gayageum pluck. |

## 효과음 · 단련 · 3개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.cultivation.internal` | 내공 단련 시작 | 3 | 한 번 | 4 | Deep calm breathing in meditation, a low sustained daegeum tone swelling slowly, inner energy gathering. |
| `sfx.cultivation.external` | 외공 단련 시작 | 3 | 한 번 | 4 | Training strikes on a wooden practice dummy, three solid wooden knocks with effort, buk underneath. |
| `sfx.cultivation.stat_up` | 수치 상승, 단계 상승 | 1.5 | 한 번 | 4 | A bright gayageum glissando ending on a soft jing shimmer, a feeling of growth. |

## 효과음 · 걷는 맵 · 7개

발소리는 걷기 동작에서 발이 땅에 닿는 순간마다 한 번씩 낸다(같은 ID 최대 3개 겹침). 바닥 종류로 고른다: 흙·모래 → 흙, 돌바닥·바위·돌계단 → 돌, 나무 다리 → 나무.

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.field.step.earth` | 흙·모래 발소리 | 0.3 | 한 번 | 4 | One footstep of a straw-sandaled foot on packed earth, soft and dry. |
| `sfx.field.step.stone` | 돌바닥·바위·돌계단 발소리 | 0.3 | 한 번 | 4 | One footstep of a cloth shoe on stone steps, short gritty tap. |
| `sfx.field.step.wood` | 나무 다리 발소리 | 0.3 | 한 번 | 4 | One footstep on old wooden bridge planks, hollow knock with a slight creak. |
| `sfx.field.marker_near` | 표식에 다가감 (시작 버튼이 뜸) | 0.8 | 한 번 | 4 | A soft gayageum harmonic, gentle and inviting, short. |
| `sfx.field.stage_start` | 스테이지 시작 | 1.2 | 한 번 | 4 | A single janggu stroke followed by a quick brush sweep, a scene beginning. |
| `sfx.field.jail_door` | 뇌옥 문 출입 | 1.5 | 한 번 | 4 | A heavy wooden door with iron bars dragged open over stone, low and grinding. |
| `sfx.field.chapter_clear` | 장 클리어 | 3 | 한 번 | 4 | A short resolved phrase: daegeum and gayageum together, ending on a soft jing. No vocals. |

## UI · 5개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `ui.button` | 버튼 | 0.15 | 한 번 | 4 | A tiny dry wooden tap, like a fingertip on a lacquered box. |
| `ui.tab` | 아래 탭 전환 | 0.2 | 한 번 | 4 | A quick hanji paper page flip, light. |
| `ui.popup` | 팝업 열림 | 0.3 | 한 번 | 4 | A folded paper unfolding softly, short. |
| `ui.brush_wipe` | 붓 획 전환 | 0.5 | 한 번 | 4 | One broad ink brush stroke swept diagonally across paper, a fast full whoosh. |
| `ui.locked` | 잠긴 버튼을 누름 | 0.2 | 한 번 | 4 | A muted low wooden knock, dull, saying no. |

## 효과음 · 비무 · 2개

| ID | 쓰이는 곳 | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `sfx.pvp.searching` | 상대 찾는 중 | 4 | 반복 | 4 | A slow patient janggu pulse with a soft haegeum drone, waiting. Seamless loop. |
| `sfx.pvp.matched` | 매칭 완료 | 1.2 | 한 번 | 4 | Two sharp buk strikes and a short jing, an opponent appears. |

## 효과음 · 컷 화면 · 13개

`Docs/Story/part1script.md`에서 소리를 가리키는 지문을 뽑았다. 대본과 스토리 데이터는 고치지 않았다. 해당 대사 줄이 나올 때 소리가 난다(`CutSoundCues`). 같은 종류는 한 ID로 묶었다. 대괄호 안 소리 묘사는 "[암전, 둔탁한 소리]" 둘이고, 나머지는 지문 속 소리 묘사다. "소리 없이 갈라졌다", 목소리, 웃음처럼 소리를 내지 않거나 목소리인 줄은 뺐다. 뽑은 지문은 15줄, ID는 13개다.

| ID | 쓰이는 곳 (스테이지: 지문) | 길이 | 반복 | 우선 | 생성 문구 초안 |
|---|---|---|---|---|---|
| `cue.snow_steps` | 0-0: 바깥에서 눈 밟는 소리가 났다 | 3 | 한 번 | 4 | Several people walking slowly through deep snow outside a thatched hut at night, crunching steps approaching. |
| `cue.cough` | 0-0: 아버지가 기침을 했다 | 1.5 | 한 번 | 4 | A grown man's short wet cough, weak, in a small quiet room. |
| `cue.sword_drop` | 0-0: 기침 끝에 검이 바닥에 떨어졌다 (기침 1.2초 뒤) / E-2: 검이 한 번 떨어지는 소리 | 1.2 | 한 번 | 4 | A sword falling onto a wooden floor: one dull clatter, settling. |
| `cue.clap` | 1-1: 다리 위에서 손뼉 소리가 났다 / 2-7: 손뼉 소리가 났다 | 1.5 | 한 번 | 4 | One person slowly clapping a few times outdoors, unhurried, slightly mocking. |
| `cue.dull_thud` | 1-1, 1-7: [암전, 둔탁한 소리] | 1 | 한 번 | 4 | A dull heavy blow to the head with a wooden club, muffled, then silence. |
| `cue.whistle` | 1-6: 뱃사람 하나가 휘파람을 불었다 | 1.5 | 한 번 | 4 | A boatman's short two-note whistle across water, impressed. |
| `cue.coin` | 1-6: 동전이 날아왔다 (휘파람 1초 뒤) | 0.8 | 한 번 | 4 | A single old brass coin landing and rolling briefly on wooden planks. |
| `cue.window_shut` | 1-5: 객점 이층의 창 하나가 조용히 닫혔다 | 0.8 | 한 번 | 4 | A paper-and-wood lattice window sliding shut quietly. |
| `cue.water_drip` | 2-4: 물 떨어지는 소리가 났다 | 3 | 한 번 | 4 | Slow water drops falling into a puddle in a stone cell, echoing. |
| `cue.bell` | 2-7: 골짜기 저편에서 종이 울렸다 / E-1: 산 위에서 종이 울리기 시작했다 | 4 | 한 번 | 4 | A large temple bell struck once far away across a valley, long low decay. |
| `cue.paper_rustle` | 3-3: 옷 밑에서 종이 소리가 났다 | 1 | 한 번 | 4 | A folded letter rustling under cloth as a hand presses on it. |
| `cue.running_steps` | E-2: 작은 발소리가 뒤뜰 안쪽으로 달아났다 | 1.5 | 한 번 | 4 | A small child's quick footsteps running away over stone and snow. |
| `cue.limping_steps` | E-3: 절뚝이는 발소리가 올라왔다 | 3 | 한 번 | 4 | Uneven limping footsteps climbing stone steps, one foot dragging. |

## 개수

| 채널 | ID 수 |
|---|---|
| 배경음 | 6 |
| 환경음 | 4 |
| 효과음 (전투 10, 무공 제작 4, 단련 3, 걷는 맵 7, 비무 2, 컷 13) | 39 |
| UI | 5 |
| 합계 | 54 |
