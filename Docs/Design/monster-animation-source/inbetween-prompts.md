# 중간 프레임 생성

Built-in image_gen 사용. 원본 `dust.png`, `grime.png`, `boss.png`를 참조했다.
생성 원본은 `*-inbetweens-generated.png`, 배경 제거본은 `*-inbetweens.png`이다.
사용자가 코드로 배경 제거 후 적용을 명시적으로 승인했다.

## 최초 공통 프롬프트

Use case: identity-preserve. Edit target: supplied 6 column x 3 row pixel-art monster animation sheet. Create a COMPANION IN-BETWEEN sheet with exactly 18 freshly drawn poses in exactly the same 6 columns x 3 rows layout. Each output cell is the HALF-WAY articulated pose between the corresponding source cell and the NEXT source cell IN THAT ROW. Row 1 idle wraps cell6 back to cell1; row2 attack cell6 returns to row1 cell1; row3 death cell6 shows the final settled heap. Preserve character identity, detailed pixel texture, colors, body volume and costume exactly. Avoid arbitrary changes to face, textures or scale. Row1 very subtle breath/blink interpolated, Row2 fluid articulated arm trajectories and torso anticipation/recovery, Row3 progressive collapse. Ground and body root must be at EXACT same position as source per cell; body size identical. All poses face left. Full sprites separated by generous clear margins, no clipped fists. True transparent RGBA background, no checkerboard drawing, no text, no grid, no shadow. These are actual new anatomical halfway poses, NOT a dissolve, overlay, or duplicate. Output landscape 1800x900.

## 자세 보정

6×3 구성을 유지하고 공격 행을 다시 그렸다. 일반/엘리트는 팔을 45도로 올리는 자세, 왼쪽 위 30도에서 팔을 펴는 자세, 타격 후 어깨가 따라가는 자세, 팔꿈치를 접고 회수하는 자세, 허리로 내리는 자세, 대기 복귀 순서다. 보스는 얼굴 높이 주먹, 70도 들어 올린 주먹, 머리 높이를 지나 내려치는 주먹, 낮은 회수, 반쯤 일어난 몸, 대기 복귀다. 사망은 점차 낮아지는 몸과 잔해로 이어지게 요청했다.

## 배경 제거 프롬프트

Create a transparent PNG cutout of this entire sprite sheet. Background removal only. The output MUST be RGBA with alpha=0 outside the monsters. DO NOT DRAW ANY CHECKERBOARD. Every gray/white checker tile and white background must be deleted, leaving empty alpha. Keep the exact image dimensions and original positions of the 18 character drawings. This is a transparent game asset, not a picture of a transparent game asset. Do not change poses or character details.

생성기의 배경 제거 결과 대신 승인받은 `Tools/Art/clean_monster_inbetween_backgrounds.py`로 외부에 연결된 밝은 무채색 배경을 제거했다. 눈/하이라이트는 내부 영역으로 보존한다.
