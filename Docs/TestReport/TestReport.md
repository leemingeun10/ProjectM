# 劍路(검로) 테스트·검증 정리

작성일 2026-11-26. 기준 브랜치 `feature/story-field` (`9e10765`). 출처는 테스트 코드, git 기록, `Docs` 폴더의 문서·캡처·측정 로그다.

## 요약

- 항목 40개: 자동 14, 밸런스·시뮬레이션 13, 수동 확인 11, 성능 2.
- 자동 테스트는 EditMode 948개다. 2026-11-26에 전부 실행해 948개 통과, 실패 0, 건너뜀 5(이름을 지정해야 도는 시뮬레이션)였다. PlayMode 테스트는 없다.
- 좌표 단위 버그를 측정으로 찾았다. 플레이어 찌르기 데미지가 모든 턴에서 0이었고, 선을 cm로 통일해 고쳤다.
- 전투력을 넣은 뒤 무작위 무공 2,000개로 검증했다. 권장 전투력에서 승률은 수련 평균 73.2%(스테이지 1은 80.6%), 스토리 전투 평균 76.4%다. 권장의 절반에서는 스테이지 1이 33.2%다.
- 걷는 맵 1장은 새 세이브로 서장부터 1-7까지 걸어서 끝냈고, 그 과정에서 터치 판정 오류 등 두 가지를 찾아 고쳤다.
- 화면 삼각형 수는 약 9.5만으로 목표 8만을 넘는다. 실기기 측정은 하지 않았다.

표시의 뜻: **추정**은 목적을 코드나 커밋에서 추론한 것, **근거 없음**은 저장소에서 그 수치나 결과의 기록을 찾지 못한 것이다.

## 자동 테스트 (EditMode)

기능 단위로 묶었다. 결과의 개수는 2026-11-26 실행에서 통과한 테스트 케이스 수다. 합계 948개.

