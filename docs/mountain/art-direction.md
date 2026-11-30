# 렛츠고! 정상까지 — 아트 방향 & AI 시안 프롬프트 (v0.2)

> 2026-11-26 · 방향: **웹툰풍 고품질 2D 손그림**
> ~~2026-11-27: 인게임 2.5D 툰 3D~~ → **2026-11-28 변경: 인게임은 HD-2D** (GDD 14-1-3). 아래 웹툰 기준은 캐릭터 생김새, 대화 일러스트, 정상 사진, 스토어 아트에 그대로 쓴다.

## 0. ✅ 현재 기준: 2.5D 하이브리드 (2026-11-30, 워누님 결정)

**왜:** 실제 Godot 화면이 시안(Flow 2.2 장면, t1 점토 시안)처럼 나오지 않았다. 시안은 연출된 사진 한 장이라 조명·접사 흐림·돌 질감을 실시간 3D로 똑같이 만들기 어렵다. 그래서 **카메라가 고정된 장면은 시안 그림을 배경판으로 그대로 쓰고, 그 위에 3D 캐릭터만 올린다.**

### 0-A. 장면별 방식

| 장면 | 방식 | 이유 |
|---|---|---|
| 지형 이벤트 (출렁다리, 암벽, 밧줄 등, GDD 7-5) | **Flow 배경판 + 3D 캐릭터 + 움직이는 소품만 3D** | 카메라가 고정이라 시안 그대로 보여 줄 수 있다 |
| NPC 대결 미니게임 | **Flow 배경판 + 3D 캐릭터 + 3레인 UI** | 대결 화면은 한 각도로 충분 |
| 산장·상점·옷장 | Flow 배경판 + 3D 캐릭터 | 꾸민 모습이 배경과 어울려야 한다 |
| 정상 사진 | Flow 배경판 + 3D 캐릭터(포즈) | 사진이 곧 홍보물. 가장 예뻐야 한다 |
| 등산로 걷기 (구간 이동) | **실시간 점토 미니어처 3D** (t1 시안 기준) | 걸어 다녀야 해서 배경판을 못 쓴다 |
| 월드맵 | Flow 일러스트 한 장 + 아이콘 | 기존 계획 그대로 |

### 0-B. 배경판 만드는 법 (Flow `장면 만들기`)

1. **사람 없는 빈 배경**으로 뽑는다 (캐릭터는 게임에서 3D로 올리므로). 16:9, 가능한 가장 큰 해상도.
2. 캐릭터가 설 자리(다리 위, 바위 턱 등)를 비워 두고, 카메라 높이·각도를 장면마다 기록한다 (예: "눈높이보다 약간 위, 30도 내려다봄").
3. 앞·중간·뒤 3~4장 레이어로 나눈다 (앞 나뭇잎 / 무대 / 먼 배경 / 하늘·안개). 아주 약하게 움직이는 시차와 안개·물결 효과로 "살아 있는" 느낌을 낸다.
4. 다리 판자, 밧줄, 홀드처럼 **움직이거나 반응해야 하는 것**은 배경에서 빼고 3D 소품으로 따로 만든다.
5. 같은 산의 배경판은 같은 시간대·같은 빛 방향(따뜻한 오후 역광)으로 맞춘다.

### 0-C. 3D 캐릭터를 배경에 붙이는 기준

| 항목 | 기준 |
|---|---|
| 카메라 | 배경판을 뽑을 때 기록한 높이·각도·화각에 맞춘다. 캐릭터 발이 바닥에 붙어 보이는지가 1순위 |
| 빛 | 배경의 해 방향에 맞춘 주광 1개 + 반대쪽 테두리빛(림 라이트). 배경 색을 받는 은은한 주변광 |
| 재질 | 손자국 있는 무광 점토 3D 모델 (0-C2). 광택 비닐 아님 |
| 그림자 | 발밑 접지 그림자 필수. 배경판 위에 투명 그림자 받는 판을 깐다 |
| 색 | 캐릭터에 배경과 같은 색보정을 한 번 더 건다 (따로 노는 느낌 방지) |
| 흐림 | 배경판은 이미 흐림이 들어가 있으므로 캐릭터는 또렷하게. 앞 레이어 나뭇잎만 흐리게 |
| 크기 | 화면 높이의 1/4~1/3. 표정이 읽혀야 한다 (지금 데모는 너무 작다) |

