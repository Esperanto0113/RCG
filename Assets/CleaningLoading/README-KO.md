# RCG-Start 청소 로딩 화면

이 프로젝트에는 연결이 완료되어 있습니다. 패키지를 다시 가져오거나 버튼을 다시 연결할 필요가 없습니다.

## 실행

1. `Assets/_Project/Scenes/GameStart.unity`를 엽니다.
2. Play를 누르고 게임 화면을 터치합니다.
3. TOUCH SCREEN 문구 페이드 → 청소 로딩 → 100% / 청소 완료! → SampleScene 순서로 진행합니다.

기존 Button의 `StartScene.ChangeScene()` 연결을 유지했습니다. `StartScene.cs`가 시작 Canvas와 문구를 찾아 로더에 전달하며, `StartScreenMotion.cs`는 전환 중 문구 깜빡임을 멈춥니다.

## 실제 로딩 연동

`SceneManager.LoadSceneAsync`의 진행률을 사용합니다. 씬 준비에 0~95%, 활성화와 초기화 확인에 나머지 구간을 배정합니다. 표시는 실제 진행률을 넘지 않도록 부드럽게 따라갑니다. 씬 활성화 및 초기화 확인이 끝나야 완료 포즈를 표시합니다. 청소 애니메이션은 3프레임이며 진행률에 맞춰 캐릭터 위치와 깨끗한 바닥 너비가 바뀝니다.

현재 게임의 PlayerStats/StageManager 초기화는 동기식입니다. 추후 서버·다운로드 등의 비동기 초기화가 추가되면 활성 컴포넌트에 `ICleaningSceneReady`를 구현해 실제 완료까지 대기시킬 수 있습니다. 별도 로딩 파이프라인은 `BeginExternal / ReportProgress / CompleteExternal`로 연결할 수 있습니다.

941×1672 기준 세로 UI이며 Safe Area 안에서 비율을 유지합니다. Resources에 이미지와 한글 폰트가 포함되어 있습니다. 원본 합성 이미지에서 배경과 캐릭터를 별도 리소스로 재구성했으며 캐릭터는 참조 이미지를 바탕으로 재생성한 스프라이트입니다.

## 검증

Unity 6000.5.0f1의 실제 GameStart → SampleScene 흐름을 검증했습니다. 문구 페이드, 로딩 UI, 진행률 역행 방지, 실제 진행률 초과 방지, 씬 준비 후 100%, 중복 클릭 차단, PlayerStats/StageManager 존재 여부, 실행 오류 없음 모두 통과했습니다.

재검증: GameStart를 편집 모드에서 열고 `RCG → Validate Loading Integration`. 결과는 `Library/CleaningLoadingIntegration.json`에 저장됩니다. 검증 중에만 백그라운드 실행을 켜며 종료 시 원래 값으로 되돌립니다. 검증 후 Play 모드를 종료하면 원래 씬으로 돌아갑니다.

Android/iOS 실기기 빌드는 아직 검증하지 않았습니다.

## 랜덤 TIP 문구

`Resources/CleaningLoading/LoadingTips.txt`에 한 줄씩 문장을 추가하거나 수정하세요. 로딩 화면을 열 때 하나를 무작위로 선택하고 완료까지 유지합니다. 같은 실행 세션에서 후보가 둘 이상이면 직전에 나온 문장은 제외합니다. 빈 줄, 중복 문장, # 주석은 무시하며 파일이 비었거나 없으면 기본 문구를 표시합니다. 게임 전투용 Unity 랜덤 상태에는 영향을 주지 않습니다. 기존 이미지의 고정 문구는 불투명 UI로 덮고 별도의 Text로 표시합니다.

Play 모드에서 `RCG → Preview Random Loading Tip (Play Mode)`를 누르면 새 TIP을 뽑아 50% 로딩 화면을 약 12초 미리 볼 수 있습니다. 이 메뉴는 실제 씬을 전환하지 않는 편집기 전용 미리보기입니다.
