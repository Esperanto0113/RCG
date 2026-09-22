# 승급 자격증 UI

- 승급 전용 메달 아이콘과 수습 + 16개 자격증의 픽셀 문장.
- 취득 등급을 표시하는 고정 헤더, CH.00~15 순서의 배경 카드 목록.
- 도전 자격을 충족하면 밝은 버튼, 미충족이면 사슬·자물쇠와 조건 안내 팝업.
- 기존 종이 패널과 픽셀 폰트 스타일 유지.

문장 원본 생성: `python3 Tools/Art/generate_promotion_badges.py`.
자격 판정은 `ChapterProgress`의 현재 진행도를 사용하며 과거/미개방 챕터로 이동하지 않습니다.

검증: PixelWorkshopValidation 767개 검사 통과. ChapterEncounterValidation의 보스 진입, 패배 후 재도전, 승급 및 다음 챕터 전환, 46개 개발자 이동 시나리오 통과.

- certificates.png: 자격증 목록
- locked.png: 미달 조건 안내
- boss-ready.png: 보스 도전 개방
- final-rank.png: 창세 자격 취득 및 최종 챕터 목록
