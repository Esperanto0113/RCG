# Cleaner 도트 캐릭터 연결

원본 경로: `/Users/tung/Desktop/도트자료/Cleaner/edb4b43d-0f5b-48c6-b26f-e943d990aa51`

- 기본 자세: `rotations/east.png` (48x48)
- 이동: `animations/Walking/east/frame_000.png` ~ `frame_003.png` (48x48, 8 FPS 반복)
- 기본 공격: `animations/basicAttack/east/frame_000.png` ~ `frame_008.png` (68x68, 공격 주기에 맞춘 1회 재생)
- 패배: `animations/Lose/east/frame_000.png` ~ `frame_008.png` (68x68, 10 FPS 1회 재생 후 마지막 프레임 유지)
- 임포트: PPU 48, Point 필터, 무압축, 밉맵 없음, 중앙 피벗, Full Rect

행동 전환 순서: 이동 중 적 감지 → 즉시 위치 이동 정지 → 현재 걷기 주기 마무리 → 전투/공격 시작.
적의 체력이 0이 되면 반격과 추가 피격 처리를 즉시 막되, 적의 모습은 공격 마지막 프레임 재생이 끝날 때까지 유지합니다.
공격 완료 → 처치 보상 지급/적 제거 → 이동 재개 순서로 처리합니다. 연속 공격도 공격 간격과 모션 완료를 모두 기다립니다.
마지막 적을 처치했을 때는 공격을 마친 다음 스테이지 페이드를 시작합니다. 사망은 진행 중인 행동을 즉시 패배 모션으로 전환합니다.

`metadata.json`의 두 9프레임 애니메이션 경로는 실제 풀린 폴더명과 다르므로, 프로젝트 연결은 실제 `basicAttack` 및 `Lose` 폴더를 기준으로 합니다.

이 세트를 적용하면서 이전 고해상도 캐릭터 초상화와 임시 Quad 캐릭터의 텍스처·머티리얼·씬 렌더러는 제거했습니다. 같은 옛 폴더의 `Red.mat`은 적 프리팹이 사용하므로 유지합니다.
