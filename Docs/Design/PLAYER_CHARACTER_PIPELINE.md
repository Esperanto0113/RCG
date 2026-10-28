# 플레이어 캐릭터 제작 파이프라인

2026-10-28 사용자 지정: **현재 사용 중인 대기 에셋을 유일한 외형·팔레트 기준으로 사용**하고, 이후 동작 설명에 따라 같은 캐릭터의 동작을 제작한다.

## 고정 기준

- 게임 코드의 실제 대기: `CleanerSpriteAnimator.EnsureInitialized`가 선택하는 `Characters/FormalCleaner/walk/frame_000`.
- 원본: `Assets/_Project/Resources/Characters/FormalCleaner/walk/frame_000.png`.
- 동결본: `Tools/Art/player-character/reference/idle-v1/idle.png`. 원본 바이트를 그대로 복사했다.
- 원본 256×288, 유효 픽셀 16,741개, 보이는 RGB **127색**, 알파 0/255. 완전 투명 픽셀의 숨은 RGB는 팔레트에 넣지 않는다.
- 원본 SHA-256: `3fbfaeb29fd62afa42c720423e8597cd29e8b986dd3feea9b72d720236fc253e`.
- 팔레트는 이 대기 한 장에서 전부 추출한다. 16색·32색 등으로 축소하지 않고, 다른 걷기/뛰기 프레임의 색을 추가하지 않는다. 기존 자료의 128색은 이동 16장 전체 집합이며 이번 127색과 범위가 다르다.
- `palette.json`은 정확한 RGB·사용량·비중, `palette.hex`와 `palette.gpl`은 도구용, `palette.png`는 검토용이다.
- `materials.json`은 같은 대기 해시를 확인한 기존 11개 부위 내부 표본 중 대기에 실제 존재하는 색만 연결한다. 전체 부위 분할이 아니며 색 사용 비중을 모든 포즈에 강제하지 않는다.
- 외형/팔레트 버전은 `idle-v1`. 원본·임포트 설정·대기 선택 코드가 바뀌면 자동으로 새 기준을 만들지 않고 변경을 먼저 확인한다.

## 동작 요청부터 출력까지

1. 동작 설명에서 도구, 준비, 접촉, 경로, 몸의 중심 이동, 마무리를 구체화한다.
2. 기본 12프레임. 신규 동작의 기본 1.2초는 초안 가정이며, 교체 동작은 현재 시간/접촉 박자를 확인해 유지한다. 새 작업마다 별도 버전 폴더를 만든다.
3. 대기를 실제 이미지 입력으로 첨부해 기준 조건 생성. 얼굴·머리·옷·비율·광원·명암 역할을 고정한다. 핵심 자세를 먼저 만든 다음 연결 프레임을 완성한다.
4. 공통 캔버스 정렬 → 필요할 때 격자 보정 → 고정 팔레트 투영 → 기술 검사 → 육안 검사 순서다. 캐릭터 본체와 이펙트는 분리한다.
5. 투명 PNG, 원본 생성물, 프레임별 시간표, GIF, 대기와 같은 배율의 프레임 비교표, 검사 결과를 남긴다.
6. GIF를 보고 수정/승인한 해당 버전만 게임 적용 단계로 넘긴다. 이 파이프라인 채택 자체가 새 모션의 게임 적용 승인은 아니다.

## 제작 규격

원본 도트 밀도는 1px를 유지한다. 전투 동작은 기존 **640×512** 투명 캔버스, 좌상단 기준 서 있는 발 앵커 **(320,430)**, **224 PPU**를 사용한다. 대기는 원본을 확대하지 않고 **(192,168)**에 배치하면 같은 발 높이가 된다. 각 포즈를 경계 상자에 맞춰 따로 확대/축소하지 않는다. 점프·패배처럼 발이 바닥을 떠나거나 몸이 눕는 동작은 같은 월드 바닥선을 기준으로 해석한다. 도구 포함 높이를 캐릭터 키로 판단하지 않는다.

처음/끝이 대기로 연결되는 동작은 배치한 대기와 유효 RGBA가 정확히 같은 연결 프레임을 둔다. 패배·이동 반복 등 의도적으로 다른 경우 `motion.json`의 `start_at_idle`, `end_at_idle`을 false로 바꾸고 이유를 brief에 기록한다. 기본 임포트는 Point, 무압축, mipmap 없음, 피벗은 `profile.json` 값과 실제 임포터를 대조한다.

## 실행

Python과 Pillow가 필요하다. 시스템 Python에 Pillow가 없으면 Codex의 `load_workspace_dependencies`가 반환하는 Python을 사용한다. 다음 명령은 **RCG 저장소 루트**에서 실행한다.

```sh
python3 Tools/Art/player-character/pipeline.py check-reference
python3 Tools/Art/player-character/pipeline.py new --name broom-push --action '빗자루를 앞으로 밀어 바닥을 한 번 닦고 대기로 돌아온다'
```

