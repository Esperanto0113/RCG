적 애니메이션 — 12프레임 연속 시트 (2026-09-21)

현재 적용: 일반(dust)·엘리트(grime)·보스(boss) 각각 대기 12장 / 공격 12장 / 사망 12장, 총 108장이다. 단일 캐릭터 원본을 참조해 종별 한 시트 안에서 연속 동작 전체를 새로 제작했다. 이전에 실패한 중간 그림과 기존 6프레임 그림은 새 재생 목록에 섞지 않는다.

보스의 내려찍기 직전 자세와 사망 중간 자세는 추가 수정했다. 생성 원본은 `monster-animation-source/v2/*-generated.png`, 투명 배경본은 `*-transparent.png`, 바닥 정렬 검수표는 `*-review.png`다. Built-in image_gen을 사용했으며 [정확한 프롬프트](monster-animation-source/v2/prompts.md)를 보관한다. 배경 제거 코드는 이전 사용자 승인에 따라 사용했으며, 실타래 안쪽 배경과 눈/발톱 하이라이트를 구분한다. 자세 생성·워핑·디졸브·서로 다른 시트 교차 삽입은 코드로 수행하지 않는다.

적용 파일: `Assets/_Project/Resources/Characters/Monsters/Animation/{dust,grime,boss}_sheet.png` 및 대응 JSON. 각 JSON은 36개 rect와 클립별 표시 시점, 출처 SHA-256을 포함한다. 표시 색은 전 프레임 동일하며 피격 시 반투명 점멸은 사용하지 않는다. 크기 0.92 / 1.84 / 2.76 유닛과 발 피벗 기준 정렬을 유지한다.

대기 1.8초. 공격은 0.68초이며 여섯 번째 공격 그림이 기존 타격 시점 0.24초에 표시된다. 공격 앞뒤에는 대기 그림을 연결하므로 12개 공격 그림을 14개 표시 시점으로 재생한다. 사망은 1.05초이며 12개 붕괴 그림을 모두 표시한 뒤 0.9초부터 잔해만 사라진다.

검수 및 재생:
- Unity `RCG > Monster Animation Preview`: 세 종류를 분리해 재생, 0.1~1배속, 다음 프레임, 시간 슬라이더로 확인. “적용 전 후보”를 끄면 실제 게임 리소스를 읽는다. 씬이나 플레이어 저장 데이터는 변경하지 않는다.
- [독립 HTML 미리보기](monster-animation-source/preview.html): 단일 캐릭터 선택, 저속 재생, 이전/다음 프레임.
- Unity `RCG > Validate Monster Animations`: 프레임 개수, 단일 렌더러, 크기/발 위치, 표시 색, 타격 경계, 취소, 피격 불투명도, 사망 완료 검사.

재생성: `Tools/Art/pack_monster_sequences.py`는 기본적으로 v2/packed에 검수 후보만 출력한다. 검수 후 `--install`로 게임 리소스를 갱신한다. `Tools/Art/build_monster_preview.py`는 실제 리소스로 HTML을 만든다. Pillow와 NumPy가 필요하다. 구형 `pack_monster_frames.py`는 이전 시트용이므로 현재 버전에 사용하지 않는다.

검증: 각 클립의 서로 다른 그림 12장, 총 108장 확인. 프레임 rect 범위와 출처 일치 확인. C# 컴파일 오류 0, Unity 6000.5.0f1 자동 검증 SUCCESS. Unity 검수 창에서 공격 타격과 사망 중간 자세를 확인했다. [검증 로그](monster-animation-source/v2/unity-validation.txt). 자동 검사는 그림의 해부학적 일관성을 보증하지 않으므로 검수표 및 프레임별 육안 확인을 함께 수행했다.

이전 실패 및 복구 기록은 [이전 기록](monster-animation-source/pre-v2-history.md)에 보관한다.
