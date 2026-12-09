# 크레딧 아이콘과 붓터치 팝업

2026-12-08. 기존 붉은색·골드·블랙 카지노 UI와 새 툰 프랍에 맞춘 추가 자산.

- `Assets/Resources/UI/Art/Toon/credit.png`: 금색/붉은 카지노 칩, 중앙에 주사위 5눈. 투명 배경 1254×1254. 상점 허브와 스티커 패널 보유 금액 옆에 40×40으로 연결. 기존 금액·언어·갱신 이벤트 유지.
- `Assets/Resources/UI/Art/Toon/brush-popup.png`: 붉은 먹빛 가로 붓터치, 투명 배경 2172×724. 짧은 반응 대사에 연결. 가장자리 투명 알파를 보존하고 Unity Image 알파 0.86으로 중앙도 반투명하게 표시. 밝은 본문과 금색 이름, 읽는 영역에 여백 확보.
- 일반 대사와 튜토리얼은 기존 종이 패널을 사용. 팝업은 클릭과 게임 진행을 막지 않음.

생성 방식은 기본 제공 image_gen. 전체 프롬프트는 [prompts.json](prompts.json). 원본 생성 파일은 보존하고 PNG를 프로젝트로 복사함.

수정 코드: `GameMasterDialogue.cs`, `GrowthShopView.cs`, `StickerShopPanel.cs`. 씬이나 게임 규칙, 기존 폰트 및 다른 테마 수정은 포함하지 않음. 복구용 원본은 `Temp/restore/credit-brush-20261208/`.

## 확인

- Unity 컴파일 후 Console 오류 0. 기존 UIResourceTests 3/3 통과. 추가 테스트 코드는 작성하지 않음.
- Play 모드 1920×1080: 한국어·영어 반응 대사에 텍스트 넘침 없음. 배경 알파 0.86, raycast=false, IsBlocking=false 확인.
- 일반 대사 복귀: paper, alpha=1, raycast=true. 튜토리얼: paper, alpha=1, raycast=false, 텍스트 넘침 없음.
- 크레딧 증가·차감 후 225 표시 갱신. 아이콘 40×40, 텍스트와 겹침 없음, raycast=false. 스티커 패널의 크레딧 아이콘도 확인.
- 검증용 런타임 상태만 변경했으며 종료 시 Play 모드를 원래대로 중지함. 실제 플레이 전체 승리 과정과 모든 해상도 검증은 범위 밖.

첫 검토는 `popup-pass1.png`, `credits-pass1.png`. 두 번째 검토에서 팝업 배경 알파를 0.86으로 낮추고 `popup-pass2.png` 및 새 컴파일 후 `popup-en-final.png`로 확인. `credits-final.png`는 상점 단계에서 금액 갱신 후 캡처. `tutorial-preserved.png`는 종이 패널 유지 확인. 수치 기록은 [verification.json](verification.json).

참고한 프로젝트 설치 문서: uGUI Basic Layout (`UIBasicLayout.md`), Rect Transform (`class-RectTransform.md`).
