# 안드로이드 빌드 결과 0.2.0 (2026-12-02)

브랜치 `build/apk-0.2`. 버전 0.2.0, 버전 코드 2(0.1.0은 1). 같은 패키지·같은 디버그 키라 0.1.0 위에 덮어 깔린다.

| 항목 | 일반 빌드 | 개발 빌드 |
|---|---|---|
| APK | `D:\ProjectM\Builds\Android\geomro-0.2.0.apk` | `D:\ProjectM\Builds\Android\geomro-0.2.0-dev.apk` |
| 크기 | 70.5MB (73,910,275 바이트) | 81.5MB (85,438,015 바이트) |
| 빌드 옵션 | 없음(개발 빌드·프로파일러 끔) | Development + ConnectWithProfiler |
| 빌드 시간 | 10분 45초 | 9분 49초 |
| 경고 / 오류 | 1 / 0 | 1 / 0 |
| boot.config | `wait-for-native-debugger=0`만 | `profiler-enable=1`, `player-connection-wait-timeout=-1` |
| 진단(DeterminismProbe, DiagnosticsPopup, DevOverlay, 에디터 해시) | 없음 | 있음 |

경고는 두 빌드 모두 지난번과 같은 하나다: "Diagnostics Data is enabled, and it requires Debug Symbols ..."(크래시 보고의 기호 설정 안내, 결과물에 영향 없음).

## 빌드에 들어가지 않은 것 (IL2CPP 메타데이터 문자열로 확인, 두 빌드 모두)
- 없음: `CloudCheckTool`, `CloudCodeDeployTool`, `AndroidTestBuild`, `HeroGrip`, `AiAccountProbe`, `ProjectM.VerifySaveRoot`, `ProjectM.ForceOffline`, `EditorSessionKey`.
- 있음: `AuthProfileRules`, `LeftHandOnGrip`, `CharacterInfoLayout`(이번 버전의 게임 코드).

## 크기 차이 (지난 70.7MB 개발 빌드와 비교)
- 같은 종류(개발 빌드)끼리: 70.7MB → 81.5MB, **+10.8MB**. 네이티브 라이브러리는 그대로(libil2cpp 24.1MB, libunity 14.9MB)이고, 늘어난 것은 에셋(`sharedassets0` 조각)이다.
  - 1장 컷 일러스트: `Assets/StoryArt` 19개, 8.78MB
  - 새 주인공 모델: `Assets/CharacterArt/Generated/Hero` 15개, 3.79MB(노멀 맵 1.33MB, 세 장 외형 색 각 0.60MB, 메시)
  - Great Sword Idle 클립 0.02MB
- 일반 빌드는 70.5MB로 지난번과 거의 같다. 에셋은 늘었지만, 개발 빌드가 아니라 네이티브 라이브러리가 작아졌기 때문이다(libil2cpp 24.1 → 20.8MB, libunity 14.9 → 9.9MB, 압축 후).

## 큰 에셋 상위 10개 (두 빌드 같음, 빌드 보고서의 압축 후 크기)
| 크기 | 에셋 |
|---|---|
| 13.41MB | Assets/Fonts/NotoSerifKR/NotoSerifKR-Bold.ttf |
| 5.89MB | Assets/Fonts/NotoSansKR/NotoSansKR-Regular.ttf |
| 5.88MB | Assets/Fonts/NotoSansKR/NotoSansKR-Bold.ttf |
| 3.40MB | Assets/Fonts/NanumBrushScript/NanumBrushScript-Regular.ttf |
| 2.60MB | Assets/CharacterArt/Character_TPose.fbx |
| 1.33MB | Assets/CharacterArt/Generated/BlackSwordsman_V2/Enemy/BlackSwordsman_V2_Normal_Enemy.png |
| 1.33MB | Assets/CharacterArt/Generated/PlumSwordsman_V2/Enemy/PlumSwordsman_V2_Normal_Enemy.png |
| 1.33MB | Assets/CharacterArt/Generated/Ronin_V2/Enemy/Ronin_V2_Normal_Enemy.png |
| 1.33MB | Assets/CharacterArt/Generated/Hero/Hero_Normal.png (새로 들어옴) |
| 1.19MB | Built-in Texture2D: Splash Screen Unity Logo |

