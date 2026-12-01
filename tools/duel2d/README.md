# 2D 대결 미니게임 공통 틀

만남 장면, 대결 컷인, 규칙 카드, 본게임, 성공/실패 도장까지의 흐름과 소리, 그림 버튼을 한곳에 모은 틀입니다.

- `frame.css`, `frame.js`, `shell.html`: 공통 화면과 도우미 함수
- `build.py <게임 폴더> <결과.html>`: 그림을 넣어 한 파일짜리 HTML로 묶음
- `games/<이름>/`: 게임마다 `game.json`(제목, 말풍선, 그림), `game.css`, `game.html`, `game.js`, `shot.js`(자동 플레이 점검)

예: `python3 tools/duel2d/build.py tools/duel2d/games/acorn prototypes/web/acorn-2d-duel.html`

## 이어 하기 (한 판으로 연결)

`prototypes/web/kr-run-2d.html`이 들머리부터 계곡 산장까지 대결 11개를 차례로 엽니다. 게임 파일을 `이름-2d-duel.html#run&back=<돌아올 주소>&st=<진행 상태>`로 열면 결과 화면의 버튼이 "다음으로"로 바뀌고, 누르면 `back#st=...&res=w|l&sc=점수`로 돌아갑니다. 체력 3, 지면 1 감소, 0이 되면 마지막 쉼터로 돌아가고 그 구간 점수가 절반이 됩니다 (GDD 규칙).