### 0-C2. 캐릭터는 점토 3D 인형 (✅ 2026-11-30, 워누님 결정: 고정 장면도 3D 모델)

- **스타일:** 손자국 있는 클레이 인형 (✅ 2026-11-30 워누님 선택). 손으로 빚은 지문·눌린 자국이 보이는 무광 점토, 헝클어진 점토 가닥 머리, 처진 눈과 다크서클. 기준 그림 `art/flow-2026-11-30/kim_handclay_sheet.png`, 정면 A포즈 `kim_handclay_apose.webp`. 매끈한 점토(`kim_clay_smooth_sheet.png`)와 광택 비닐 피규어는 쓰지 않는다.
- 손자국은 모델의 조형과 텍스처·노멀맵에 담는다. 화면 위에 노이즈나 그레인을 덧씌워 흉내 내지 않는다 (얼룩처럼 보인다).
- **모든 장면에서 같은 3D 모델을 쓴다.** 고정 장면(대결·지형 이벤트·정상 사진·산장)도 배경판 위에 3D 모델을 올려 실제로 걷고 휘청이게 한다. 2D 포즈 그림을 잘라 올리는 방식은 평면이라 따로 놀아서 쓰지 않는다 (2D 시제품 `prototypes/web/bridge-hybrid.html` 로 확인하고 폐기).
- **모델 만드는 법:** Flow로 뽑은 정면 A포즈 그림을 Meshy로 3D화 + 리깅(걷기·달리기·대기). 결과물 `art/meshy-handclay-2026-11-30/hero_male_handclay_*.glb` (이전 매끈한 버전은 `art/meshy-clay-2026-11-30/`). 캐릭터 하나에 Meshy 약 38크레딧.
- **기준 시제품:** `prototypes/web/bridge-hybrid-3d.html` (빌드 스크립트 `tools/bridge3d/`). 고도 구현은 이 화면을 기준으로 맞춘다.
- 장비는 3D 모델을 몸에 붙인다 (모자·가방 조합 가능). 장비 조합마다 그림을 새로 뽑지 않는다.

**배경판 위에 3D 캐릭터를 올릴 때 지킬 것 (출렁다리 시제품에서 확인한 것):**

| 항목 | 기준 |
|---|---|
| 빛 | 배경판의 햇빛 방향과 색온도에 주광을 맞춘다. 얼굴이 그늘지지 않게 카메라 쪽 보조광을 둔다 |
| 색 | 배경의 따뜻한 톤에 맞추되, 캐릭터에만 뿌연 필터를 걸지 않는다. 피부는 맑은 살구색, 눈과 표정이 또렷해야 한다 |
| 재질 | 무광 점토. 손자국은 모델 자체의 조형으로만, 덧씌운 노이즈·그레인 금지 |
| 선명도 | 캐릭터가 서 있는 물체(판자 등)와 같은 선명도. 가장자리에 밝거나 어두운 테두리 선이 생기면 안 된다 |
| 가림 | 캐릭터보다 앞에 있는 물체(앞 난간 밧줄, 기둥)는 배경판에서 오려 낸 전경 레이어로 캐릭터 위에 덮는다 |
| 접지 | 발은 바닥 한가운데에 붙이고, 배경 그림자와 같은 방향·색의 부드러운 그림자를 깐다 |
| 원근 | 멀어질수록 배경에 맞게 작아진다. 난간이 허리쯤 오는 키 |
| 반응 | 발밑 소품(판자)이 살짝 눌리고 흔들린다 |

### 0-D. 걷는 장면(실시간 점토 3D) 기준

| 항목 | 기준 |
|---|---|
| 형태 | 둥근 덩어리, 단색에 가까운 색 (t1 시안). 사진 텍스처를 늘려 붙인 각진 바위는 쓰지 않는다 |
| 질감 | 손자국 있는 점토 인형(캐릭터, 0-C2) + 점토(나무·바위·땅) |
| 카메라 | 위에서 비스듬히 내려다보기. 가장자리만 살짝 흐림 |
| 조명·색 | 배경판과 같은 따뜻한 오후빛. 걷는 장면 → 고정 장면으로 넘어갈 때 색이 튀지 않게 |
| 기준 시안 | `3d-ref/what-if-toy3d-t1.jpg`, 시제품 `prototypes/web/stairs-race-toy.html` |

### 0-E. 화면 UI

