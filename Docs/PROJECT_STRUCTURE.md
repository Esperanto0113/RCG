# Project Structure

이 프로젝트의 직접 관리 자산은 `Assets/_Project` 아래에 둔다.
외부 에셋, Unity 기본 패키지, 보관용 파일은 프로젝트 자산과 섞지 않는다.

## Assets

- `Assets/_Project/Art`: 게임에서 직접 쓰는 이미지, 스프라이트, 머티리얼.
- `Assets/_Project/Art/Characters`: 캐릭터 관련 아트.
- `Assets/_Project/Art/Equipment`: 장비 아이콘과 장비용 아트.
- `Assets/_Project/Art/UI`: 실제 UI에 적용하는 선별 UI 아트.
- `Assets/_Project/Data`: ScriptableObject와 저장/밸런스 데이터.
- `Assets/_Project/Input`: Input System 설정.
- `Assets/_Project/Prefabs`: 런타임 프리팹.
- `Assets/_Project/Resources`: `Resources.Load` 대상. 경로 의존성이 생기므로 필요한 파일만 둔다.
- `Assets/_Project/Scenes`: 빌드/테스트 씬.
- `Assets/_Project/Scripts`: 게임 코드와 에디터 도구 코드.
- `Assets/_Project/Settings`: 렌더 파이프라인, 빌드 프로필, 볼륨 설정.
- `Assets/_Project/World`: 스테이지, 맵, 월드 구성 자산.
- `Assets/ThirdParty`: 외부 원본 에셋. 직접 수정본은 `_Project`로 복사해서 사용한다.
- `Assets/TextMesh Pro`: TextMesh Pro 기본 리소스. Unity 기본 구조를 유지한다.
- `Assets/_Archive`: 템플릿 잔여물, 복구 씬 등 보관용 파일.

## Root Folders

- `Docs/Design`: UI/아트/기능 설계 문서와 목업.
- `Docs/Diagnostics`: 크래시 로그와 진단 기록.
- `Tools/Art`: 이미지 생성, 아이콘 분리, 목업 생성 같은 아트 파이프라인 스크립트.

## Rules

- Unity 에셋을 옮길 때는 원본 파일과 `.meta`를 항상 같이 옮긴다.
- 코드에서 `Assets/...` 경로를 직접 쓰는 경우, 가능하면 루트 상수 하나로 모은다.
- `ThirdParty` 안의 원본 에셋은 그대로 두고, 실제 게임에 맞게 고친 파일은 `_Project` 아래에 둔다.
- `Resources`는 런타임 로드가 꼭 필요한 파일만 보관한다.
