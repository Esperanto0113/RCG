# EXP 아이콘 색상 진하게 적용

사용자 요청으로 EXP 글자의 밝은 크림색 채움을 진한 녹색 계열로 바꿨습니다. 윗부분은 기존 녹색 `#76925b`, 본문은 짙은 녹회색 `#465343`, 아래쪽과 외곽선은 `#18251e`입니다. 기존 팔레트 안에서 색만 바꿨으며 픽셀 위치·투명도·32×32 크기는 이전 버전과 동일합니다.

제작 원본은 `source/build_icon.py`와 `source/px-exp.pixels.json`, 출력은 `px-exp.png`와 `px-exp.svg`, 확대 미리보기는 `preview.png`입니다.

런타임 `Assets/_Project/Resources/UI/PixelWorkshop/px-exp.png`에 적용했습니다. 기존 `.meta`와 GUID, Point 필터, mipmap 비활성화, 압축 없음 설정은 유지합니다. 보상 계산·수령 코드는 변경하지 않았습니다.

이후 사용자 요청으로 방치 보상 창의 표시 크기를 28×28에서 40×40 디자인 픽셀로 키웠습니다. PNG 원본은 32×32 그대로이며, 경험치 제목을 오른쪽으로 8px 옮겨 아이콘과 겹치지 않게 했습니다. 보상 숫자 위치는 유지합니다. 최신 적용 화면은 `reward-larger-preview.png`, 전체 캡처는 `runtime/login-reward-larger.png`입니다.

이전 PNG와 메타는 Assets 밖의 `Trash/exp-before-darkening-2026-10-15/`에 보관했습니다. 밝은 버전 제작 기록도 `../ui-exp-icon-2026-10-15/`에 남겼습니다. 현재 적용 상태와 해시는 `review-state.json`이 기준입니다.