- 상단 버튼은 라이프·포인트·진행도만. 나라 이동·날씨·시점·"즉시 승리" 같은 개발용 버튼은 빌드에서 숨긴다.
- 3레인 Z·X·C 버튼은 미니게임·지형 이벤트 중에만 보인다.

### 0-F. 진행 순서

1. **기준 장면 1개**: 2구간 출렁다리 (Flow 장면 02 톤). 웹 시제품으로 먼저 만들어 시안과 나란히 비교 → 워누님 컨펌.
2. 컨펌되면 같은 방식으로 Godot에 반영, 한국 구간의 나머지 고정 장면으로 넓힌다.
3. 해외 4개 산은 한국 버티컬 슬라이스 이후 (GDD 13-2).

### 0-G. 주의

- 배경판은 AI 생성물이다. **Steam AI 사용 고지**에 적고, Flow ULTRA의 상업 이용 조건을 출시 전에 확인한다.
- 시안에 들어간 실제 지명·로고·문화재 모양은 배경판에서 뺀다 (GDD 15장).

## 0-0. (지난 기준) 인게임 장난감 미니어처 3D 전체 실시간 (2026-11-28 오후)

| 항목 | 기준 |
|---|---|
| 캐릭터 | 비닐 피규어 느낌, 약 2.5등신, 큰 머리, 단순한 눈. 웹툰 시안 생김새 유지 |
| 질감 | 매끈한 플라스틱(캐릭터) + 점토(나무·바위·땅). 동글동글한 모양 |
| 카메라 | 위에서 비스듬히 내려다보기. 가장자리만 살짝 흐림, 캐릭터는 또렷 |
| 조명 | 따뜻한 오후·노을빛, 석등·창문 불빛 |
| 제작 | 캐릭터·장비: Meshy 이미지→3D + 자동 뼈대. 소품: 코드/블렌더 |
| 기준 시안 | `/mnt/project-files/mountain/3d-ref/what-if-toy3d-t1.jpg`, 시제품 `prototypes/web/stairs-race-toy.html` |

## 0-1. (지난 기준) 인게임 HD-2D (2026-11-28 오전)

| 항목 | 기준 |
|---|---|
| 캐릭터 | 도트 스프라이트, 칸 약 90×160px, 8칸 띠(서기·걷기4·숨참·이김·짐), 아래쪽 정렬, 투명 배경. 화면에서 확대할 때 필터 끔(또렷한 픽셀) |
| 도트 만들기 | 웹툰 시안을 Flow(Nano Banana)에 넣고 "pixel art sprite sheet, 8 frames, green background"로 뽑기 → 초록 빼기 → 반으로 줄이기(최근접) → 손으로 다듬기 |
| 배경 | 로우폴리 3D 디오라마. 질감은 잔 노이즈, 노을 방향광 + 안개, 석등·창문 불빛, 약한 빛번짐 |
| 흐림 | 기본 끔. 쓰더라도 먼 배경에만 약하게 |
| 장비 | 미정 (레이어 방식 추천: 부위별로 같은 8칸 틀에 덧그림) |
| 원본 위치 | `art/pixel-2026-11-28/`, 시제품 `prototypes/web/stairs-race-hd2d.html` |

> 목적: 힉스필드(Higgsfield) 무료 버전으로 "느낌"을 먼저 확인하고, 마음에 들면 유료(상업 이용 가능, Starter 월 $15~)로 전환해 실제 작업에 쓴다.

---

## 1. 그림체 기준 (스타일 가이드 초안)

