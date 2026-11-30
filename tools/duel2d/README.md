# 2D 대결 미니게임 공통 틀

만남 장면, 대결 컷인, 규칙 카드, 본게임, 성공/실패 도장까지의 흐름과 소리, 그림 버튼을 한곳에 모은 틀입니다.

- `frame.css`, `frame.js`, `shell.html`: 공통 화면과 도우미 함수
- `build.py <게임 폴더> <결과.html>`: 그림을 넣어 한 파일짜리 HTML로 묶음
- `games/<이름>/`: 게임마다 `game.json`(제목, 말풍선, 그림), `game.css`, `game.html`, `game.js`, `shot.js`(자동 플레이 점검)

예: `python3 tools/duel2d/build.py tools/duel2d/games/acorn prototypes/web/acorn-2d-duel.html`
