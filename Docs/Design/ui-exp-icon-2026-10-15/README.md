# EXP 경험치 아이콘

이 문서는 밝은 초기 버전의 제작·적용 기록입니다. 현재는 사용자 요청으로 색을 진하게 바꾼 [수정본](../ui-exp-icon-2026-10-15-v2/README.md)을 사용합니다.

`EXP` 세 글자 자체를 아이콘으로 구성했습니다. 기존 UI의 짙은 외곽선과 크림색·연녹색 팔레트를 사용하며, 32×32 투명 배경에 정수 도트 좌표로 그렸습니다. 별도 배지나 도구, 게이지 그림은 포함하지 않았습니다.

- `px-exp.png`: 32×32 투명 PNG 원본.
- `px-exp.svg`: PNG와 같은 픽셀을 기록한 SVG.
- `preview.png`: 밝은/어두운 바탕의 정수 5배 확대와 실제 32px 크기.
- `source/build_icon.py`, `source/px-exp.pixels.json`: 편집 원본.

초기에는 검토 시안만 제작했고, 이후 사용자 요청으로 방치 보상 창에 적용했습니다. 런타임 에셋은 `Assets/_Project/Resources/UI/PixelWorkshop/px-exp.png`이며 Point 필터, mipmap 비활성화, 압축 없음으로 가져옵니다.

`IdleRewardWindowUI`의 경험치 행에 아이콘을 넣고 한글 제목을 골드 행과 같은 위치로 맞췄습니다. 보상 숫자, 산정 기준, 최대 12시간, 수령·저장 동작은 유지합니다. 현재 적용 범위는 방치 보상 창이며 다른 경험치 UI는 변경하지 않았습니다. `review-state.json`에 승인·적용 상태와 파일 해시를 기록했습니다.

[적용 화면](runtime/login-reward.png). Unity 6000.5.0f1의 기존 `IdleRewardWindowValidation.Run` 검사 101개 통과, 종료 코드 0. 사용자 저장을 사용하지 않는 복제본에서 실제 보상 표시와 수령, 저장 실패 재시도, 중복 수령 방지, 12시간 제한 및 좁은 화면 배치를 확인했습니다. 기록은 `validation-results.txt`입니다.
