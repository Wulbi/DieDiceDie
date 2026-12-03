# Dealer Null model credits

- 생성 도구: Tripo Studio (AI 3D 생성). 원본 모델은 2026-12-03에 사용자가 Studio 웹에서 직접 생성했다.
  웹 생성에 쓴 입력 이미지와 설정은 이 저장소에 기록이 없다(사용자 확인 필요).
- 폴리곤 감소(2026-12-04, 로컬): 원본 약 487만 삼각형 → 49,998 삼각형.
  위치 기준 정점 병합 → meshoptimizer 단순화 → xatlas로 새 UV → 원본 색 텍스처를 최근접점 기준으로 4096² 한 장에 다시 구움.
  노멀·러프니스/메탈 맵은 옮기지 않았다.
- 리깅: Tripo Studio 자동 리깅 v3.0-20260909, 이족(biped), Unity 휴머노이드 규격(손가락 본 30개 포함).
- 내보내기: FBX, 텍스처 포함(2048²), 애니메이션 없음.
- 동작(2026-12-04): Tripo Studio 동작 프리셋 5개를 위 리그에 리타깃해 `Animations/Null_Motions.fbx` 한 파일로 내보냈다.
  `idle` → Null_Idle, `bow` → Null_Bow, `agree` → Null_Talking_A, `complain_01` → Null_Talking_B, `look_around` → Null_Thinking.
  임포트와 컨트롤러 구성은 `docs/superpowers/plans/null-scripts/setup_null_motions.cs` — 수평 루트 이동은 포즈에 굽지 않는다(딜러가 제자리에 머물게).
- Unity 임포트: `docs/superpowers/plans/null-scripts/import_null_fbx.cs` — Humanoid, 임포터 배율 1.65(키 1.65 m), 텍스처는 `Model/Textures/`로 추출.
- 플랜: 사용자 계정은 Tripo Pro 플랜(사용자 확인, 2026-12-03). 산출물 이용 조건은 Tripo 약관을 따르며, 논문·배포에 쓰기 전에 사용자가 해당 플랜의 조건을 확인해야 한다.
- 참고 시안: `docs/concept-art/null/` (MCP로 먼저 생성했던 다른 후보의 입력. 그 후보는 손가락이 붙어 채택하지 않았다).