| ID | 이름 | 목적 | 방법 | 결과 | 바뀐 것 | 날짜·커밋 | 근거 | 표시 |
|---|---|---|---|---|---|---|---|---|
| A01 | 결정론 기반 (난수·정수 수학) | 기기가 달라도 같은 결과가 나오는지 확인한다: 시드 난수, 정수 제곱근, 정수 삼각함수. | NUnit EditMode. 기준값 고정, 범위 검사. | 29개 통과 (DeterministicRng 6, FixedTrig 10, IntegerMath 13). | - | 2026-10-01 24d4138, d643c4b / 2026-11-12 30fc2b4 | Assets/Game.Tests/DeterministicRngTests.cs; Assets/Game.Tests/FixedTrigTests.cs; Assets/Game.Tests/IntegerMathTests.cs | 추정 |
| A02 | 선 판정과 좌표 변환 | 그은 선이 베기인지 찌르기인지, 두 선이 닿았는지, 플레이어의 cm 좌표와 전투의 캔버스 단위가 같은 크기로 맞붙는지 확인한다. | NUnit EditMode. 플레이어 크기의 선을 실제 AI 선과 맞붙인다. | 33개 통과 (StrokeAnalyzer 4, CrossStrokeContact 4, StrokeContactFinder 14, StrokeFitter 5, StrokeUnits 6). | StrokeUnitsTests는 좌표 단위 버그를 고치면서 추가했다 (B01 참고). | 2026-09-23 f3ef1b1, a2c7317 / 2026-11-20 41be5c8 / 2026-11-21 805d579 | Assets/Game.Tests/StrokeAnalyzerTests.cs; Assets/Game.Tests/CrossStrokeContactTests.cs; Assets/Game.Tests/StrokeContactFinderTests.cs; Assets/Game.Tests/StrokeFitterTests.cs; Assets/Game.Tests/StrokeUnitsTests.cs | - |
| A03 | 모양 인식과 숨은 무공 | 삼각형을 회전·크기·시작점과 상관없이 알아보고 원·사각형은 거부하는지, 숨은 무공의 내공 예산과 데미지 배율이 맞는지 확인한다. | NUnit EditMode. 모양별 TestCase. | 106개 통과 (ShapeRecognizer 66, HiddenTechnique 40). | - | 2026-11-12 30fc2b4 / 2026-11-13 c7966ea | Assets/Game.Tests/ShapeRecognizerTests.cs; Assets/Game.Tests/HiddenTechniqueTests.cs; Docs/Portfolio/portfolio_notes.md (5장) | - |
| A04 | 무공 제작과 무공 세이브 | 10턴 제한, 카운터 2회, 턴 삭제 뒤 번호 정리, 무공 JSON의 왕복 저장과 옛 버전(v1·v2) 읽기를 확인한다. | NUnit EditMode. | 26개 통과 (TechniqueBuilder 18, TechniqueJsonSerializer 8). | - | 2026-09-23 f3ef1b1, a2c7317 / 2026-11-13 c7966ea | Assets/Game.Tests/TechniqueBuilderTests.cs; Assets/Game.Tests/TechniqueJsonSerializerTests.cs; Docs/Portfolio/portfolio_notes.md (5장) | - |
| A05 | 전투 규칙 (턴 조합표) | 베기·찌르기·카운터 조합표의 각 칸, KO 때 중단, 무승부 판정, 그리고 수련·비무·스토리가 각각 어떤 능력치로 싸우는지 확인한다. | NUnit EditMode. 실제 BattleSimulator 호출. | 35개 통과 (BattleSimulator 17, BattleMatchups 18). | - | 2026-09-23 a2c7317 / 2026-11-20 41be5c8 / 2026-11-25 c71977d | Assets/Game.Tests/BattleSimulatorTests.cs; Assets/Game.Tests/BattleMatchupsTests.cs | - |
| A06 | 전투력 | 전투력 공식(내공×외공), 데미지 배율, 최대 체력, 남은 체력 비율 판정, 스테이지별 권장 전투력과 적 능력치(권장÷1.8), 외공에 따른 선 길이 한도를 확인한다. | NUnit EditMode. | 100개 통과 (CombatPowerRules 40, StageCombatPower 57, CultivationBattleRules 3). | - | 2026-11-20 41be5c8 / 2026-11-25 a398cd7 | Assets/Game.Tests/CombatPowerRulesTests.cs; Assets/Game.Tests/StageCombatPowerTests.cs; Assets/Game.Tests/CultivationBattleRulesTests.cs | - |
| A07 | AI 무공 생성 | 같은 시드면 같은 무공이 나오는지, 선이 그리기 틀 안에 있는지, 난이도별 성향이 맞는지 확인한다. | NUnit EditMode. | 15개 통과. | - | 2026-10-01 24d4138 / 2026-11-20 41be5c8 | Assets/Game.Tests/AiTechniqueGeneratorTests.cs; Docs/Portfolio/portfolio_notes.md (5장) | - |
| A08 | 단련·수련 진행·비무 (규칙과 세이브) | 하루 한 번 단련, 단계 기준, 스테이지 순서대로 열기, 비무 해제, 전적과 등급 경계, 각 세이브의 형식을 확인한다. | NUnit EditMode. | 92개 통과 (Cultivation 23, CultivationShowText 8, Progress 12, StageChapters 19, Pvp 9, Ranking 21). | - | 2026-10-01 2a630f8 / 2026-10-02 97a0a09 / 2026-10-12 8ca62d3 / 2026-10-16 346f230 / 2026-10-19 6a0a541 / 2026-11-21 d25df94 | Assets/Game.Tests/CultivationTests.cs; Assets/Game.Tests/CultivationShowTextTests.cs; Assets/Game.Tests/ProgressTests.cs; Assets/Game.Tests/StageChaptersTests.cs; Assets/Game.Tests/PvpTests.cs; Assets/Game.Tests/RankingTests.cs | - |
| A09 | 전투 연출 (동작·타이밍·설명 문장) | 턴 결과마다 어떤 동작을 재생하는지, 턴 길이, 턴 설명 문장이 결과와 맞는지 확인한다. 연출은 결과를 바꾸지 않는다. | NUnit EditMode. | 106개 통과 (CombatClipSelector 16, TechniqueReplayTiming 9, TurnNarrator 12, TurnMotionPlan 69). | - | 2026-10-13 c31d22c / 2026-11-12 2619b49 / 2026-11-13 e75645e / 2026-11-21 3693289 | Assets/Game.Tests/CombatClipSelectorTests.cs; Assets/Game.Tests/TechniqueReplayTimingTests.cs; Assets/Game.Tests/TurnNarratorTests.cs; Assets/Game.Tests/TurnMotionPlanTests.cs | - |
| A10 | 먹선 대결 연출 | 조합표의 각 결과가 먹선 시트에 어떻게 그려지는지, 판정 글자, 데미지 숫자 크기, 시트 머리의 턴 표시가 판정 글자와 겹치지 않는지 확인한다. | NUnit EditMode. | 107개 통과 (InkDuelPlan 50, InkVerdictLabel 47, InkSheetHeader 10). | InkSheetHeaderTests는 시트가 턴 표시를 가리는 문제를 고치면서 추가했다 (M08 참고). | 2026-11-21 805d579, bdf080e / 2026-11-25 d181a84 | Assets/Game.Tests/InkDuelPlanTests.cs; Assets/Game.Tests/InkVerdictLabelTests.cs; Assets/Game.Tests/InkSheetHeaderTests.cs | - |
| A11 | 캐릭터·외형·무대 | 스토리 진행에 따른 주인공 외형, 캐릭터 화면의 숫자, 장별 상대 외형과 무대, AI 생성 캐릭터 파이프라인(T포즈 보정, 바닥 높이, 키 맞춤)을 확인한다. | NUnit EditMode. | 78개 통과 (CharacterAppearance 33, CharacterInfoNumbers 10, EnemyLook 12, ArenaTheme 9, CharacterPipeline 14). | - | 2026-11-12 30fc2b4 / 2026-11-13 b1c8280 / 2026-11-14 6579b8c / 2026-11-20 e2d861c / 2026-11-25 d181a84 | Assets/Game.Tests/CharacterAppearanceTests.cs; Assets/Game.Tests/CharacterInfoNumbersTests.cs; Assets/Game.Tests/EnemyLookTests.cs; Assets/Game.Tests/ArenaThemeTests.cs; Assets/Game.Tests/CharacterPipelineTests.cs | - |
| A12 | 스토리 데이터와 대본 변환 | 스토리 JSON의 스키마, 대본(part1script.md)을 변환한 결과가 실린 데이터와 같은지, 스토리 전투가 기존 전투(상대 무공·외형·무대)에 맞게 연결되는지 확인한다. | NUnit EditMode. 대본을 다시 변환해 실린 파일과 비교. | 69개 통과 (StoryData 22, StoryScript 15, StoryMapping 32). | - | 2026-11-18 71d9cc6 / 2026-11-25 a398cd7, c71977d | Assets/Game.Tests/StoryDataTests.cs; Assets/Game.Tests/StoryScriptTests.cs; Assets/Game.Tests/StoryMappingTests.cs; Docs/Story/part1script.md | - |
| A13 | 스토리 진행과 스토리 세이브 | 어느 스테이지가 열리는지, 클리어가 무엇을 기록하는지, 세이브 형식(v2), 스테이지 안의 진행 순서(꼭 이겨야 하는 전투, 패배 전용 전투, 2-5 연전), 네 번의 선택과 마지막 선택을 확인한다. | NUnit EditMode. | 120개 통과 (StoryProgress 37, StoryRun 67, StoryChoiceRules 16). | - | 2026-11-18 71d9cc6 / 2026-11-25 a398cd7, c71977d | Assets/Game.Tests/StoryProgressTests.cs; Assets/Game.Tests/StoryRunTests.cs; Assets/Game.Tests/StoryChoiceRulesTests.cs | - |
| A14 | 걸어 다니는 맵 | 구역 열림, 대상 표시 상태, 버튼이 뜨는 거리, 시작 위치, 맵 데이터 검증, 걸음 규칙, 내비메시(잠긴 구역 제외, 방해물 우회, 다리 오르기), 건물 가림 판단을 확인한다. | NUnit EditMode. 실제 1장 맵 데이터로 내비메시를 만들어 걷게 한다. | 32개 통과 (FieldRules 15, FieldWalk 17). 끝에서 끝까지 걷는 시간이 12~16.5초 범위인지도 검사한다. | 클리어한 표식 근처 누름 규칙을 고치면서 테스트 1개를 추가했다 (M09 참고). | 2026-11-25 dcf294f, c03c6cd, fb9d48f, 9e10765 | Assets/Game.Tests/FieldRulesTests.cs; Assets/Game.Tests/FieldWalkTests.cs | - |

