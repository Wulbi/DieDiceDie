# 클린 스티커 28종 Unity 적용

2026-12-10 · Unity 6000.3.10f1

검은 잡점·마모를 제거한 16종과 신규 그림 12종을 게임에 연결했다. 상점 창, 3D 프린터 출력물, 점수표에 붙는 아이콘이 같은 StickerId에서 같은 그림을 사용한다. 기존 4분할 아틀라스 좌표를 개별 Sprite의 실제 텍스처/영역으로 교체하여 그림이 잘리는 것을 방지했다.

## 그림 배정

- 기본 족보 ONES~YACHT의 가산형 12종: 01~12의 족보별 클린 그림.
- 같은 기본 족보의 배율형 12종: 17~28의 신규 그림을 족보 순서대로 배정.
- 공용 효과: 무료 재인쇄=13, 크레딧=14, 재굴림=15, 전체 가산=16.
- 확장 숫자 7~20: 가산형은 영혼의 계약서(24), 배율형은 베팅 칩(23)을 공유한다. 잘못된 숫자의 주사위 눈을 보여주지 않으며 정확한 대상·수치는 기존 효과 설명으로 표시한다.
- [전체 56개 ID의 실제 로드 결과](mapping.json)

새 효과·스티커 ID·확률·가격·보너스 수치는 추가하거나 변경하지 않았다. 기본 카탈로그 28개 ID에는 각각 다른 28개 그림이 대응한다. 확장 숫자 ID의 일부 그림은 공유한다.

## 에셋과 연결 위치

원본은 C:/Users/young/Documents/ChatGPT/DieDiceDie/output/stickers/2026-12-09-clean/png/이며 Unity 사본은 Assets/Resources/UI/Art/StickersClean/이다. 28개 파일 모두 클린 원본 manifest의 SHA256과 일치한다. 이전 아틀라스와 StickersV2는 보존했다.

Sprite Single, Full Rect, 512px, 무압축, 알파 투명 처리, 밉맵 없음으로 가져왔다. 기존 UI의 RawImage는 ID별 텍스처와 UV를 함께 갱신하며 실제 텍스처 크기를 반영해 비율을 유지한다. 프린터 SpriteRenderer는 같은 Resources Sprite를 사용하며 이 공유 에셋을 직접 파괴하지 않는다.

- Assets/Scripts/Stickers/StickerArt.cs: 그림 배정과 공통 로딩.
- Assets/Scripts/UI/Panel/StickerShopPanel.cs: 상점 이미지 갱신.
- Assets/Scripts/UI/Container/YachtPointContainer.cs: 점수표 아이콘 갱신.
- Assets/Scripts/Shop/StickerPrinterMachine.cs: 공유 Sprite 표시와 수명 관리.
- Assets/Tests/Editor/StickerArtTests.cs: 28개 고유 그림, 확장 56개 ID, 공용 효과와 잘림 방지 검사.

기존 uGUI를 유지했고 새 패키지는 추가하지 않았다. 설치된 uGUI Raw Image 문서의 Texture/UV Rectangle 동작을 확인했다.

## 실제 화면과 검증

- [상점의 클린 그림](screens/01-shop.png)
- [다시 뽑은 뒤 선택 완료](screens/02-picked.png)
- [점수표의 듀스 칸에 붙은 쌍연필](screens/04-scorecard-final.png)
- [원본 일치 확인](asset-verification.json) · [검증 기록](verification.json)

이미지·카탈로그·프린터 표시 상태·수령·효과 관련 EditMode 검사 **55/55 통과**. 실제 Play에서 상점 열기, 무료 다시 뽑기, 재방문 시 후보 유지, 중복 수령 방지, 상점 종료 후 대사와 다음 대결, 점수표의 동일 그림 표시를 확인했다. 프린터의 3개 Sprite도 상점 이미지와 같은 Resources 객체임을 확인했다. 최종 Console 오류·경고 **0개**다.

검증은 공개 EnterShop()으로 상점에 진입하고 실제 버튼 콜백을 실행하는 방식이다. 점수표는 UIManager로 열어 확인했다. 전체 대결 수동 플레이와 독립 실행 빌드는 수행하지 않았다. Play 종료 후 Game.unity를 열어 두었으며 장면 파일을 수정해 저장하지 않았다.
