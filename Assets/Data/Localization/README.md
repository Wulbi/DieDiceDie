# 번역표 편집

Strings.xlsx의 Strings 시트가 게임의 모든 번역문 원본입니다. 열은 key, ko, en 순서입니다.

- key: 비우거나 중복하면 안 됩니다. 앞머리로 종류를 나눕니다(예: ui.<화면>.<항목>, category.*, band.*, tutorial.*, dlg.*).
- ko: 한국어, 필수입니다.
- en: 영어, 선택입니다. 비워 두면 한국어를 표시합니다.
- 값에 들어가는 자리는 {0}, {1}처럼 씁니다(코드가 넘기는 값 순서). 셀에는 수식 대신 텍스트를 입력합니다.
- en 오른쪽의 추가 열은 무시됩니다(예: 번역자 메모).
- 게임마스터 대사 키는 dlg.<event>.<n>입니다. 같은 이벤트의 n은 1부터 빠짐없이 이어져야 합니다.
- 스티커 이름 키는 sticker.name.<이름>입니다. 각 키는 Assets/Data/Stickers의 StickerDefinition 에셋 하나가 Name Key로 가리킵니다. 숫자 7~20 칸 템플릿 이름에는 {0}(칸 이름)을 넣습니다. 키 이름을 바꾸면 그 에셋의 Name Key도 함께 바꿉니다. 연결이 끊기면 StickerDefinitionTests가 실패합니다.
- 스티커 설명은 효과 종류별로 같은 키를 씁니다(sticker.category_flat 등, StickerText.DescriptionKey 참고). 수치는 StickerTuning에서 채웁니다.

엑셀을 저장하고 Unity로 돌아오면 Assets/Resources/Localization/Strings.json이 자동 갱신됩니다. 자동 갱신이 꺼져 있으면 Unity Project 창에서 Strings.xlsx를 Reimport 합니다. 가져오기에 실패하면 Console에 오류가 표시되고 마지막 정상 JSON을 유지합니다. 원본과 갱신된 JSON을 함께 커밋합니다.