| 항목 | 기준 |
|---|---|
| 장르 느낌 | 한국 일상·개그 웹툰. 깔끔한 선, 밝은 셀 채색(그림자 1단계 + 하이라이트 1단계) |
| 머리 비율 | 주인공·NPC 모두 4~5등신 (귀엽지만 너무 SD는 아님). 미니게임 중엔 2.5등신 SD 버전 |
| 선 | 진한 갈색(#3a2a20 계열) 단일 굵기 선, 바깥선만 약간 굵게 |
| 색 | 산 배경은 채도 낮은 파스텔, 캐릭터·장비는 채도 높게 → 장비가 눈에 띄게 |
| 표정 | 캐릭터마다 표정 6종(기본·기쁨·당황·분노·지침·감동), 웹툰식 효과(땀방울, 반짝이, 집중선) |
| 장비 | 실루엣만 봐도 구분되게 (모자 모양, 손에 든 물건이 핵심) |

## 2. AI 사용 원칙

1. **무료 버전 = 시안 전용.** 무료 결과물은 상업 이용 불가 + 워터마크 → 게임·스토어 페이지에 절대 넣지 않는다. 방향 결정, 외주 작가에게 보여줄 참고 자료로만 쓴다.
2. **유료 전환 후에도** 같은 캐릭터를 프레임마다 똑같이 그리는 건 AI가 약하다. 주인공·장비 애니메이션 프레임은 사람이 다듬는 공정을 전제로 한다.
3. **Steam 공개:** 플레이어가 보는 그림에 AI 생성물이 들어가면 스토어 페이지 AI 공개 양식에 적는다.
4. 결과물은 `art/reference/날짜_주제_번호.png`로 모으고, 어떤 프롬프트로 뽑았는지 같이 적어 둔다 (나중에 유료로 다시 뽑을 때 재현용).

## 3. 힉스필드 시안 프롬프트 (복사해서 사용)

공통 꼬리말 (모든 프롬프트 끝에 붙이기):

```
Korean webtoon style, clean line art, cel shading, bright pastel colors, full body, white background, character design sheet, high quality 2D illustration
```

### 3-1. 주인공 (산린이 직장인)

```
A cheerful Korean office worker in their late 20s who is a total beginner hiker, wearing jeans, white sneakers and a plain hoodie, holding a smartphone, slightly nervous smile, front view, side view and back view, 4.5 head-tall proportions
```

장비를 다 갖춘 정상 버전:

```
The same Korean office worker, now in a colorful hiking outfit: orange windbreaker, flower crown on a hiking cap, holding a green onion like a trekking pole, big proud grin, victory pose on a mountain summit rock
```

### 3-2. NPC (기획서 6장 기준)

| NPC | 프롬프트 |
|---|---|
| 순자 할머니 | `A tiny energetic Korean grandmother in her 70s, barefoot hiker, bright floral vest, visor cap, doing morning exercise, confident smirk` |
| 다람쥐 도토 | `A mischievous cartoon squirrel mascot holding an acorn, big fluffy tail, wearing a tiny red bandana, playful wink` |
| 봉순 이모 (계곡 산장) | `A warm Korean mountain lodge owner in her 50s, apron, flipping a green onion pancake on a griddle, laughing` |
| 브이로거 준표 | `A young Korean vlogger in his 20s, trendy outdoor gear, selfie stick with action camera, overexcited expression` |
| 강 부장님 | `A tired Korean middle-aged manager in his 50s, expensive hiking gear, knee brace, sweating, holding his lower back` |
| 구름바위 산신 | `A comical mountain spirit old man made of clouds, long white beard, riding a small cloud, mischievous smile, holding a wooden staff` |

### 3-3. 배경 (구간별)

```
Side-scrolling 2D game background, Korean mountain pine forest trail with gentle slope, morning light, Korean webtoon background art style, soft pastel colors, no characters
```

바꿔 넣을 부분: `pine forest trail with gentle slope` →
- 계곡: `rocky valley with a suspension bridge and a mountain hut`
- 단풍: `steep stairs through red and orange autumn maple trees`
- 능선: `windy ridge with a view of a distant city`
- 바위: `steep rocky slope with safety ropes`
- 깔딱고개: `very steep foggy trail near the summit, cold blue tones`
- 정상: `summit rock above a sea of clouds at sunrise, engraved stone marker`

### 3-4. 표정 시트 / 미니게임 SD

```
Expression sheet of the same character, six expressions: neutral, happy, flustered, angry, exhausted, moved to tears, webtoon effects like sweat drops and sparkles, head and shoulders only
```

```
Super deformed chibi version of the same character, 2.5 head-tall, frantically pressing buttons, comedic motion lines
```

## 4. 시안 평가 체크리스트

시안을 뽑으면 아래로 골라 주세요.

- [ ] 주인공을 처음 봤을 때 "웹툰 주인공 같다"는 느낌이 드는가
- [ ] 장비(모자·손 소품)를 바꿨을 때 실루엣만으로 구분되는가
- [ ] NPC끼리 체형·색이 겹치지 않는가
- [ ] 배경이 캐릭터보다 튀지 않는가
- [ ] 정상 사진으로 SNS에 올리고 싶은 그림인가