`new`는 `청소부_애니메이션_참고자료/임시/player-pipeline/broom-push-v001`처럼 충돌하지 않는 폴더와 `motion.json`, `prompt.txt`, `brief.md`를 만든다. 그림을 생성했다고 가장하지 않는다. 이 명령의 동작은 사용 예시이며 이번 파이프라인 설정만으로 해당 모션을 제작하지는 않는다.

생성 원본은 `source/`, 분리·정렬한 PNG는 `raw/frame_000.png`부터 저장한다. `motion.json`에 실제 시간과 연결 정책을 기록한다. 작업 폴더 경로를 아래 `JOB`에 넣는다.

```sh
python3 Tools/Art/player-character/pipeline.py normalize "$JOB"
python3 Tools/Art/player-character/pipeline.py validate "$JOB"
python3 Tools/Art/player-character/pipeline.py review "$JOB"
```

`normalize`는 고정 팔레트에서 RGB 유클리드 거리가 가장 가까운 색을 결정론적으로 선택한다. 디더링·형태 변경·알파 변경·자동 노출을 하지 않는다. 정규화 전 원본과 변경 픽셀 수를 남기며, 출력 폴더가 비어 있지 않으면 덮어쓰지 않는다. 반투명 생성 결과는 그대로 보존하고 최종 기술 검사에서 실패시킨다. 잘못된 피부/의상 색은 최근접 색 투영만으로 해결됐다고 판단하지 않는다.

부위별 선택이 필요하면 `material_masks/frame_000/skin_face.png`처럼 각 프레임에 맞는 **L 모드, 0/255, 640×512** 마스크를 넣는다. 이름은 `materials.json`의 id와 같아야 하며 겹치는 마스크는 거부한다. 마스크가 있으면 해당 부위의 평균 RGB와 명암 역할별 사용 비중을 대기의 내부 표본과 함께 기록한다. 자세와 가림에 따라 비중이 달라지므로 이를 일률적인 합격 수치로 사용하지 않는다. 마스크가 없으면 전체 127색만 검사되고 **부위별 색 배치는 검사하지 않음**으로 기록된다. 대기의 표본 다각형은 움직이는 부위의 마스크로 자동 복사하지 않는다.

`review` 산출:

- `motion.gif`: 최종 투명 PNG의 정확한 팔레트. GIF 재생 시 유효 RGBA를 PNG와 대조한다.
- `contact-sheet.png`: 대기와 모든 프레임을 원본 배율로 배치한 비교표.
- `validation.json`: 프레임/크기/색/알파/빈 그림/가장자리 접촉/연결 프레임 및 선택 마스크 검사. 전 프레임이 동일한 가짜 동작은 실패한다.
- `preview.json`: PNG→GIF 색 보존과 실제 GIF 시간. GIF는 10ms 단위이므로 원래 시간은 `motion.json`에 보존한다.
- `normalization.json`: 정규화 전후 구분, 원본 해시, 변경 RGB 픽셀 수.

기술 검사가 통과해도 체형·얼굴·옷 모양·재질 명암·접지·손과 도구 연결·모션 가독성·깜빡임은 육안 검사해야 한다. `technical_checks_passed`는 화풍 검사나 사용자 승인 통과를 뜻하지 않는다.

## 생성·보정 도구의 현재 상태

- **지금 사용할 생성 경로:** Codex 내장 이미지 생성 도구에 동결 대기 이미지를 실제로 첨부한다. 별도 API 키나 모델 학습이 필요하지 않다. 프롬프트만으로 정확한 픽셀/팔레트 보존이 보장되지는 않으므로 후처리·검수가 필요하다.
- **지금 구현된 후처리:** 정확한 팔레트 투영, 선택적 부위 마스크, 공통 좌표/알파/색 검사, GIF/비교표 생성. 임의 격자 추정이나 생성 AI를 이 Python 코드가 수행하는 것은 아니다.
- **선택 경로:** [Sprite Fusion Pixel Snapper](https://github.com/Hugo-Dz/spritefusion-pixel-snapper)로 불규칙 격자를 보정할 수 있다. 현재 설치하지 않았으며 프레임마다 서로 다른 자동 격자 추정을 적용하지 않는다. [IP-Adapter](https://github.com/tencent-ailab/IP-Adapter)/[InstantStyle](https://github.com/instantX-research/InstantStyle)는 로컬 모델 환경을 별도로 구성할 때의 대안이다. 이번 작업에서 가중치를 내려받거나 학습하지 않았다.

재사용 지침은 `Tools/Art/player-character/SKILL.md`이며 저장소와 상위 작업 폴더의 `AGENTS.md`가 플레이어 동작 요청을 이 지침으로 연결한다. 전역 스킬 설치나 다른 프로젝트의 설정은 변경하지 않는다.