## 밸런스·시뮬레이션 측정

| ID | 이름 | 목적 | 방법 | 결과 | 바뀐 것 | 날짜·커밋 | 근거 | 표시 |
|---|---|---|---|---|---|---|---|---|
| B01 | 좌표 단위 불일치 확인 | 플레이어 선(cm)과 AI 선·데미지 상수(캔버스 단위)의 단위가 달라 판정이 틀어지는지 확인한다. | 사용자 슬롯 1 무공으로 수련 1~15를 BattleSimulator로 계산. 무작위 플레이어 무공의 찌르기 턴도 집계. | 플레이어 찌르기 데미지가 모든 턴에서 0. AI 카운터 성공 0회. 베기끼리 접촉은 스테이지 14의 2턴 한 번뿐. 무작위 무공의 찌르기 8,943턴도 모두 데미지 0. | 선을 cm 단위로 통일하고 AI 무공을 플레이어 틀 안에서 만들게 했다 (41be5c8). StrokeUnitsTests 추가. | 2026-11-20 (기록) / 수정 41be5c8 | Docs/Portfolio/portfolio_notes.md (8장 1번); 원본 출력 Temp/CombatPowerSimulation.txt는 남아 있지 않음 | - |
| B02 | 단위 정렬 중간 측정 | 플레이어 쪽 단위만 맞춘 상태에서 AI 선 크기와 승률이 어떤지 잰다. | StrokeAlignmentSimulation (Explicit). 난이도별 AI 2,000시드×10턴, 무작위 플레이어 무공 2,000개×15스테이지. | AI 선이 플레이어 틀 안에 다 들어가는 비율 48.2~52.2%. 플레이어 찌르기 평균 11.99(4~21), AI 찌르기 평균 3.86~7.22. 무작위 승률 평균 83.9%. 접촉 턴 7.7~22.8%. | AI 선이 작고 틀 밖으로 나가므로 AI도 플레이어 틀에서 만들도록 이어서 고쳤다 (B03). | 2026-11-20 41be5c8 | Docs/StrokeAlignment/sim_stage1_only.txt; Assets/Game.Tests/StrokeAlignmentSimulation.cs | 추정 |
| B03 | 단위 정렬 완료 후 측정 | 정렬을 끝낸 뒤 AI 선 크기, 접촉 비율, 승률을 다시 잰다. | 같은 시뮬레이션을 다시 실행. | AI 선 100%가 틀 안. AI 찌르기 평균 10.50 / 16.70 / 23.54 (Easy / Normal / Hard). 접촉 턴 37.8~59.1%. 무작위 승률 평균 30.0% (Easy 38.8~49.2%, Normal 21.3~31.2%, Hard 19.6~22.4%). | 정렬 뒤에는 같은 조건에서 플레이어가 불리했다. 이어서 전투력과 권장 전투력을 넣었다 (B04, B05). | 2026-11-20 41be5c8 | Docs/StrokeAlignment/sim_after_stage3.txt | 추정 |
| B04 | 전투력 공식 비교 시뮬레이션 | 전투력을 넣기 전에 데미지 공식 두 안을 비교한다. 안 A: 데미지×외공, 체력=내공. 안 B: 외공 고정 데미지, 체력 고정. | CombatPowerSimulation, CombatPowerFormulaSimulation (Explicit). 무작위 무공 2,000개. 턴 조합표를 다시 구현하고 BattleSimulator와 같은 결과인지 먼저 검사. | 근거 없음: 출력 파일(Temp/CombatPowerSimulation.txt, Temp/CombatPowerFormulaSimulation.txt)이 남아 있지 않다. 스크립트만 있다. | 실린 규칙은 안 A와 같다 (CombatPowerRules: 데미지×외공, 최대 체력=내공). 이 시뮬레이션이 근거였다는 것은 추정. | 2026-11-18 ac1d520 / 2026-11-20 41be5c8 | Assets/Game.Tests/CombatPowerSimulation.cs; Assets/Game.Tests/CombatPowerFormulaSimulation.cs; Assets/Game.sim/Battle/CombatPowerRules.cs | 근거 없음, 추정 |
| B05 | 수련 15스테이지 권장 전투력 검증 | 권장 전투력을 갖춘 플레이어가 무작위 검로로 얼마나 이기는지, 권장의 1.5배와 0.5배에서는 어떤지 확인한다. | CombatPowerStageVerification (Explicit). 조건마다 무작위 무공 2,000개, 실제 BattleSimulator. 적 전투력=권장÷1.8. | 권장 전투력: 스테이지 1 승률 80.6%, 15개 평균 73.2% (62.3~84.9%). 0.5배: 18.9~40.1% (스테이지 1은 33.2%). 1.5배: 77.3~95.7%. 70% 미만 표시 6개 (3, 5, 11~14). | 권장 전투력은 1.0에서 시작해 스테이지마다 5%씩 오르고, 적은 권장÷1.8로 정했다 (41be5c8). 다른 나눗값과 비교한 기록은 근거 없음. | 2026-11-20 41be5c8 / 로그 재실행 2026-11-25 | Docs/CombatPower/CombatPowerStageVerification.txt; Docs/Story/CombatPowerStageVerification.txt; Assets/Game.Tests/CombatPowerStageVerification.cs | - |
| B06 | 스토리 전투 11개 권장 전투력 검증 | 새 대본의 스토리 전투(꼭 이겨야 하는 11개)가 수련과 같은 난이도 곡선에 있는지 확인한다. | 같은 검증 스크립트의 스토리 부분. | 권장 전투력 평균 승률 76.4% (69.5~87.0%). 0.5배: 27.2~44.2%. 1.5배: 86.8~95.6%. 1-1은 80.6%. | - | 2026-11-25 a398cd7 | Docs/Story/CombatPowerStageVerification.txt | 추정 |
| B07 | 2-5 연전 적 전투력 조정 | 세 판을 모두 이겨야 하는 2-5에서, 권장 전투력(1.71)일 때 세 판 전승 확률을 80%에 맞춘다. | 가운데 적의 전투력을 바꿔 가며 탐색. 세 적은 가운데×0.9, 가운데, 가운데×1.1. 무작위 무공 2,000개. | 가운데 0.638에서 전승 80.7% (판별 91.5 / 95.4 / 93.4%). 0.5배 전투력에서는 20.8%, 1.5배에서는 93.7%. | 적 전투력을 0.574 / 0.638 / 0.701로 정했다 (StoryPart1Setup, story_part1.json). | 2026-11-25 a398cd7 | Docs/Story/StorySeriesTuning.txt; Docs/Story/CombatPowerStageVerification.txt; Assets/Editor/StoryScript/StoryPart1Setup.cs | - |
| B08 | 패배 전용 전투 검증 (1-7, 2-2) | 대본상 지는 전투가 실제로 거의 이길 수 없는지 확인한다. | 플레이어 전투력 1.0~4.41에서 무작위 무공 2,000개. | 1-7 (적 전투력 4.00): 전투력 1.0에서 승률 1.1%, 2.0에서 6.6%. 2-2 (적 2.99): 1.0에서 2.3%, 2.0에서 15.1%. 시작 무공으로는 둘 다 패배. | - | 2026-11-25 a398cd7 | Docs/Story/CombatPowerStageVerification.txt | 추정 |
| B09 | 같은 전투력, 다른 내공·외공 배분 | 전투력이 같으면 내공과 외공을 어떻게 나눠도 승률이 비슷한지 확인한다. | 전투력 1.0인 100/100, 50/200, 200/50을 서로 맞붙임. 무작위 무공 2,000개. | 어느 조합도 승률 42.9~49.3%로 비슷하다. 다만 내공 50/외공 200끼리는 평균 3.44턴에 끝난다 (10턴 전에 끝나는 비율 100%). | - | 2026-11-20 41be5c8 / 로그 2026-11-25 | Docs/Story/CombatPowerStageVerification.txt | 추정 |
| B10 | 1-1 시작 무공 확인 | 무공을 만들기 전인 새 플레이어가 주어진 시작 무공으로 1-1을 이기는지 확인한다. | 시작 무공, 100/100 플레이어, 실제 BattleSimulator 1판. | 승리. 플레이어 체력 72/100, 적 18/75, 10턴. | 1-4에도 시작 무공을 쓰게 했다 (c71977d). | 2026-11-25 a398cd7, c71977d | Docs/Story/CombatPowerStageVerification.txt; Assets/Game.Tests/StoryMappingTests.cs | - |
| B11 | 선이 닿는 비율 | 두 선이 실제로 맞닿는 턴이 얼마나 되는지 잰다. 닿아야 막기와 카운터가 일어난다. | StrokeAlignmentSimulation의 접촉 턴 집계. | 무작위 무공: 정렬 후 37.8~59.1% (정렬 전 7.7~22.8%). 실제 무공(슬롯 1): 15스테이지 150턴 중 118턴, 78.7%. 인수인계의 "무작위 59~70%"는 근거 없음. | - | 2026-11-20 41be5c8 | Docs/StrokeAlignment/sim_after_stage3.txt; Docs/StrokeAlignment/sim_stage1_only.txt | 근거 없음(일부) |
| B12 | 찌르기의 데미지 비중 | 전체 데미지에서 찌르기가 차지하는 몫을 잰다. | CombatPowerFormulaSimulation이 "thrust share of damage"를 출력한다. | 근거 없음: 출력 파일이 남아 있지 않다. 남은 관련 수치는 찌르기 기본 데미지뿐이다 (플레이어 평균 11.99, AI 평균 10.50 / 16.70 / 23.54). | - | 2026-11-20 41be5c8 | Assets/Game.Tests/CombatPowerFormulaSimulation.cs; Docs/StrokeAlignment/sim_after_stage3.txt | 근거 없음 |
| B13 | 1부 진행 속도 추정 | 단련을 하루 한 번(+10) 할 때 1부를 끝내는 데 며칠이 걸리는지 추정한다. | 기록된 측정은 없다. 저장소 수치로 계산만 가능: 마지막 3-7의 권장 전투력 2.65는 능력치 163/163이고, 100/100에서 합계 126을 올려야 한다. | 근거 없음: "하루, 약 13일"을 적은 문서나 로그가 없다. 계산하면 126÷10=12.6일로 약 13일과 맞는다. "하루"가 무엇을 가리키는지는 확인하지 못했다. | - | - | Docs/Story/CombatPowerStageVerification.txt (3-7 줄); Assets/Game.sim/Cultivation/CultivationRules.cs | 근거 없음, 추정 |

