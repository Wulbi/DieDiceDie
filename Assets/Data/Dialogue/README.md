# 게임마스터 대사 편집

GameMaster.xlsx의 Dialogue 시트가 원본입니다. 열은 event_id, line, en, ko 순서이며, 같은 이벤트의 line은 1부터 이어져야 합니다. 영어 대사는 필수입니다. 한국어 셀이 비어 있으면 영어 대사를 표시합니다. 셀에는 수식 대신 텍스트나 줄 번호를 입력합니다.

엑셀을 저장하고 Unity로 돌아오면 Assets/Resources/Dialogue/GameMaster.json이 자동 갱신됩니다. 자동 갱신이 꺼져 있으면 Unity Project 창에서 GameMaster.xlsx를 Reimport 합니다. 가져오기에 실패하면 Console에 오류가 표시되고 마지막 정상 JSON을 유지합니다. 원본과 갱신된 JSON을 함께 커밋합니다.

대결 시작 및 결과 대화에서 한국어와 EN 버튼으로 표시 언어를 전환할 수 있습니다.
