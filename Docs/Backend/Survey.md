# 백엔드 이전 사전 조사 (2026-11-27)

게임 코드, 씬, 에셋은 바꾸지 않았다. Play는 쓰지 않았다. 조사용 콘솔 프로젝트는 `Temp/SimProbe`(저장소 밖)에 두었다.

## 요약

- **Game.Sim은 서버로 그대로 옮길 수 있다.** 엔진 참조 금지가 켜져 있고, Unity 참조는 0곳이다. float와 double도 쓰지 않는다. 의존성은 .NET 기본 라이브러리뿐이다.
- **Unity 밖에서 빌드와 실행이 된다.** .NET 9 콘솔에서 소스를 링크해 경고·오류 없이 빌드됐다. 같은 100판을 Unity와 비교한 결과는 바이트 단위로 같았다(SHA-256 일치).
- **막는 것은 신뢰 경계다.** 결과를 클라이언트가 정하고, 세이브가 기기의 평문 JSON이며, 무공 파일의 판정 수치를 그대로 믿는다. 기기 시계도 하루 한 번 단련에 쓰인다.

## 1. Game.Sim의 독립성

### asmdef
`Assets/Game.sim/Game.sim.asmdef`

| 설정 | 값 |
|---|---|
| `noEngineReferences` | **true** (UnityEngine 참조 금지) |
| `references` | 없음 |
| `precompiledReferences` | 없음 |
| `includePlatforms` / `excludePlatforms` | 없음 / 없음 |
| `autoReferenced` | true |

### UnityEngine·UnityEditor 참조
없다. 51개 파일(3,018줄)에서 `UnityEngine`, `UnityEditor`, `using Unity`를 찾은 결과는 0건이다.

### float·double
- 타입으로 쓰는 곳: 0곳. 실수 리터럴(`1.5f`, `2.0`)과 `decimal`도 0곳.
- 나오는 곳은 주석 4곳뿐이다(`Fixed.cs`, `FixedTrig.cs`, `JsonReader.cs`, `TechniqueJsonSerializer.cs`). 모두 "float를 쓰지 않는다"는 설명이다.
- 고정소수점 `Fixed`(long, `Fixed.Scale` 배율), 정수 제곱근(`IntegerMath`), 표로 된 삼각함수(`FixedTrig`)를 쓴다.
- 승패·데미지 영향: 해당 없음(실수 계산 없음).
- 클라이언트 경계: `StrokeInputController`가 화면의 float 좌표를 cm 단위 `StrokePoint`(long)로 바꾼다. 이후 전부 정수다. 같은 손놀림도 기기 해상도에 따라 정수 좌표가 조금 다를 수 있다. 그래도 저장된 무공(정수 좌표)으로 싸우므로 승패의 결정성에는 영향이 없다.

### 결정성을 해칠 수 있는 API
- `System.Random`, `DateTime`, `Environment.TickCount`, 스레드: 0곳. 난수는 `DeterministicRng`(시드 기반)뿐이다.
- `GetHashCode`: `Fixed.GetHashCode` 정의 1곳. 계산에는 쓰이지 않는다.
- `Dictionary`: JSON 읽기(`JsonReader`)의 객체 표현에만 쓰고, 키로 꺼내기만 한다. 순회 순서에 기대는 곳은 없다.
- 숫자↔문자열: 모두 `CultureInfo.InvariantCulture`다.

### 의존하는 어셈블리·패키지
`System`, `System.Collections.Generic`, `System.Globalization`, `System.Text`뿐이다. 다른 asmdef나 Unity 패키지는 없다.

## 2. Unity 밖에서 실행해 보기

### .NET SDK
설치되어 있다: 5.0.416, 9.0.311, 10.0.401(기본). 새로 설치하지 않았다.