## 수동 확인

| ID | 이름 | 목적 | 방법 | 결과 | 바뀐 것 | 날짜·커밋 | 근거 | 표시 |
|---|---|---|---|---|---|---|---|---|
| M01 | 포트폴리오용 전 화면 캡처와 문제 기록 | 모든 화면을 실제 값으로 찍고, 화면에 보이는 문제를 적는다. | 에디터에서 화면마다 1080×1920으로 캡처 (31장). | 찌르기 "원이 작아 피해 없음" 문구, 카운터가 늘 실패로 재생됨, 상대 발 뜸, 임시 버튼 등을 화면별로 기록했다. 1장 카운터 화면과 카운터 성공 동작은 찍지 못했다. | B01(단위 불일치)과 M02(발 높이) 수정으로 이어졌다. | 2026-11-20, 기준 커밋 ac1d520 | Docs/Portfolio/portfolio_notes.md (8장, 9장); Docs/Portfolio/Captures/ | - |
| M02 | 상대 캐릭터 발 높이 측정 | AI로 만든 상대 3종의 발이 바닥에 닿는지 잰다. | 발별 정점의 최저 높이를 측정. | Idle에서 왼발이 6.6~8.9cm 뜬다 (낭인, 흑의검객, 매화검수). 베기 클립은 모든 캐릭터에서 두 발이 8~15cm 뜬다. 수정 뒤의 재측정 값은 근거 없음. | 상대별 Idle·Guard 클립을 다리 IK로 다시 구웠다 (e5fa0e6). 베기 클립의 발 뜸을 고친 기록은 찾지 못했다. | 2026-11-20 e5fa0e6 | Docs/Portfolio/portfolio_notes.md (8장 2번); Assets/CharacterArt/EnemyFootFix/ | 근거 없음(일부) |
| M03 | 단위 정렬 후 화면 확인 | 단위를 고친 뒤 무공 제작, 수련, 스토리, 비무 화면이 정상인지 확인한다. | 에디터 Play 캡처 8장. | 캡처만 남아 있다. 결과를 적은 문서는 근거 없음. | - | 2026-11-20 41be5c8 | Docs/StrokeAlignment/ (png 8장) | 추정, 근거 없음 |
| M04 | 전투력 표시 확인 | 권장 전투력과 최대 체력이 스테이지 버튼, 스토리 안내, 전투, 단련 화면에 맞게 나오는지 확인한다. | 에디터 Play 캡처 13장 (수련 1·15, 스토리 1-1, 비무, 단련). | 캡처만 남아 있다. 결과를 적은 문서는 근거 없음. | - | 2026-11-20 41be5c8 | Docs/CombatPower/ (png 13장) | 추정, 근거 없음 |
| M05 | 캐릭터 화면 확인 | 단련 화면을 대신한 캐릭터 화면에서 수련 연출, 단계별 동작, 외형 미리보기가 맞게 나오는지 확인한다. | 에디터 Play 캡처 30장 (내공·외공 수련, 단계 1~3 동작, 하루 한 번 제한, 외형). | 캡처만 남아 있다. 결과를 적은 문서는 근거 없음. | - | 2026-11-20 e2d861c / 2026-11-21 d25df94 | Docs/CharacterInfo/ (png 30장) | 추정, 근거 없음 |
| M06 | 먹선 대결 연출 확인 (3차례) | 조합표의 결과마다 먹선, 판정 글자, 데미지 숫자, 캐릭터 동작이 순서대로 맞게 나오는지 확인한다. | 결과 종류별로 단계마다 캡처. 1차 48장, 2차 100장, 3차 76장. | 캡처만 남아 있다. 결과를 적은 문서는 근거 없음. 세 번에 걸쳐 시트 크기, 판정 글자, 데미지 숫자, 결과에 따른 동작이 바뀌었다 (커밋 메시지). | 805d579 → bdf080e (시트 확대, 판정 글자, 데미지 숫자) → 3693289 (동작이 턴 결과를 따름). | 2026-11-21 805d579, bdf080e, 3693289 | Docs/BattleInkDuel/; Docs/BattleInkDuel/v2/; Docs/BattleInkDuel/v3/ | 추정, 근거 없음 |
| M07 | 1부 스토리 전 스테이지 진행 캡처 | 새 대본으로 바꾼 스토리가 서장부터 종장까지 대본 순서대로 나오는지 확인한다. | 에디터 Play에서 스테이지별 안내, 컷, 튜토리얼, 전투, 선택을 캡처 (85장). | 캡처만 남아 있다. 결과를 적은 문서는 근거 없음. | 이어진 수정: 1-7 상대 외형, 1-4 시작 무공, 2-5 연전의 무공 한 번 선택 (c71977d). 이 확인에서 나왔다는 것은 추정. | 2026-11-25 a398cd7, c71977d | Docs/Story/captures/ (png 85장) | 추정, 근거 없음 |
| M08 | 브랜치 병합 후 확인 | 세 브랜치(캐릭터 화면, 먹선 대결, 1부 스토리)를 main에 합친 뒤 수련·비무·스토리·연전·캐릭터 화면이 함께 동작하는지 확인한다. | 병합마다 EditMode 테스트 전체 실행 후 에디터 Play 캡처 41장. | 캡처에 고치기 전과 뒤가 남아 있다 (fix_*_sheet, fix_*_after_sheet). 당시 테스트 통과 수는 저장소에 기록이 없어 근거 없음. | 먹선 시트 머리에 턴 표시 줄 추가. 주인공 외형이 바뀌는 시점을 스토리 데이터의 장 시작으로 변경 (d181a84). | 2026-11-25 42ec9b9, 7643e41, 7e1bfdb, d181a84 | Docs/MergeVerification/ (png 41장) | 근거 없음(일부) |
| M09 | 걷는 맵: 서장부터 1-7까지 걸어서 진행 | 새 세이브로 스토리를 열어 서장을 보고, 1장 맵을 걸어 1-1부터 1-7까지 끝낼 수 있는지 확인한다. | 에디터 Play. 확인용 세이브 경로 사용. 화면의 지점을 눌러 걷고 버튼으로 스테이지 시작. | 일곱 스테이지 모두 진행. 스테이지 뒤 같은 자리로 복귀 (1-2만 장작더미로 이동). 1-7 뒤 "1장 끝" 알림과 2장 노드 맵 연결 확인. 세부 수치는 작업 보고에만 있고 저장소에는 캡처와 커밋 메시지만 있다. | 터치 레이어에 CanvasRenderer가 없어 실제 터치 판정이 예외를 내던 문제 수정. 클리어한 표식 근처 누름이 표식으로 끌리던 범위를 1.8m에서 0.9m로 줄임 (9e10765). | 2026-11-25 9e10765 | Docs/StoryField/ (png 8장: 00_overview, 01~05 구역, 02 버튼, 06 장 끝, 07 건물 흐려짐) | - |
| M10 | 걷는 맵: 방해물 뒤 열 곳 도착 확인 | 방해물 뒤쪽을 눌렀을 때 돌아서 도착하는지 확인한다 (프로토타입은 여기서 자주 막혔다). | 에디터 Play에서 열 곳을 반대편에서 한 번씩 누름. 같은 열 곳을 자동 테스트로도 검사. | 열 곳 모두 도착 (오차 0.6m 안). 자동 테스트 Nav_PlacesBehindPropsAreAllReached 통과. Play 쪽 수치는 작업 보고에만 있다. | - | 2026-11-25 9e10765 | Assets/Game.Tests/FieldWalkTests.cs; Docs/StoryField/ | - |
| M11 | 걷는 맵 프로토타입 주행 조사 | 브라우저 프로토타입의 눌러 이동이 어디서 막히는지 확인해 내비게이션이 필요한지 판단한다. | 프로토타입 사본을 헤드리스 브라우저에서 스크립트로 세 장 주행. | 저장소 근거 없음 (작업 보고 수치): 1장에서 방해물 뒤를 누른 5번 중 3번이 2~5.5m 못 미쳐 멈춤. 2장은 숙소 마당에서 나가지 못함. | 직선 이동 대신 맵 데이터에서 내비메시를 만드는 방식을 택했다 (c03c6cd). | 2026-11-25 | Docs/StoryFieldPrototype.html | 근거 없음 |

