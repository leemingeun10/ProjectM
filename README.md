# 劍路 (검로)

**손가락으로 그은 선이 검술이 되는 무협 자동 전투 게임.** 선을 그어 무공을 짓고, 그 무공으로 이야기 속 적과 다른 플레이어의 무공에 맞선다.

<p>
  <img src="Docs/readme/03_lobby.jpg" width="200" alt="로비">
  <img src="Docs/readme/18_workshop_drawing.jpg" width="200" alt="무공 제작">
  <img src="Docs/readme/19_battle_turn.jpg" width="200" alt="전투">
  <img src="Docs/readme/08_ch1_map.jpg" width="200" alt="1장 걷는 맵">
</p>

> 스크린샷은 2026-11-27에 에디터에서 찍었다. 0.2.0의 새 주인공 모델과 1장 일러스트가 나오기 전 화면이다.

## 다운로드

**[geomro-0.2.0.apk 받기](https://github.com/leemingeun10/ProjectM/releases/download/v0.2.0/geomro-0.2.0.apk)** · [모든 릴리스](https://github.com/leemingeun10/ProjectM/releases)

| 항목 | 내용 |
|---|---|
| 버전 | 0.2.0 (버전 코드 2) |
| 지원 환경 | 안드로이드 7.1 이상(API 25), ARM64 기기, 세로 화면 |
| 크기 | 약 70.5MB |
| 앱 이름 | 설치하면 앱 목록에 **ProjectM**으로 보인다 |

### 설치 방법
1. 휴대폰에서 위 링크를 눌러 APK를 받는다. PC에서 받았다면 USB나 메신저로 휴대폰에 옮긴다.
2. 받은 파일을 연다. "알 수 없는 앱 설치"를 허용할지 물으면 **설정**을 눌러 그 앱(브라우저나 내 파일)에 **이 출처 허용**을 켠다.
   - 기종에 따라 설정 > 애플리케이션 > (브라우저 또는 내 파일) > 알 수 없는 앱 설치, 또는 설정 > 보안 > 알 수 없는 출처에 있다.
3. 뒤로 돌아가 **설치**를 누른다.
4. Play 프로텍트가 "확인되지 않은 앱"이라고 경고하면 **세부정보 > 무시하고 설치**를 누른다. 스토어에 올리지 않은 테스트 빌드라서 나오는 경고다.
5. 0.1.0이 깔려 있다면 지우지 말고 그 위에 덮어 깐다. 기기 세이브가 남는다.

자세한 설치 방법과 휴대폰 확인 목록은 [Docs/Build/AndroidTest.md](Docs/Build/AndroidTest.md)에 있다.

## 게임 소개

### 핵심 경험
화면에 선을 그으면 그 궤적이 그대로 한 턴의 초식이 된다. 그냥 그은 선은 **베기**, 스스로 닿아 닫힌 선은 **찌르기**, 따로 켜는 **카운터**는 열 턴 중 두 번만 쓸 수 있다. 열 턴을 채워 무공 하나를 만들면 전투는 자동으로 진행되고, 두 사람의 검로가 겹치는 자리에서 판정이 난다.

```
선 긋기(무공 제작) → 저장 → 10턴 자동 전투 → 이야기 진행 · 단련 · 비무
```

### 주요 기능
| 기능 | 내용 |
|---|---|
| 무공 제작 | 그리기 틀 안에 열 턴의 선을 긋는다. 획 길이는 12cm까지다. 정해진 모양(예: 삼각형인 삼재검법)을 그리면 숨은 비전으로 인식한다. 슬롯 다섯 개에 저장한다. |
| 먹선 대결 | 매 턴 두 사람의 선이 한지 위에 먹으로 그려지고, 선이 닿은 자리에 먹이 튀며 "끊김" 같은 판정 글자가 찍힌다. 그 결과대로 3D 인물이 베고 찌르고 막는다. |
| 걸어 다니는 스토리 맵 | 1장 양양의 다리 밑, 2장 야곡, 3장 화산을 직접 걸어 다니며 인물에게 다가가 스테이지를 시작한다. 1부는 서장, 본편 21개 스테이지, 그리고 세 번의 선택에 따라 갈리는 종장 셋 중 하나로 되어 있다. |
| 단련 | 하루 한 번 내공과 외공을 단련해 전투력을 올린다. 결과는 서버가 정한다. |
| 비무 | 다른 플레이어가 올린 무공과 겨룬다. 승패는 서버가 같은 전투 코드로 다시 계산해 정한다. 상대가 없으면 AI 무인이 대신 나온다. |
| 사운드 | 배경음, 환경음, 효과음, UI 네 채널을 따로 조절한다. 칼 대신 목검과 붓 소리로 만든 전투음을 쓴다. |
| 계정 | 처음에는 게스트로 시작하고, 아이디와 비밀번호를 연결하면 다른 기기에서도 진행을 이어받는다(클라우드 세이브). |

## 스크린샷

| | | | |
|---|---|---|---|
| <img src="Docs/readme/01_title.jpg" width="180" alt="타이틀"> | <img src="Docs/readme/03_lobby.jpg" width="180" alt="로비"> | <img src="Docs/readme/08_ch1_map.jpg" width="180" alt="1장 맵"> | <img src="Docs/readme/18_workshop_drawing.jpg" width="180" alt="무공 제작"> |
| 타이틀 | 로비 | 1장 걷는 맵 | 무공 제작(선 긋기) |
| <img src="Docs/readme/19_battle_turn.jpg" width="180" alt="전투"> | <img src="Docs/readme/21_battle_verdict.jpg" width="180" alt="판정"> | <img src="Docs/readme/23_cultivation.jpg" width="180" alt="단련"> | <img src="Docs/readme/26_pvp_card.jpg" width="180" alt="비무"> |
| 전투(검로 교차) | 먹선 판정 "끊김" | 단련 | 비무 상대 찾기 |

## 기술 하이라이트

### 결정론 전투 시뮬레이션
비무는 상대의 무공 데이터를 받아 각 기기에서 전투를 재생하고, 서버도 같은 전투를 계산한다. 결과가 조금이라도 다르면 승패가 뒤집히므로 전투 코드를 결정론적으로 만들었다.
- `Game.Sim`은 UnityEngine을 참조할 수 없게 분리했다(`noEngineReferences`). float 대신 고정소수점과 정수 연산을 쓰고, 난수는 시드 기반 RNG만 쓴다.
- 같은 100판을 Unity와 .NET 9 콘솔에서 돌려 결과가 바이트 단위로 같았다(SHA-256 일치). 근거: [Docs/Backend/Survey.md](Docs/Backend/Survey.md)
- 개발 빌드의 설정 > 진단에는 같은 100판을 기기에서 돌려 에디터 해시와 비교하는 검사가 들어 있다.

### 데이터로 정한 난이도
감으로 정하지 않고 시뮬레이션으로 정했다. 각 스테이지의 권장 전투력은 1.0에서 시작해 5%씩 오르고, 적 전투력은 권장값을 1.8로 나눈 값이다. 이 값으로 실제 전투 코드에 무작위 무공 2,000개를 돌려 확인했다.
- 권장 전투력에서 스토리 전투 11개의 평균 승률은 76.4%(69.5~87.0%)다.
- 세 판을 내리 이겨야 하는 2-5 연전은 세 판 전승 확률이 80%가 되도록 적 전투력을 찾았다(80.7%).
- 지도록 쓰인 1-7과 2-2는 전투력 1.0에서 승률이 1.1%, 2.3%다.
- 근거: [Docs/TestReport/TestReport.md](Docs/TestReport/TestReport.md)의 B05~B08

### 서버 판정 비동기 비무 (Unity Gaming Services)
- Cloud Code 모듈(`Server/CloudCode`)이 `Game.Sim` 소스를 그대로 링크해, 클라이언트와 같은 코드로 전투를 다시 계산한다.
- 출전 무공 풀은 클라이언트가 읽거나 쓸 수 없는 Private 데이터에, 전적과 단련 수치는 클라이언트가 읽기만 할 수 있는 Protected 데이터에 둔다.
- 서버는 올라온 무공을 다시 검사한다. 예를 들어 12cm를 넘는 획을 넣어 조작한 슬롯은 거절한다.
- 근거: [Docs/Backend/P2/Report.md](Docs/Backend/P2/Report.md)

### 자동 테스트
- EditMode 테스트 케이스 **1,186개**, 실패 0(2026-12-03 실행, 건너뜀 5).
- 전투, 선 인식, 직렬화, 진행 규칙, 서버 호출(가짜 백엔드), UI 배치까지 다룬다. 정리: [Docs/TestReport/TestReport.md](Docs/TestReport/TestReport.md)

### 세이브 격리
- 테스트와 에디터 Play 확인은 확인용 세이브 폴더(`SaveLocation.VerifyRoot`)를 쓰므로, 실제 플레이어 세이브를 건드리지 않는다.
- 작업마다 세이브 폴더를 백업하고, 작업 전후 해시를 비교해 바뀌지 않았는지 확인했다.
- 서버 확인은 `verify` 인증 프로필로만 한다.

## 기술 스택
| 항목 | 내용 |
|---|---|
| 엔진 | Unity 6.3 LTS (6000.3.24f1), URP |
| 언어 | C# |
| 플랫폼 | Android (IL2CPP, ARM64) |
| 서버 | Unity Gaming Services: Authentication, Cloud Save, Cloud Code (C# 모듈) |
| 주요 패키지 | Input System, uGUI + TextMeshPro, AI Navigation(걷는 맵) |
| 테스트 | Unity Test Framework (EditMode) |

## 프로젝트 구조
```
Assets/
├── Game.sim/       전투 시뮬레이션, 선 분석, 무공 조합, 진행·단련·비무 규칙 (UnityEngine 참조 없음, 정수 연산)
├── Game.Shared/    클라이언트와 서버가 함께 쓰는 규칙 (비전 모양 판정, 비무 AI 풀)
├── Game.Client/    입력, 전투 재생과 연출, 스토리 맵, UI, 사운드, 온라인, 세이브
├── Game.Tests/     EditMode 테스트
└── Editor/         빌드 도구, 스토리 데이터 변환, 캐릭터 파이프라인, 배포 도구
Server/
└── CloudCode/      UGS Cloud Code 모듈 (단련, 비무 판정)
Docs/               설계, 작업 보고, 검증 기록, 빌드와 설치 안내
```

## 직접 빌드하기
1. Unity Hub로 **Unity 6000.3.24f1**을 Android Build Support(SDK, NDK, OpenJDK 포함)와 함께 설치한다.
2. 저장소를 받는다. 큰 파일은 Git LFS로 관리하므로 `git lfs install` 후 clone한다.
3. Unity로 프로젝트를 열고 플랫폼을 Android로 바꾼다.
4. 메뉴 **Tools > Build > 안드로이드 APK 만들기 (일반)** 또는 **(개발, 진단 포함)**을 누른다. 결과는 `Builds/Android/geomro-<버전>[-dev].apk`로 나온다.
   - 빌드 설정(IL2CPP, ARM64, 세로, 최소 API 25, Activity 진입점)은 메뉴가 알아서 맞춘다. 서명은 Unity 디버그 키를 쓴다.
- **Windows 사용자 폴더 이름이 한글일 때:** Gradle 캐시가 `C:\Users\<한글>\.gradle`에 있으면 네이티브 빌드 단계가 깨진다. 빌드 메뉴는 이때 `GRADLE_USER_HOME`을 영문 경로(`D:\ProjectM_Gradle`)로 옮기고, Gradle 문제가 났던 GameActivity 대신 Activity 진입점을 쓴다. D 드라이브가 없으면 `Assets/Editor/Build/AndroidTestBuild.cs`의 `GradleUserHome`을 바꾼다.
- 온라인 기능은 저장소 설정에 들어 있는 UGS 개발용 환경에 연결된다. 자기 UGS 프로젝트로 바꾸려면 Project Settings > Services에서 프로젝트를 연결하고 `Server/CloudCode` 모듈을 배포한다(Tools > Backend).

## 개발 방식
혼자 기획하고, 구현은 AI 코딩 에이전트와 함께 했다.
- **Claude Code + Unity MCP:** 에이전트가 코드를 쓰고, 에디터 안에서 C# 명령으로 테스트를 돌리고, Play 모드를 한 프레임씩 진행하며 화면을 찍어 결과를 확인했다.
- **작업 규칙(`CLAUDE.md`):** 한 번에 기능 하나만 작업하고, `Game.Sim`에 로직을 넣으면 테스트를 함께 쓰며, 끝날 때마다 테스트와 콘솔 오류를 확인해 보고한다.
- **안전장치:**
  - 파일 삭제, 씬과 프리팹 대량 수정, ProjectSettings 수정은 먼저 확인을 받는다.
  - 유료 AI 생성은 비용 상한을 미리 정하고, 견적을 먼저 받는다.
  - 기능마다 브랜치를 따로 만들고 단계마다 커밋한다.
  - 세이브는 백업하고 해시로 비교한다(위 "세이브 격리").
  - 근거가 없는 숫자는 "근거 없음"으로 표시한다(테스트 보고서 참고).

## 알려진 한계
- **일러스트:** 서장과 1장에만 들어 있다. 2장, 3장, 종장의 컷 화면은 "일러스트 자리" 임시 표시로 나온다.
- **서버:** UGS 개발용(development) 환경이다. 데이터가 초기화될 수 있고, 첫 서버 호출은 콜드 스타트로 느릴 수 있다.
- **전투 외형:**
  - 전투 무대는 저잣거리, 연무장, 화산 세 가지이고, 종장은 3장 무대를 그대로 쓴다.
  - 장마다 달라지는 주인공 외형은 같은 모델에 색만 바꾼 것이다.
  - AI로 만든 적 모델 일부는 옷 틈으로 뒤가 비쳐 보인다.
- **배포 형태:** 스토어에 올리지 않은 테스트 빌드다. 디버그 키로 서명했으므로, 다른 PC에서 만든 빌드끼리는 덮어 깔 수 없다.
- **기기 확인:** 휴대폰 확인 목록([Docs/Build/AndroidTest.md](Docs/Build/AndroidTest.md))의 결과 칸은 아직 비어 있다.

## 크레딧과 라이선스
- **글꼴:** Noto Sans KR, Noto Serif KR(Google), 나눔손글씨 붓(NAVER). 모두 SIL Open Font License 1.1이고, 라이선스 전문은 각 글꼴 폴더의 `OFL.txt`에 있다.
- **Adobe Mixamo:**
  - 동작: Idle, Guard, Slash, Thrust, Walking, Great Sword Idle
  - 기준 인형: `Character_TPose`
  - 단련 동작 일부는 손으로 키를 잡아 만들었다.
- **AI 생성 에셋:** 다음은 Unity AI(Unity 에디터의 생성 도구)로 만들었다.
  - 스토리 컷 일러스트
  - 효과음, 환경음, 배경음
  - 주인공과 적의 3D 모델(메시와 리깅)
- **화면 구조 참고:** 로비와 하단 탭의 화면 구조는 「승리의 여신: 니케」를 참고했다. 그림, 글꼴, 에셋은 가져오지 않았다.
- **코드:** 저장소에 아직 라이선스 파일이 없다. 따로 정하기 전까지 코드와 에셋의 재사용 권한은 주어지지 않는다.