## 빌드 전 점검
- EditMode 전체: 1186 통과, 0 실패, 5 건너뜀. 결정론 에디터 해시 테스트(`TheEditorsHash_IsTheOneTheBuildCarries`) 통과, 해시 `6ed49834…45ae2627` 그대로.
- 커밋하지 않은 Unity 자동 변경(그대로 두었고 커밋하지 않음):
  - URP `Mobile_RPAsset`의 셰이더 prefiltering 값과 `UniversalRenderPipelineGlobalSettings`의 런타임 목록: 빌드할 때 URP가 다시 계산해 쓰는 값이라 영향 없음.
  - TMP 폰트 SDF 4개의 동적 아틀라스(Play에서 채워진 글자): 네 폰트 모두 `m_ClearDynamicDataOnBuild: 1`이라 빌드 때 비워짐. 상위 에셋 목록에도 SDF 아틀라스가 없다.
  - `UnityConnectSettings`의 서비스 연결 스위치(`m_Enabled` 0 → 1): Analytics·Insights·크래시 보고는 모두 꺼진 그대로라 빌드 동작에 영향 없음.

---

# (지난 빌드) 안드로이드 테스트 빌드 결과 0.1.0 (2026-11-30)

| 항목 | 값 |
|---|---|
| APK | `D:\ProjectM\Builds\Android\geomro-test-20261130-1511.apk` (저장소에 넣지 않음) |
| 크기 | 70.7MB (74,095,791 바이트) |
| 빌드 시간 | 1분 47초 (성공한 3번째 시도. 1번째 시도는 IL2CPP 첫 컴파일을 포함해 27분 걸렸다) |
| 경고 | 1개: "Diagnostics Data is enabled, and it requires Debug Symbols to be either SymbolTable or Full ..." (크래시 보고의 스택 해석용 기호 설정 안내. 빌드 결과에는 영향 없음) |
| 오류 | 0개 |
| 씬 | `Assets/Scenes/SampleScene.unity` 하나 |
| 함께 생긴 폴더 | `..._BackUpThisFolder_ButDontShipItWithYourGame`, `ProjectM_BurstDebugInformation_DoNotShip` (기호 파일. 휴대폰에 옮기지 않음) |

## 실패와 고친 내용
1. **1·2번째 시도: Gradle `configureCMakeDebug[arm64-v8a]` 실패.** GameActivity 진입점이 쓰는 games-activity prefab 단계가 생성한 배치 파일을 cmd가 읽지 못했다.
   - 1번째 시도 오류: `'rogram' is not recognized` 등. 원인은 Gradle 캐시가 한글 사용자 폴더(`C:\Users\신\.gradle`) 아래에 있던 것이다. 빌드 스크립트가 이 에디터 프로세스에서만 `GRADLE_USER_HOME=D:\ProjectM_Gradle`로 옮기게 했다. PC의 환경 변수는 바꾸지 않았다.
   - 2번째 시도 오류: `'--class-path' is not recognized`. 배치 파일의 줄 이음이 끊어졌다.
2. **3번째 시도: 성공.** 진입점을 GameActivity에서 Activity로 바꾸어 prefab 단계를 없앴다. 게임 코드는 바꾸지 않았다.

## 큰 에셋 상위 10개 (빌드 보고서의 압축 후 크기)
| 크기 | 에셋 |
|---|---|
| 13.41MB | Assets/Fonts/NotoSerifKR/NotoSerifKR-Bold.ttf |
| 5.89MB | Assets/Fonts/NotoSansKR/NotoSansKR-Regular.ttf |
| 5.88MB | Assets/Fonts/NotoSansKR/NotoSansKR-Bold.ttf |
| 3.40MB | Assets/Fonts/NanumBrushScript/NanumBrushScript-Regular.ttf |
| 2.61MB | Assets/CharacterArt/Character_TPose.fbx |
| 1.33MB | Assets/CharacterArt/Generated/BlackSwordsman_V2/Enemy/BlackSwordsman_V2_Normal_Enemy.png |
| 1.33MB | Assets/CharacterArt/Generated/PlumSwordsman_V2/Enemy/PlumSwordsman_V2_Normal_Enemy.png |
| 1.33MB | Assets/CharacterArt/Generated/Ronin_V2/Enemy/Ronin_V2_Normal_Enemy.png |
| 1.19MB | Built-in Texture2D: Splash Screen Unity Logo |
| 1.03MB | Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset |

APK 안에서 가장 큰 것: `libil2cpp.so` 24.1MB, `libunity.so` 14.9MB (압축 후).

## 빌드에 들어가지 않은 것 (APK의 IL2CPP 메타데이터 문자열로 확인)
- 없음 (의도대로): `CloudCheckTool`, `CloudCodeDeployTool`, `AndroidTestBuild`, `ProjectM.VerifySaveRoot`, `ProjectM.ForceOffline`, `EditorSessionKey`.
- 있음 (의도대로): `DeterminismProbe`, `DiagnosticsPopup`, `DevOverlay`, 에디터 해시 상수, `AuthProfileRules`, `development`.