## 성능 측정

| ID | 이름 | 목적 | 방법 | 결과 | 바뀐 것 | 날짜·커밋 | 근거 | 표시 |
|---|---|---|---|---|---|---|---|---|
| P01 | 걷는 맵 화면 삼각형 수와 그리기 횟수 | 휴대폰 목표(화면 삼각형 8만, 그리기 100회 안쪽)에 드는지 확인한다. | 에디터 Play에서 화면에 보이는 렌더러의 삼각형을 합산. 에디터 통계로 한 프레임 전체 패스도 확인. | 본 패스 약 9.5만으로 목표 초과. 맵 약 1.6만, 바깥 풍경 최대 1.65만, 기존 주인공 모델 5.5만, 대상 인물 약 1만. 그리기 약 23회. 에디터 전체 패스는 그리기 97회, 삼각형 43.9만. 수치는 작업 보고에만 있고 저장소에는 기록이 없다. | 맵은 구역·재질별로 메시를 합치고 바깥 집과 나무는 인스턴싱했다 (fb9d48f, f4318dd). 초과분은 기존 주인공 모델이라 손대지 않았다. | 2026-11-25 fb9d48f, f4318dd | Assets/Game.Client/Field/FieldWorld.cs; Assets/Game.Client/Field/FieldBackdrop.cs | 근거 없음 |
| P02 | 실기기 성능과 조작 | Android 실기기에서 프레임과 조작을 확인한다. | 하지 않았다. | 측정 없음. 포트폴리오 정리 문서에도 "확인 못 함"으로 적혀 있다. | - | - | Docs/Portfolio/portfolio_notes.md (8장 10번) | 근거 없음 |