### 빌드
- `Temp/SimProbe/SimProbe.csproj`: `net9.0`, `LangVersion 9.0`(Unity 6과 같은 C# 9), `InvariantGlobalization`.
- `<Compile Include="..\..\Assets\Game.sim\**\*.cs" Link=... />`로 소스를 복사하지 않고 링크했다.
- 결과: **경고 0, 오류 0.** 고칠 것이 없었다.

### 100판 비교

| 항목 | 값 |
|---|---|
| 대전 | 100판. A·B 모두 `AiTechniqueGenerator.Generate(난이도, 시드)`로 만든 무공 |
| 시드 | A = `0x5EED0000 + 2i`, B = A + 1 |
| 난이도 | A = i mod 3, B = (i / 3) mod 3 (9가지 조합이 모두 11~12판) |
| 능력치 | A·B 모두 100~499 사이에서 판마다 다르게 |
| 판마다 기록 | 승패, 최종/최대 체력, 턴마다 (A 동작, B 동작, A가 받은 피해, B가 받은 피해, 판정 이유, 남은 체력), A 무공 JSON의 FNV-1a 해시와 길이, JSON 왕복 후 같은 결과인지 |
| Unity | Unity 6000.3.24f1 에디터(Mono), RunCommand로 EditMode에서 실행 |
| .NET | .NET 9.0.13 |
| 결과 | **두 파일이 바이트 단위로 같음** (SHA-256 `6ed49834…ae2627`, 100줄, 901턴) |
| 승패 분포 | A 승 51, B 승 49, 무승부 0 |
| JSON 왕복 | 100판 모두 저장→불러오기 뒤 같은 결과, 10턴 모두 빌더에 들어감 |

- 갈라지는 곳: 없음.
- 확인하지 못한 것: 실제 안드로이드 빌드(IL2CPP) 위의 실행. 정수 연산뿐이라 위험은 낮다. 출시 전에 기기에서 같은 100판을 돌려 해시를 맞춰 보길 권한다.

## 3. 세이브 데이터

모두 `SaveLocation.Root`(기본 `Application.persistentDataPath`, 확인용 세이브일 때 `Temp/VerifySave`) 아래의 평문 UTF-8 JSON이다. 서명이나 암호화는 없다.

| 저장소 | 파일 | 형식 (스키마 위치) | 크기(지금 세이브) | 저장 시점 |
|---|---|---|---|---|
| 진행도(옛 스테이지) | `progress.json` | `{version, highestClearedStage}` (Game.Sim `ProgressJsonSerializer`) | 48B | **지금은 아무도 읽거나 쓰지 않음.** `ProgressStore`를 부르는 코드가 없다. 스토리 지도로 바뀌기 전의 흔적 |
| 스토리 | `storymap.json` | `{version:2, cleared, answers[4], ending, endingCleared}` (Game.Client `StoryProgressJson`, `UnityEngine.JsonUtility` 사용) | 164B | 스테이지를 처음 끝냈을 때(`StoryMapController.OnStageFinished`), 진행 초기화 버튼 |
| 단련 | `cultivation.json` | `{version, externalPower, internalPower, lastTrainingDate(YYYYMMDD)}` (Game.Sim `CultivationJsonSerializer`) | 99B | 하루 한 번 단련 버튼(`CultivationScreenController`, `CharacterInfoScreenController`) |
| 비무 전적 | `pvp_record.json` | `{version, wins, losses, draws}` (Game.Sim `PvpJsonSerializer`) | 61B | 비무 재생이 끝나거나 닫힐 때(`LocalFakePvpBackend.ReportResult`) |
| 무공 슬롯 | `technique_slot_1~5.json` | `{version, steps[10]: {turnIndex, isCounter, strokeType, 길이·방향 또는 면적, rawPoints[24]{x,y}, 비전}}` (Game.Sim `TechniqueJsonSerializer`) | 슬롯당 7.7~9.4KB (조사 100개: 8,816~9,392B) | 무공 제작의 저장·삭제(`TechniqueSlotPanel`) |
| 소리 설정 | `audio_settings.json` | `JsonUtility` 직렬화 (Game.Client `AudioSettingsData`) | 90B | 설정 팝업에서 바꿀 때 |

- 그 밖에 남은 파일: `technique_A.json.migrated`, `technique_B.json`, `technique_test.json`. 옛 파일이다. 슬롯으로 옮긴 뒤 남은 백업과 테스트 흔적.

### 서버에 둘 것 / 기기에만 둘 것 (제안)

| 데이터 | 제안 | 이유 |
|---|---|---|
| 스토리 진행 | 서버 | 비무 열림 조건(1부 완료), 외형, 전투력 기준이 여기에 달려 있다. 클라이언트가 보낸 "처음 클리어"를 서버가 판정해 기록한다 |
| 단련 수치·마지막 단련일 | 서버 | 전투력(스토리 전투의 체력·데미지)에 바로 들어간다. 날짜도 서버 시계로 정해야 한다(4절) |
| 비무 전적·순위 | 서버 | 다른 플레이어와 겨루는 값이다. 결과도 서버가 계산해야 한다(5절) |
| 무공 슬롯 | 서버(사본) + 기기(작업본) | 비무 상대로 쓰려면 서버에 있어야 한다. 제작 중인 미완성 슬롯은 기기에만 두어도 된다. 한 슬롯 약 9KB(압축 전) |
| 소리 설정 | 기기에만 | 기기별 취향이고 게임 결과와 무관하다 |
| `progress.json` | 옮기지 않음 | 쓰이지 않는다. 지울지는 따로 정한다 |

## 4. 기기 시계 의존

| 위치 | 쓰는 것 | 용도 |
|---|---|---|
| `Game.Client/Cultivation/CultivationStore.Today()` | `DateTime.Now`(기기 로컬 시간대) → YYYYMMDD 정수 | 하루 한 번 단련 |

- Game.Sim, 그리고 Game.Client의 다른 곳에는 기기 시계를 쓰는 곳이 없다(`DateTime.Now/Today/UtcNow`, `DateTimeOffset`, `Environment.TickCount`를 찾음). Unity의 `Time.*`은 연출용이다.
- **우회된다.**
  - 규칙이 `LastTrainingDate == today`(같은 날인지)뿐이다. 시계를 아무 날짜로 바꾸면 앞이든 뒤든 다시 단련할 수 있다. 하루씩 바꿔 가며 무제한으로 할 수 있다.
  - 시간대를 바꿔도 같은 날 두 번 할 수 있다.
  - `cultivation.json`은 평문이라, 숫자를 직접 고쳐도 받아들인다(0~`int.MaxValue`).
- 서버에서는 마지막 단련 시각을 서버 시계(UTC와 정해진 기준 시간대)로 기록해야 한다. 그리고 "다음 날"을 서버가 판정해야 한다.

## 5. 비무 구조

### 지금 흐름 (전부 기기 안)
1. 비무 탭에서 슬롯을 고른다(`StageSelectController.PlayPvpWithSlot`). 1부 완료 전에는 잠겨 있고, 이 잠금도 클라이언트 규칙이다.
2. 상대: `IPvpBackend.FetchRandomOpponent()`. 지금 구현인 `LocalFakePvpBackend`는 고정 시드 10개(쉬움 3, 보통 4, 어려움 3)로 만든 AI 무공 중 하나를 `UnityEngine.Random`으로 고른다. 직전 상대는 제외한다.
3. 판정: `BattleMatchups.Sparring` → `BattleSimulator.Simulate(내 무공, 상대 무공, 기본 능력치, 기본 능력치)`. 비무는 양쪽 모두 100/100이라 단련 수치가 들어가지 않는다.
4. 전적: 재생이 끝나거나 닫히면 `ReportResult(승패)`가 `PvpRules`로 갱신해 `pvp_record.json`에 쓴다. 클라이언트가 계산한 승패만 보고한다.

- 서버로 바꿀 자리는 이미 있다: `IPvpBackend`(상대 가져오기, 결과 보고, 전적 읽기). 다만 보고 형태가 "승패"라서, 서버가 결과를 계산하도록 바뀌어야 한다.

### 다른 플레이어의 무공을 상대로 쓰려면
- 필요한 것: 상대 무공 한 벌(10턴)의 `TechniqueJsonSerializer` JSON 한 개. 지금 비무는 기본 능력치로만 싸우므로 능력치는 필요 없다. 능력치를 반영한다면 `CombatStats`(내공, 외공) 두 정수가 더 필요하다.
- 크기: 약 9KB(조사 100개 8.8~9.4KB, 실제 슬롯 7.7KB). 턴마다 `rawPoints` 24개(x, y는 long)가 대부분이다. gzip이나 이진 형식으로 줄일 여지가 크다.
- 표시용: 상대 번호와 강도(`PvpOpponentInfo`). 실제 서버라면 닉네임 등.

### 전투의 무작위 시드
- **전투 자체에는 시드가 없다.** `BattleSimulator.Simulate`는 입력(두 무공과 능력치)만의 순수 함수다.
- 시드가 쓰이는 곳은 AI 무공 만들기뿐이다: `AiTechniqueGenerator.Generate(난이도, ulong 시드)`. 시드는 다음에 상수로 들어 있다:
  - `StageCatalog`(스테이지별)
  - 스토리 전투(`aiStage`가 `StageCatalog`를 가리킴)
  - 가짜 비무 상대(`LocalFakePvpBackend.PoolDefinitions`)
- 서버가 시드를 정해 줄 수 있는 구조다. 시드 하나로 무공이 정해지고, 그 무공과 능력치로 결과가 정해진다. 서버가 (난이도, 시드)나 무공 JSON 자체를 내려 주고, 결과는 서버가 같은 코드로 다시 계산하면 된다. 100판 비교에서 Unity와 .NET이 같은 결과를 냈다.
- 상대를 고르는 일(`UnityEngine.Random`)만 시뮬레이션 밖에 있다. 서버로 옮기면 서버가 고른다.

## 서버 이전을 막는 문제 (심각도 순)

1. **결과를 클라이언트가 정한다(높음).** 비무는 클라이언트가 계산한 승패만 보고하고, 스토리 클리어도 클라이언트가 기록한다. 서버가 같은 `BattleSimulator`로 다시 계산해야 한다. 그러려면 서버가 양쪽 무공과 능력치를 받아야 한다. `IPvpBackend.ReportResult(승패)`는 "내 무공 + 상대 ID를 보내고 결과를 받는" 형태로 바뀌어야 한다.
2. **무공 파일의 판정 수치를 그대로 믿는다(높음).** `TechniqueJsonSerializer`는 `strokeType`, 길이·방향, 찌르기 면적을 저장된 값 그대로 읽는다. `rawPoints`로 다시 계산하지 않는다. 찌르기 데미지는 `sqrt(면적) / 나눔수`이고 상한이 없어, 면적을 크게 적으면 한 턴에 이길 수 있다. 시뮬레이터는 10턴 순서와 비전 조합만 검사한다. 카운터 2회 제한, 비전의 내공 비용, 획 길이 상한(입력 쪽에서만 막음), 판정과 점의 일치는 검사하지 않는다. 서버는 받은 무공을 다음처럼 검증해야 한다.
   - `rawPoints`로 `StrokeAnalyzer`를 다시 돌려 판정을 새로 만든다(Game.Sim에 있으므로 가능).
   - `TechniqueBuilder` 규칙(카운터 수, 내공 비용)을 다시 적용한다.
   - 좌표 범위와 길이 상한(`StrokeUnits`)을 검사한다.
3. **세이브가 기기의 평문 JSON이다(높음).** 단련 수치(0~`int.MaxValue` 허용), 스토리 진행, 전적을 파일 편집으로 바꿀 수 있다. 서버에 둘 값(3절)은 서버가 원본이어야 한다.
4. **단련이 기기 시계를 쓴다(중간).** 날짜를 바꾸면 무제한 단련할 수 있다(4절). 서버 시계로 판정해야 한다.
5. **스토리 규칙과 데이터가 Game.Client에 있다(중간).** `StoryBook.Parse`와 `StoryProgressJson`이 `UnityEngine.JsonUtility`를 써서 서버에서 그대로 빌드되지 않는다. 진행 규칙(`StoryProgressRules`)과 상대 능력치(`StoryStage.EnemyStats`)도 Game.Client에 있다. 서버가 스토리 전투와 클리어를 검증하려면 이 부분을 엔진 없는 어셈블리로 옮겨야 한다. 규칙 자체는 이미 엔진을 쓰지 않는다.
6. **기기마다 실제 런타임 확인이 없다(낮음).** 에디터(Mono)와 .NET 9는 같았지만 IL2CPP 안드로이드 빌드는 돌려 보지 않았다. 정수 연산뿐이라 위험은 낮다.
7. **쓰이지 않는 저장소가 남아 있다(낮음).** `progress.json`/`ProgressStore`와 옛 무공 파일. 서버 스키마를 정할 때 빼고, 정리할지 따로 정한다.

## 재현

- `Temp/SimProbe/`(저장소 밖): `SimProbe.csproj`, `ProbeCore.cs`, `Program.cs`, 결과 `dotnet_results.txt`와 `unity_results.txt`.
- .NET: `dotnet build -c Release` 뒤 `dotnet bin/Release/net9.0/SimProbe.dll`.
- Unity: `ProbeCore` 본문을 RunCommand에 붙여 넣어 실행한다.
