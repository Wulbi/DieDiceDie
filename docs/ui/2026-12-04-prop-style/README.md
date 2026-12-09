# 프랍에 맞춘 UI 스타일 조정

2026-12-04. 새 카지노 맵과 프랍의 둥근 형태, 굵은 금색 테두리, 단순한 툰 명암에 기존 UI를 맞췄다.

## 적용

- 버튼: 세밀한 금속 문양을 없애고 붉은 면·금색 테두리·검은 외곽선으로 단순화했다.
- 점수표·HUD·대사 등 종이 패널: 밝은 아이보리, 단순한 테두리, 모서리의 가벼운 사용감으로 바꿨다. 본문 영역은 얼룩과 문양을 제거해 읽기 쉽게 했다.
- 설정: 검붉은 면과 둥근 금색 프레임을 사용하고, 기존 분홍 tint를 제거해 새 자산 색을 그대로 표시한다.
- Contract 팔레트의 gold/crimson/paper는 Tray_Gold, Casino_Velvet, Casino_Paper의 색을 참고했다.
- 원래 이미지 세 장은 보존했다. 새 이미지는 `Assets/Resources/UI/Art/Toon/`에서 로드하고, 없으면 기존 `UI/Art/` 자산으로 돌아간다.
- 별도로 진행 중인 폰트 변경은 보존했다. 이번 작업은 새 이미지, 팔레트, 이미지 로드 경로와 tint에 한정했다. 맵·프랍·카메라·UI 배치 및 동작은 변경하지 않았다.

## 변경 파일

- `Assets/Scripts/UI/Theme/CasinoTheme.cs`: 팔레트·새 이미지 경로·종이 tint.
- `Assets/Scripts/UI/CasinoShell.cs`: RefreshTheme의 설정창 색상·tint만 조정.
- `Assets/Resources/UI/Art/Toon/{button,paper,panel}.png` 및 Unity import metadata.

내장 image_gen으로 제작했다. 재현 프롬프트는 `prompts.json`에 있다. paper/panel은 9-slice로 사용한다. button은 작은 버튼에서 테두리만 남는 현상을 확인한 뒤 전체 판 이미지를 표시하도록 조정했다.

## 검증

- 실제 Game 씬에서 세 sprite 모두 Toon 경로로 로드되는 것을 확인했다.
- 1차 화면 검토에서 작은 버튼이 가늘어지는 문제를 확인하고 button border를 0으로 조정했다. 2차 캡처에서 버튼 면과 라벨이 보이는 것을 확인했다.
- 실제 플레이에서 양쪽 점수표와 상단 진행 표시, 설정창을 확인했다. 설정 닫기 버튼이 UI raycast의 최상단에 있고, 닫으면 IsUiPaused=false와 timeScale=1로 복원되는 것을 확인했다.
- UIResourceTests 결과는 `verification.json`에 기록한다. 변경 파일의 git diff --check는 통과했다.
- 시작 전부터 있던 GLB/GLTF importer 중복 등록 오류 2건은 이번 스타일 작업 범위에 포함하지 않았다. UI 관련 새 Console 오류는 확인되지 않았다.

## 화면

- `before.png`: 조정 전.
- `after.png`: 새 프랍과 조정된 UI를 함께 본 실제 플레이 화면.
- `settings.png`: 조정된 설정창.

작업 시작 시 소스 사본은 `Temp/restore/ui-prop-style-20261204/`에 보존했다. 이후 다른 작업의 폰트 변경이 함께 존재하므로, 해당 사본으로 파일 전체를 덮어쓰는 방식의 롤백은 피한다.
