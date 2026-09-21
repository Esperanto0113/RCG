현재 적용 상태 — 윤곽 겹침 수정 (2026-09-21)

생성된 추가 그림은 원본과 몸통 윤곽이 다르고, 일부 공격 자세에 내려간 팔과 들어 올린 팔이 동시에 남아 있었다. 밝기 보정은 이 문제를 해결하지 못했다. 따라서 추가 그림 54장은 재생에서 모두 제외했다. 원본과 후보 이미지 파일은 보존한다.

현재 실제 재생은 종별 원본 대기 6장 / 공격 6장 / 사망 6장이다. 공격의 중립 자세 연결과 0.24초 타격 시점, 0.68초 공격 길이, 1.05초 사망 길이를 유지했다. 반투명 피격 점멸 제거도 유지한다. SpriteSortPoint.Pivot으로 몸의 발 위치를 정렬 기준으로 사용한다.

프레임 수를 늘리는 작업은 아직 시각적 품질을 충족하지 못했으므로 완료로 보지 않는다. 새 후보는 윤곽과 팔다리 개수, 자세 진행을 검수한 다음 사용해야 한다. 현재 pack_monster_frames.py는 원본 인덱스만 재생하도록 검사한다.

아래는 이전 작업 기록이며, 36장/12프레임 적용 설명은 현재 상태가 아니다.

---

적 프레임 애니메이션 — 중간 모션 추가 (2026-09-21)

일반·엘리트·보스 각각 기존 18장에 새로 그린 18장을 추가해 36장으로 확장했다. 대기 12 / 공격 12 / 사망 12장이다. 공격은 대기 자세로 시작하고 끝나는 연결 구간을 포함해 14개의 재생 시점을 사용한다.

공격 타격 0.24초, 전체 공격 0.68초, 사망 1.05초를 유지한다. 팔을 올리기·뻗기·회수하기와 보스의 내려찍기 중간 자세를 추가했다. 대기의 마지막 중간 프레임은 첫 자세로 연결된다. 사망은 떨어진 파편을 제외한 몸체 높이 순으로 정리해 붕괴 도중 몸이 다시 커지는 현상을 줄였다. 마지막 잔해는 0.9초부터 사라진다.

리소스는 Assets/_Project/Resources/Characters/Monsters/Animation의 2048×2048 PNG 3장 및 JSON이다. JSON에 클립별 프레임 번호·표시 시간·전체 길이를 저장한다. SpriteRenderer의 그림만 교체하며 발 피벗, 충돌체와 시각 루트는 고정한다. 크기는 0.92 / 1.84 / 2.76 유닛이다.

Built-in image_gen으로 원본을 참조해 제작했다. 생성 원본과 배경 제거본, 생성 프롬프트는 [원본 폴더](monster-animation-source/inbetween-prompts.md)에 보관한다. 코드 배경 제거는 사용자 승인 후 수행했다. `Tools/Art/clean_monster_inbetween_backgrounds.py` → `Tools/Art/pack_monster_frames.py` 순서로 재생성하며 Pillow·NumPy가 필요하다.

검증: C# 컴파일 오류 0. Unity 6000.5.0f1의 RCG > Validate Monster Animations에서 세 종류 모두 12장 대기/12장 공격/12장 사망, 대기↔공격 연결, 0.24초 타격 경계, 지면과 크기, 좌우 반전, 취소, 피격 및 사망 완료를 통과했다. [검증 기록](monster-animation-source/inbetween-validation.txt).

아래는 기존 주요 자세의 제작 기록이다.

제작 프롬프트

## dust

Use case: stylized-concept. Production Unity pixel-art animation SPRITE SHEET. Reference image is the existing character identity; preserve its palette, silhouette, face and materials, but redraw meaningful articulated motion. charcoal grey round dust bunny, ivory scowling eyes, tangled lint whiskers, two claw arms and stubby feet. Idle: fur tufts settle, eyelids blink, fingers flex. Attack: pull claw back, crouch, sweep claw decisively LEFT with extended arm, follow through, retract, settle. Death: eyes close, legs buckle, fall onto side, fur separates into tufts, scatter into small lint piles, final small flat heap. STRICT LAYOUT: exactly 6 equal columns by 3 equal rows, 18 frames, image 1536 x 768 pixels (each cell 256 x 256). Row 1 = six sequential subtle idle frames, last flows into first. Row 2 = six sequential attack frames: anticipation, windup, full impact, follow-through, recovery, neutral. Row 3 = six sequential death frames from hurt standing through collapse to small heap on ground. Every frame faces LEFT. Keep SAME character scale and root anchor all cells; upright height approx 180 pixels, feet at cell y=224, torso centered x=140, reserve left space for attacks. Death heap remains at same y=224 floor, do not enlarge heap. No separate effect sprites. Flat crisp chunky pixel clusters, limited palette, dark outline, no blur. TRUE transparent alpha background. No grid lines, labels, numbers, text, floors, shadows or borders. All 18 cells occupied by one full pose each, no clipping, generous transparent margins.

