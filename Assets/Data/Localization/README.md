# 번역표 편집

Strings.xlsx의 Strings 시트가 게임의 모든 번역문 원본입니다. 열은 key, ko, en 순서입니다.

- key: 비우거나 중복하면 안 됩니다. 앞머리로 종류를 나눕니다(예: ui.<화면>.<항목>, category.*, band.*, tutorial.*, dlg.*).
- ko: 한국어, 필수입니다.
- en: 영어, 선택입니다. 비워 두면 한국어를 표시합니다.
- 값에 들어가는 자리는 {0}, {1}처럼 씁니다(코드가 넘기는 값 순서). 셀에는 수식 대신 텍스트를 입력합니다.
- en 오른쪽의 추가 열은 무시됩니다(예: 번역자 메모).
- 게임마스터 대사 키는 dlg.<event>.<n>입니다. 같은 이벤트의 n은 1부터 빠짐없이 이어져야 합니다.

엑셀을 저장하고 Unity로 돌아오면 Assets/Resources/Localization/Strings.json이 자동 갱신됩니다. 자동 갱신이 꺼져 있으면 Unity Project 창에서 Strings.xlsx를 Reimport 합니다. 가져오기에 실패하면 Console에 오류가 표시되고 마지막 정상 JSON을 유지합니다. 원본과 갱신된 JSON을 함께 커밋합니다.
