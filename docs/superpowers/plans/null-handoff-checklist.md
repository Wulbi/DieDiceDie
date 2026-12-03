# Null 핸드오프 체크리스트 (VRoid + Mixamo)

딜러 Null을 Unity에 넣기 위해 사용자가 준비할 것을 한 장으로 정리했다. 이름과 경로는 그대로 써야 한다(Unity 쪽 작업이 이 이름으로 파일을 찾는다).

## 1. 시안 (참고 이미지)

- [ ] `docs/concept-art/null/2026-12-03-white-hair/null-b-tpose-3d-reference.png` (T포즈 3D 참고)
- [ ] `docs/concept-art/null/2026-12-03-white-hair/null-b-black-waistcoat.png` (검은 조끼 시안)

## 2. VRoid Studio 외형

- [ ] 머리: 흰색(살짝 라벤더 회색), 허벅지까지 오는 긴 생머리, 일자 앞머리, 옆머리 긴 가닥
- [ ] 뒤통수에서 땋아 올린 하프업 번
- [ ] 검은 리본: 양옆 2개 + 뒤 1개
- [ ] 눈: 붉은색 (가려지지만 기본값으로 둔다)
- [ ] 상의: 흰 긴소매 셔츠, 커프스에 금단추
- [ ] 검은 조끼: 금단추 4개, 앞 주머니 선
- [ ] 붉은 넥타이 + 금 타이핀
- [ ] 하의: 검은 정장 바지(일자 라인)
- [ ] 신발: 검은 하이힐 펌프스
- [ ] 체형: 시안의 성인 여성 비율

## 3. VRoid 내보내기

- [ ] 형식: VRM 1.0
- [ ] 포즈: T포즈(기본값)
- [ ] 머리카락과 리본의 스프링 본(흔들림) 설정을 남긴다
- [ ] 긴 머리가 등·팔과 겹치지 않게 콜라이더를 VRoid 기본값 이상으로 둔다
- [ ] 머리카락 단면 수를 낮춘다
- [ ] 텍스처 아틀라스 2048
- [ ] 얼굴은 보이지 않으므로 기본값
- [ ] 저장 위치: `Assets/Art/Characters/Null/Null.vrm`

## 4. Mixamo 클립 (5개)

선 자세에서 하는 동작만 고른다. 앉기, 눕기, 걷기·달리기 같은 이동 동작은 피한다.

공통 다운로드 옵션:
- [ ] Skin: **Without Skin**
- [ ] Format: **FBX for Unity (.fbx)**
- [ ] Frames per second: **30**
- [ ] **In Place**: 걷는 동작이 섞인 클립에서만 체크 (선 자리에서 움직이지 않게)

| 용도 | Mixamo에서 찾을 동작 이름(후보) | 저장 파일 이름 |
|---|---|---|
| 기본 대기 | Idle (예: "Standing Idle", "Breathing Idle") | `Null_Idle.fbx` |
| 대화 1 | Talking (예: "Talking") | `Null_Talking_A.fbx` |
| 대화 2 | A와 다른 Talking 계열 동작 아무거나 (예: "Talking", "Talking (2)", "Hand Raising", "Explaining" 중 A와 다른 것) | `Null_Talking_B.fbx` |
| 정중한 인사 | Bow 계열 (예: "Bow", "Quick Formal Bow"). "Standing Greeting"은 손 흔드는 가벼운 인사라 정중한 인사로는 맞지 않으니, 정말 Bow 계열이 없을 때만 마지막 대안으로 쓴다 | `Null_Bow.fbx` |
| 생각 | Thinking (예: "Thinking", "Standing Thinking") | `Null_Thinking.fbx` |

- [ ] 5개 파일을 `Assets/Art/Characters/Null/Animations/`에 둔다
- [ ] 파일 이름은 정확히 `Null_Idle.fbx`, `Null_Talking_A.fbx`, `Null_Talking_B.fbx`, `Null_Bow.fbx`, `Null_Thinking.fbx`
- [ ] Mixamo 동작 이름은 후보일 뿐이다. 비슷한 선 자세 동작이면 바꿔도 된다.

## 5. 끝나면

- [ ] `Null.vrm`과 `Animations/` 5개가 위 경로에 있는지 확인하고 알려준다. Unity 쪽에서 Humanoid로 임포트하고 임시 모델과 교체한다.
