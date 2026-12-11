# ⛰️ 렛츠고! 정상까지 (*Let's GO! Summit*, v0.70)

무작위(랜덤) 순서로 배정되는 세계 5개국 명산(각기 다른 고유 지형·물길·전통 랜드마크)을 다인종 6인의 주인공 피규어로 오르며, **좌측 주인공 ↔ 중앙 3레인 소품 테이블(`[Z][X][C]`) ↔ 우측 NPC 마주보기 대결 카메라**와 절벽·클라이밍·밧줄·출렁다리 돌발 액션을 돌파하고, **5개국 고유 희귀 보물(20종)** 및 전설·신화 괴짜 장비를 모아 정상 인증샷을 남기는 **Godot 4.3 장난감 미니어처 3D 등산 파티 게임**입니다.

- **타겟 플랫폼**: PC (Steam, Windows x64 우선 · Steam Deck `1280×800` 호환)
- **메인 엔진 및 데모 실행**:
  - **실제 Godot 4.3 Windows 데모 실행 파일**: `build/windows/LetsGoSummit_Demo.exe`
  - **실제 Godot 4.3 WebAssembly 데모 (브라우저 실행)**: `build/godot-web/index.html` (`http://127.0.0.1:8788/build/godot-web/index.html`)
  - **디자인 컨펌 쇼케이스**: `prototypes/web/map-concept-preview.html`
- **v0.70 핵심 구성**:
  - **5개국 고유 입체 클레이 지형 & 코스**: 🇰🇷한국(설악 단풍·정자·징검다리) · 🇯🇵일본(주홍 도리이 회랑·죽림·온천·만년설 화구) · 🇨🇭스위스(야생화 초원·풍차·돌다리 고가교·마터호른) · 🇺🇸미국(세쿼이아 고목 터널·사암 협곡·하프돔) · 🇨🇦캐나다(모레인 호수 수상 데크·카누·오로라 설릉)
  - **5개국 국가별 희귀 보물 20종**: 신라 금관·해태 배낭·산삼 지팡이·일월오봉도 후광, 마네키네코·여우불 가면관, 황금 카우벨·뻐꾸기시계 배낭, 골드러시 카우보이햇·독수리 스틱, 메이플 호리병·곰발바닥 설피·오로라 후광 등 3D 실시간 장착
  - **AI 크리에이티브 파이프라인**: Google Flow(`캐릭터 만들기`·`장면 만들기`) + Flow Music(`Lyria 3.5`, 13트랙) + Rust `tools/meshy-cli`(19종 캐릭터 총 95개 `.glb`)
- **기획 문서**: [docs/mountain/GDD.md](docs/mountain/GDD.md) · [docs/mountain/world-plan.md](docs/mountain/world-plan.md) · [docs/mountain/art-direction.md](docs/mountain/art-direction.md)

## 이전 프로젝트 아카이브

이 저장소의 구 프로젝트 「선택의 연속」(안드로이드 프로토타입 v0.7)은 `archive/choice-game-v0.7` 브랜치에 보관되어 있습니다.
