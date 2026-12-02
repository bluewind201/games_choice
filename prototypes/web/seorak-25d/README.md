# 설악 2.5D 체험판 (그림 배경 + 클레이 3D, GDD 14-1-6)

- 지도: `art/plates-2026-12-01/map.webp` 위에 김대리 3D가 걸어서 이동
- 장소(약수터): `spring.webp` 고정 배경판 + 원근 카메라 + 그림자 받는 투명 바닥, 걸을 수 있는 곳은 그림 좌표 다각형(`PLACE.walk`)
- 길(바위 절벽길): `far.webp`(먼 산, 시차) + `ter.webp`(초록 배경을 지운 지형) + 직교 카메라 옆 시점, 밧줄은 Z·X 번갈아 연타
- 실행: 이 폴더에 `img/`(위 그림), `m/`(art/kim-v2-2026-12-01, art/meshy-2026-11-30 의 kim·a_*·sunja·s_anim GLB를 .wasm 이름으로), `clap-2d-duel.html`을 두고 정적 서버로 연다
- 배경판은 Flow(Nano Banana) 1376x768. 프롬프트는 "EMPTY game background plate, NO people … fixed camera …", 지형은 "isolated on solid chroma green" 후 크로마키
