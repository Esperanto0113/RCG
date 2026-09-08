# Cleaner 도트 캐릭터 연결

원본 경로: `/Users/tung/Desktop/도트자료/Cleaner/edb4b43d-0f5b-48c6-b26f-e943d990aa51`

- 기본 자세: `rotations/east.png` (48x48)
- 이동: `animations/Walking/east/frame_000.png` ~ `frame_003.png` (48x48, 8 FPS 반복)
- 기본 공격: `animations/basicAttack/east/frame_000.png` ~ `frame_008.png` (68x68, 공격 주기에 맞춘 1회 재생)
- 패배: `animations/Lose/east/frame_000.png` ~ `frame_008.png` (68x68, 10 FPS 1회 재생 후 마지막 프레임 유지)
- 임포트: PPU 48, Point 필터, 무압축, 밉맵 없음, 중앙 피벗, Full Rect

`metadata.json`의 두 9프레임 애니메이션 경로는 실제 풀린 폴더명과 다르므로, 프로젝트 연결은 실제 `basicAttack` 및 `Lose` 폴더를 기준으로 합니다.

이 세트를 적용하면서 이전 고해상도 캐릭터 초상화와 임시 Quad 캐릭터의 텍스처·머티리얼·씬 렌더러는 제거했습니다. 같은 옛 폴더의 `Red.mat`은 적 프리팹이 사용하므로 유지합니다.