## grime

Use case: stylized-concept. Production Unity pixel-art animation SPRITE SHEET. Reference image is the existing character identity; preserve its palette, silhouette, face and materials, but redraw meaningful articulated motion. olive green pear-shaped sludge monster, lime bubbles, yellow eyes, long dripping arms, dark brown patches. Idle: bubbles swell and recede, droplets travel along arms, eyelid blink. Attack: retract forward arm, wind up, stretch goo arm hard LEFT, slap with a broad goo hand, retract, settle. Death: eyes dim, knees buckle, head sinks, shoulders melt, arms flow into floor puddle, final flat green puddle. STRICT LAYOUT: exactly 6 equal columns by 3 equal rows, 18 frames, image 1536 x 768 pixels (each cell 256 x 256). Row 1 = six sequential subtle idle frames, last flows into first. Row 2 = six sequential attack frames: anticipation, windup, full impact, follow-through, recovery, neutral. Row 3 = six sequential death frames from hurt standing through collapse to small heap on ground. Every frame faces LEFT. Keep SAME character scale and root anchor all cells; upright height approx 180 pixels, feet at cell y=224, torso centered x=140, reserve left space for attacks. Death heap remains at same y=224 floor, do not enlarge heap. No separate effect sprites. Flat crisp chunky pixel clusters, limited palette, dark outline, no blur. TRUE transparent alpha background. No grid lines, labels, numbers, text, floors, shadows or borders. All 18 cells occupied by one full pose each, no clipping, generous transparent margins.

## boss

Use case: stylized-concept. Production Unity pixel-art animation SPRITE SHEET. Reference image is the existing character identity; preserve its palette, silhouette, face and materials, but redraw meaningful articulated motion. massive brown and deep purple sludge ogre, amber eyes, jagged ivory teeth, green slime, bottles and rusty cans on back, enormous fists. Idle: fingers clench slowly, jaw breathes, slime drips, shoulder rises subtly with feet planted. Attack: lift forward fist high, wind up shoulder, hammer fist down toward LEFT, low heavy impact, recover arm, settle. Death: eyes extinguish, knees buckle, fall to knees, torso breaks down, trash falls out, final low heap of muck and cans. STRICT LAYOUT: exactly 6 equal columns by 3 equal rows, 18 frames, image 1536 x 768 pixels (each cell 256 x 256). Row 1 = six sequential subtle idle frames, last flows into first. Row 2 = six sequential attack frames: anticipation, windup, full impact, follow-through, recovery, neutral. Row 3 = six sequential death frames from hurt standing through collapse to small heap on ground. Every frame faces LEFT. Keep SAME character scale and root anchor all cells; upright height approx 180 pixels, feet at cell y=224, torso centered x=140, reserve left space for attacks. Death heap remains at same y=224 floor, do not enlarge heap. No separate effect sprites. Flat crisp chunky pixel clusters, limited palette, dark outline, no blur. TRUE transparent alpha background. No grid lines, labels, numbers, text, floors, shadows or borders. All 18 cells occupied by one full pose each, no clipping, generous transparent margins.


투명 배경 보정 프롬프트 (grime/boss, built-in image_gen): Create a transparent PNG cutout of this entire sprite sheet. Background removal only. The output MUST be RGBA with alpha=0 outside the monsters. DO NOT DRAW ANY CHECKERBOARD. Every gray/white checker tile and white scribble must be deleted, leaving empty alpha. Keep the exact image dimensions and original positions of the 18 character drawings. This is a transparent game asset, not a picture of a transparent game asset.

깜빡임 보정: 원본과 추가 그림의 대기 6장으로 선형 RGB 평균 노출을 비교해 JSON의 tintR/G/B로 표시 색을 맞춘다. 원본 픽셀은 변경하지 않는다. 특히 보스 추가 그림의 과도한 밝기를 줄였다. 피격 시 45ms 간격 55%/100% 알파 점멸은 제거하고, 120ms 동안 부드럽게 사라지는 약한 색 변화로 교체했다. 살아 있는 적은 항상 알파 1을 유지한다.
