# UI 도트 한글 폰트

- 사용자 요청에 따라 Noto Sans에서 NeoDunggeunmo 도트 한글 폰트로 복원.
- 16px RASTER_HINTED 비트맵 / Point 필터링으로 도트 획 유지.
- 글리프 사이 여백을 1px에서 8px로 확장한 별도 Clean Pixel 에셋을 사용. TMP 추가 패딩을 끄고 메시 패딩을 갱신해 이웃 글자 픽셀이 섞이지 않게 함.
- 한글 11,172자를 모두 채운 아틀라스에서 각 글리프 외곽 1px가 투명한지 검사.
- 폰트와 재질을 함께 교체하고, 좁은 HUD와 스킬 트리 자동 크기 조절은 유지.
- 시작 화면 및 개발자 모드도 같은 도트 글꼴 사용.
- PixelWorkshopValidation.Run: 씬 재로드, 한글 글리프 및 활성 글자 표시를 포함한 검사와 6종 실행 화면 캡처.
- status.png / skill-tree.png는 최신 픽셀 폰트 화면.
