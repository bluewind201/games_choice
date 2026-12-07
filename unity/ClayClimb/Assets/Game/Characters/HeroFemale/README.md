# 여자 주인공 (부품 구조)

`hero_female.json` 한 장이 캐릭터를 조립하는 설계도다. 부품을 바꾸려면 이 파일만 고치고 다시 빌드한다.

| 부품 | 위치 | 설명 |
| --- | --- | --- |
| 몸 | `Body/hero_female_body.glb` | Meshy 리깅 결과 (메시 + 뼈대 24개) |
| 동작 | `Motions/Source/*.glb` | Meshy 동작 묶음 원본. 빌드할 때 동작마다 `Motions/<action>.anim`으로 뽑는다 (git 제외, 다시 만들어짐) |
| 장비 | `Equipment/*.glb` | 슬롯(Head, Back, HandL, HandR)에 거는 소품. 기본은 미착용 |

## 게임 동작 ↔ Meshy 동작

| 게임 동작 | 언제 | Meshy 동작 (id) |
| --- | --- | --- |
| stand | 가만히 있을 때 | Idle (0) 첫 장면 고정 |
| walk | 평지, 난간 잡고 걷기 | Walking Woman (1) |
| balance_walk | 다리 위에서 손 놓고 걷기 | Tightrope Walk (564) |
| wobble | 다리 위에서 균형이 무너질 때 | Stand on Pole and Balance (390) |
| crouch_walk / crouch | 웅크려 걷기 / 멈춤 | Cautious Crouch Walk Forward (524) |
| jump | 점프 | Regular Jump (466), 발 떼는 순간부터 |
| hang | 매달리기 | Bar Hang Idle (478) |
| climb_up | 매달렸다 올라오기 | Climbing Up Wall (444) |
| fall | 떨어지기 | Regular Jump의 공중 자세를 천천히 |
| cheer | 건넜을 때 | Victory Cheer (59) |
| down (예비) | 쓰러져 누움 | Fall 1 (502) |
| run (예비) | 달리기 | 리깅 기본 달리기 |

## 다시 만들기

1. 동작 추가: `python tools/meshy/animate.py hero_female <mesh.glb> <out_dir> <id,id,...>` (리깅 5크레딧 + 동작당 3크레딧, 리깅은 며칠 뒤 만료). 키는 실행할 때 옵시디언 노트에서 읽고 저장하지 않는다.
2. 받은 GLB를 `Motions/Source`에 넣고 `hero_female.json`의 `motions`에 줄을 추가한다.
3. Unity 배치 실행: `-executeMethod ClayClimb.EditorTools.BridgeSceneBuilder.HeroBuild`, 이어서 `HeroCheck` (동작표, 캡처, 자동 시험, 영상). 두 번으로 나눠 실행해야 한다.
