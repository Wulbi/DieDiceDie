# 스티커 그림 1차 확장 16종

2026-12-09

후속 작업: [2026-12-10 클린 28종 게임 적용 결과](../2026-12-10-sticker-apply/README.md). 아래 내용은 최초 이미지 제작 단계 기록이다.

기존 4종 아틀라스를 보존하고, 게임 분위기에 맞는 별도 그림 16종을 제작했다. 기본 족보 12종과 공용 효과 4종의 대응 이미지다. 버건디·먹색·낡은 금색, 아이보리 칼선과 평면 인쇄 표현을 사용한다.

## Unity 에셋

Assets/Resources/UI/Art/StickersV2/ 아래에 개별 PNG와 Unity가 생성한 .meta가 있다. 원본은 1254×1254 RGBA PNG이며 Sprite Single, 최대 크기 512, 알파 투명 처리, 밉맵 없음, 무압축으로 가져왔다. 16종 모두 Sprite 로드와 투명한 모서리를 확인했다.

이번 작업은 이미지 제작과 Sprite 등록이다. StickerArt 및 기존 상점/프린터/점수표의 그림 연결은 변경하지 않았다. 효과·밸런스·스티커 ID도 변경하지 않았다. 7~20 숫자 족보용 확장 그림은 이번 16종에 포함되지 않는다.

## 검토 화면

- [먹색 배경](overview-dark.png)
- [종이 배경](overview-paper.png)
- [64px 표시](overview-64px.png)

임시 검토 Canvas로 실제 Unity Sprite를 표시한 Play 캡처다. 검토용 객체는 Play 종료와 함께 제거됐으며 장면에 저장하지 않았다. 최종 Console 오류·경고는 0개다. 코드나 게임 규칙을 바꾸지 않아 별도 규칙 검사는 반복하지 않았다.

원본 PNG, 작업명, 족보·공용 효과 대응, 개별 생성 프롬프트, 알파 검사, 배경 전환·64px 비교 갤러리와 ZIP은 C:/Users/young/Documents/ChatGPT/DieDiceDie/output/stickers/2026-12-09/ 및 상위 폴더의 DieDiceDie-stickers-2026-12-09.zip에 보관했다. 내장 이미지 생성 도구로 각 그림을 별도로 만들었으며 원본 픽셀과 투명도를 보존했다.
