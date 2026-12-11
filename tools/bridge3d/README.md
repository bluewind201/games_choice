# bridge3d — 출렁다리 3D 점토 시제품 빌드 도구

- `rail.js` : 배경판에서 손으로 딴 앞 난간(아래 밧줄·앞 매듭 줄·앞 기둥), 발 경로, 판자 띠
- `app.js` : three.js 게임 + 한 번에 합성(배경판 → 발밑 그림자 → 캐릭터 톤 보정 → 앞 난간 → 그레인), 판자 눌림 워프
- `build-glb.mjs` : Meshy 점토 GLB(walk/idle)를 `hero.glb`로 합침 (로컬 파일만, API 호출 없음)
- `assemble.mjs` : 번들 + 배경판 + `hero.glb`를 인라인해 `prototypes/web/bridge-hybrid-3d.html` 생성
- `shots.mjs <출력폴더>` : 시작/가운데/기울어짐/떨어짐/오른쪽 끝/성공 전체+600x400 확대 스크린샷 (렌더 프레임 기준 대기)
- `work/` : 룩 조정·디버그 스크립트(tune/overlay/dbg), 산출물은 git 제외

순서: `npm install` → `node build-glb.mjs` → `node assemble.mjs` → `node shots.mjs work/shots`
API 키는 이 폴더 어디에도 넣지 않는다.
