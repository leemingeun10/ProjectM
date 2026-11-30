# 안드로이드 테스트 빌드 결과 (2026-11-30)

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