## 테스트로 발견해 고친 문제

| 문제 | 어떻게 찾았나 | 고친 내용 | 커밋 | 관련 항목 |
|---|---|---|---|---|
| 플레이어 선(cm)과 AI 선(캔버스 단위)의 단위가 달라 찌르기 데미지가 늘 0이고 카운터가 성공하지 않음 | 슬롯 1 무공과 무작위 무공으로 전 스테이지를 계산 | 선을 cm로 통일, AI 무공을 플레이어 틀에서 생성, StrokeUnitsTests 추가 | 41be5c8 | B01, B02, B03, A02 |
| 단위를 맞춘 뒤 무작위 무공의 승률이 평균 30.0%로 낮음 | 정렬 후 시뮬레이션 | 전투력 도입, 권장 전투력 표(스테이지마다 5%), 적 전투력=권장÷1.8. 이 측정이 직접 원인이었다는 것은 추정 | 41be5c8 | B03, B05 |
| 상대 캐릭터의 왼발이 Idle에서 6.6~8.9cm 뜸 | 발별 높이 측정 | 상대별 Idle·Guard 클립을 다시 구움 | e5fa0e6 | M02 |
| 2-5 연전의 난이도가 정해지지 않음 | 가운데 적 전투력을 바꿔 가며 전승 확률 탐색 | 적 전투력 0.574 / 0.638 / 0.701 (전승 80.7%) | a398cd7 | B07 |
| 1-7 상대 외형, 1-4에서 무공이 없으면 진행이 막힘, 2-5 연전에서 판마다 무공을 다시 고름 | 스토리 진행 확인 (추정) | 1-7은 흑의검객 모델, 1-4도 시작 무공 사용, 연전은 첫 판에 고른 무공으로 끝까지 | c71977d | M07, B10 |
| 먹선 시트가 전투 화면의 턴 표시를 가림 | 병합 후 확인 | 시트 머리에 턴 표시 줄 추가 ("1턴 / 10", 연전은 "1/3 · 1턴 / 10") | d181a84 | M08, A10 |
| 주인공 외형이 장 중간에 바뀜 (클리어 수 5, 10 기준) | 병합 후 확인 | 외형 표가 장 이름을 갖고, 바뀌는 시점을 스토리 데이터의 2-1, 3-1 위치에서 읽음 | d181a84 | M08, A11 |
| 걷는 맵의 터치 레이어에 CanvasRenderer가 없어 실제 터치 판정에서 예외 | 걷는 맵 진행 확인에서 화면 판정을 그대로 태움 | CanvasRenderer 추가 | 9e10765 | M09 |
| 클리어한 표식 1.8m 안을 누르면 모두 표식 쪽으로 끌려감 | 방해물 뒤 열 곳 누르기 | 클리어한 표식은 0.9m 안만 잡도록 변경, 테스트 1개 추가 | 9e10765 | M09, M10, A14 |
| 프로토타입의 눌러 이동이 방해물에 막혀 멈춤 | 프로토타입 주행 조사 (저장소 근거 없음) | 맵 데이터에서 내비메시를 만들어 돌아가는 길을 찾게 함 | c03c6cd | M11, A14 |

## 근거 없음 또는 추정으로 표시한 항목

| ID | 이름 | 표시 |
|---|---|---|
| A01 | 결정론 기반 (난수·정수 수학) | 추정 |
| B02 | 단위 정렬 중간 측정 | 추정 |
| B03 | 단위 정렬 완료 후 측정 | 추정 |
| B04 | 전투력 공식 비교 시뮬레이션 | 근거 없음, 추정 |
| B06 | 스토리 전투 11개 권장 전투력 검증 | 추정 |
| B08 | 패배 전용 전투 검증 (1-7, 2-2) | 추정 |
| B09 | 같은 전투력, 다른 내공·외공 배분 | 추정 |
| B11 | 선이 닿는 비율 | 근거 없음(일부) |
| B12 | 찌르기의 데미지 비중 | 근거 없음 |
| B13 | 1부 진행 속도 추정 | 근거 없음, 추정 |
| M02 | 상대 캐릭터 발 높이 측정 | 근거 없음(일부) |
| M03 | 단위 정렬 후 화면 확인 | 추정, 근거 없음 |
| M04 | 전투력 표시 확인 | 추정, 근거 없음 |
| M05 | 캐릭터 화면 확인 | 추정, 근거 없음 |
| M06 | 먹선 대결 연출 확인 (3차례) | 추정, 근거 없음 |
| M07 | 1부 스토리 전 스테이지 진행 캡처 | 추정, 근거 없음 |
| M08 | 브랜치 병합 후 확인 | 근거 없음(일부) |
| M11 | 걷는 맵 프로토타입 주행 조사 | 근거 없음 |
| P01 | 걷는 맵 화면 삼각형 수와 그리기 횟수 | 근거 없음 |
| P02 | 실기기 성능과 조작 | 근거 없음 |

## 캡처 위치

캡처는 복사하지 않았다. 아래 폴더에 그대로 있다. 이 폴더들과 측정 로그(Docs 아래 txt)는 git에 올라가 있지 않고 작업 PC에만 있다. git에 있는 것은 Docs/Story/part1script.md와 Docs/StoryMapPrototype.html뿐이다.

| 폴더 | 장수 | 내용 |
|---|---|---|
| Docs/Portfolio/Captures/ | 31 | 전 화면 (2026-11-20) |
| Docs/StrokeAlignment/ | 8 | 단위 정렬 후 화면 |
| Docs/CombatPower/ | 13 | 전투력 표시 |
| Docs/CharacterInfo/ | 30 | 캐릭터 화면 |
| Docs/BattleInkDuel/, v2/, v3/ | 48, 100, 76 | 먹선 대결 연출 1~3차 |
| Docs/Story/captures/ | 85 | 1부 스토리 전 스테이지 |
| Docs/MergeVerification/ | 41 | 병합 후 확인 |
| Docs/StoryField/ | 8 | 걷는 맵 1장 |
