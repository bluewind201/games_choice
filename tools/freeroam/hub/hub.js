/* 자유 이동 장소 체험판: 들머리 마을(p0), 약수터 쉼터(p1), 동굴(cave)
   방향키/WASD/조이스틱 이동, X(또는 버튼) 말 걸기·조사·들어가기 */
(async function(){
const $=id=>document.getElementById(id),hp=new URLSearchParams(location.hash.slice(1));
const AUTO=location.hash.includes('auto'),TOP=location.hash.includes('top'),TEST=location.hash.includes('test'),TOUCH=('ontouchstart' in window)||navigator.maxTouchPoints>0;
const B64=window.__GLB,HM=window.__HM,FILES=window.__PLACES,DUELS=window.__DUELS||{};
const HERO_H=2.7,SPEED=7.2,DAYLEN=150;
const store={get:k=>{try{return sessionStorage.getItem(k)}catch(e){return null}},set:(k,v)=>{try{sessionStorage.setItem(k,String(v))}catch(e){}}};
const NMS={mix:'섞기',hit:'때려서 물리치기',duel:'대결로 쫓아내기',hide:'피해 다니기'};let NM=hp.get('nm')||'mix';if(!NMS[NM])NM='mix';
const MOBDEF={dokkaebi:{name:'도깨비',duel:'ssireum',h:2.2,hp:2,sp:3.3,nuts:5,col:'#3aa6a0',say:'어이, 거기! 나랑 씨름 한판 붙자! 지면 못 지나간다!'},
 ghost:{name:'달걀귀신',duel:'lantern',h:2.3,hp:1,sp:2.4,nuts:3,fly:1,col:'#e8eef8',say:'으스스... 이 숲은... 우리 집이야... 손전등으로 버텨 봐...'},
 mulgwi:{name:'물귀신',duel:'lantern',h:2.1,hp:2,sp:2.6,nuts:5,col:'#7fc4b8',say:'물… 같이… 놀자… 대결에서 이기면 보내 줄게…'},
 fox:{name:'꼬마 여우',h:1.3,hp:2,sp:4.2,nuts:6,col:'#e08a3c',say:'캥!'},
 wisp:{name:'도깨비불',h:1.2,hp:1,sp:3,nuts:3,fly:1,col:'#6fd8e8',say:'화르륵!'},
 boar:{name:'멧돼지',h:1.5,hp:3,sp:2.8,nuts:8,col:'#7a5236',say:'꾸익! (한판 붙자는 눈빛이다)'}};
const PLACES={
 p0:{title:'들머리 마을',sub:'설악산 0구간',spawn:[1.5,5.5,Math.PI],mode:'day',night:[['dokkaebi',1],['ghost',1],['boar',3]],lamps:[[-10.6,-7.6],[6.9,-7.2],[-1,11.4],[6.2,11.4],[-12,1.5],[11,-6.4]],bed:[-9.6,-2.2,Math.PI/2],
   ways:[{a:[-9.7,8.4],b:[-16,10.7],w:1.0,h:.9,arch:1},{a:[-16,10.7],b:[-17.6,12.6],w:1.6,h:.5},{a:[2.6,10.6],b:[2.6,13.1],w:1.0,h:0},{a:[8.3,-6.4],b:[8.3,-9.6],w:.9,h:0}],
   env:{th:3.3,step:3.0,back:20,side:8,front:3,fog:['#f0c98f',70,190],paths:[[2.7,13,2.7,70,2.2],[22,3,80,-12,2.2],[-22,9,-80,14,2]]},
   npcs:[{id:'sunja0',skip:1}],
   spots:[
    {id:'gate',x:2.7,z:12.2,r:2.6,auto:[2.6,12.9,.6],label:'길 1 · 솔숲 달리기',act:'등산로로 나가기',type:'run',title:'길 1 · 솔숲 달리기',desc:'여기서부터는 길을 따라 달리는 구간입니다. 끝까지 가면 약수터 쉼터에 도착합니다.',href:'trail',next:'p1'},
    {id:'cave',x:8.3,z:-6.8,r:2.8,auto:[8.3,-9.1,.7],label:'동굴',act:'동굴로 들어가기',type:'go',to:'cave',spawn:[-3.4,8.6,Math.PI]},
    {id:'shop',x:-13.6,z:2.4,r:3.2,label:'매점',act:'매점 살펴보기',type:'talk',who:'덕만 씨',lines:['어서 와! 오늘 등산객이 몰려온다고!','옷 색깔 맞춰서 생수 좀 같이 나눠 줘!'],duel:'water'},
    {id:'lodge',x:-12.4,z:-3,r:3.6,label:'산장',act:'산장 문 두드리기',type:'lodge',who:'산장'},
    {id:'well',x:-2.5,z:-5.6,r:2.6,label:'우물',act:'우물 들여다보기',type:'talk',who:'우물',lines:['깊은 우물 바닥에서 뭔가 반짝인다. 도토리 5개를 건졌다!']},
    {id:'hut',x:13,z:5.6,r:3,label:'초가집',act:'초가집 살펴보기',type:'talk',who:'초가집',lines:['문이 잠겨 있다. 나중에 대결 장소로 열릴 것 같다.']},
    {id:'sign',x:8.3,z:4.6,r:2,label:'이정표',act:'이정표 읽기',type:'talk',who:'이정표',lines:['↑ 동굴   ← 산장·매점   ↓ 등산로 입구 (약수터 쉼터까지 달리기 한 구간)']}]},
 p1:{title:'약수터 쉼터',sub:'설악산 1구간 · 솔숲 둘레길',spawn:[0,9,Math.PI],mode:'day',night:[['ghost',1],['boar',3],['dokkaebi',1]],lamps:[[-3,10.6],[4,10.6],[12,-5.5],[-9,-6]],ways:[{a:[13.6,3.8],b:[19.4,3.8],w:1.9,h:.4}],
   env:{th:3.3,step:3.0,back:20,side:8,front:3,mix:[.18,.62,.12,.08],ground:['#9a7a42','#6f8436','#b08a48','#c9a06a'],fog:['#f0c98f',70,190],paths:[[0,13,0,70,2.2],[-22,2.5,-80,-10,2.2]]},
   npcs:[{id:'sunja',x:-6.5,z:-4.6,ry:.5}],
   spots:[
    {id:'sunja',x:-6.5,z:-4.6,r:3,label:'순자 할머니',act:'말 걸기',type:'talk',who:'순자 할머니',bang:1,lines:['젊은 사람이 나보다 앞서 가면 내 맨발 기록이 무너져!','박수 체조로 한판 붙자!'],duel:'clap'},
    {id:'spring',x:13.5,z:-5.5,r:3,label:'약수터',act:'약수 한 모금',type:'talk',who:'약수터',lines:['시원한 약수를 마셨다. 기운이 난다!']},
    {id:'oak',x:5.6,z:-5.8,r:2.8,label:'도토리 고목',act:'고목 살펴보기',type:'talk',who:'도토리 고목',lines:['그루터기에 도토리가 가득하다. 다람쥐 도토가 지키는 곳 같다. (도토리 지키기 대결 자리)']},
    {id:'deck',x:15,z:3.8,r:3,label:'사진 데크',act:'데크 살펴보기',type:'talk',who:'사진 데크',lines:['산악회 단체 사진을 찍는 자리다. (단체 사진 타이밍 대결 자리)']},
    {id:'back',x:0,z:12.4,r:2.6,label:'들머리 마을로',act:'마을로 내려가기',type:'go',to:'p0',spawn:[1.5,7,Math.PI]},
    {id:'next',x:-19.5,z:2.5,r:2.8,label:'길 2 · 계곡 달리기',act:'계곡 길로 나가기',type:'run',title:'길 2 · 계곡 달리기',desc:'옥빛 개울을 따라 계곡 산장까지 달리는 구간입니다.',href:'trail2',next:'p2'}]},
 p2:{title:'계곡 산장',sub:'설악산 2구간 · 계곡 다리길',spawn:[0,7.2,Math.PI],mode:'day',night:[['mulgwi',1],['fox',2],['wisp',2]],lamps:[[-11.5,-7.6],[6,-6.6],[12.6,-3.4],[-9,9.6],[11,9]],bed:[6.6,-7.2,-Math.PI/2],
   ways:[{a:[-9.6,-8.5],b:[-16.2,-12.2],w:1.0,h:.8}],
   npcs:[{id:'skip',model:'n_woodcutter',x:-11.6,z:1.5,ry:1.2},{id:'echo',model:'n_seonnyeo',x:-11,z:-4.6,ry:1.1,h:2.5},{id:'pajeon',model:'n_bongsun',x:4.2,z:-6.2,ry:.3,h:2.4}],
   env:{th:3.3,step:3.0,back:20,side:8,front:3,mix:[.5,.3,.1,.1],fog:['#f0c98f',70,190],paths:[[0,13,0,70,2.2]]},
   spots:[
    {id:'lodge',x:8,z:-8.4,r:3.2,label:'계곡 산장',act:'산장 문 두드리기',type:'lodge',who:'계곡 산장'},
    {id:'pajeon',x:4.6,z:-6.4,r:2.4,label:'봉순 이모 불판',bang:1,act:'말 걸기',type:'talk',who:'봉순 이모',lines:['산장 왔으면 파전은 부치고 가야지! 타면 네가 다 먹는 거야!'],duel:'pajeon'},
    {id:'skip',x:-12.2,z:1.5,r:2.6,label:'나무꾼',bang:1,act:'말 걸기',type:'talk',who:'나무꾼',lines:['자네, 물수제비 좀 뜨나? 나보다 많이 튀기면 길을 알려 주지!'],duel:'skip'},
    {id:'axe',x:-10.5,z:9.6,r:2.6,label:'연못',bang:1,act:'연못 들여다보기',type:'talk',who:'산신령',lines:['이 금도끼가 네 도끼냐? 눈 크게 뜨고 네 도끼를 찾아보거라!'],duel:'axe'},
    {id:'echo',x:-12,z:-4.6,r:2.6,label:'선녀 언니',bang:1,act:'말 걸기',type:'talk',who:'선녀 언니',lines:['우리 메아리 듀오의 소절을 따라 불러 볼래? 틀리면 막차 놓친다~'],duel:'echo'},
    {id:'robe',x:13.4,z:5.4,r:3,label:'너럭바위',bang:1,act:'바위 뒤 살펴보기',type:'talk',who:'나무꾼',lines:['날개옷? 나는 모르는 일이오. (눈이 바위 쪽으로 흔들린다)'],duel:'robe'},
    {id:'bridge',x:-9.4,z:-8.2,r:2.2,label:'출렁다리',bang:1,act:'출렁다리 건너기',type:'talk',who:'출렁다리 아저씨',lines:['이 다리는 내 셀카 명당이야! 흔들어도 안 떨어지면 지나가게 해 주지!'],duel:'bridge'},
    {id:'next',x:-16,z:-12,r:1.8,label:'길 3 · 단풍 오르막',act:'단풍 길로 나가기',type:'run',title:'길 3 · 단풍 오르막',desc:'붉은 단풍 사이 돌계단 길을 따라 단풍 정자까지 달리는 구간입니다. 내려오는 등산객은 천천히 비켜 가세요.',href:'trail3',next:'p3'},
    {id:'back',x:0,z:11.2,r:2.4,label:'약수터 쉼터로',act:'쉼터로 내려가기',type:'go',to:'p1',spawn:[-16.5,2.5,Math.PI/2]}]},
 p3:{title:'단풍 정자',sub:'설악산 3구간 · 단풍 오르막',spawn:[0,7.2,Math.PI],mode:'day',night:[['mulgwi',1],['fox',2],['wisp',2]],lamps:[[-1.5,-7],[8.6,-5.4],[-7.6,10.4],[12,8]],bed:[3.2,-6.6,0],
   npcs:[{id:'selfie',model:'n_junpyo',x:-12.2,z:-7.6,ry:.9},{id:'stairs',model:'n_chulbong',x:10.4,z:-3.2,ry:-.5},{id:'tteok',model:'n_sibling',x:12.6,z:6.2,ry:-1.1,h:2.3},{id:'mat',model:'n_clublady',x:-13.6,z:4.6,ry:1.2}],
   ways:[{a:[2.4,-5.2],b:[4.2,-10],w:1.5,h:.8,up:1},{a:[11.8,-3.4],b:[17,-9],w:1.3,h:4.2,lin:1},{a:[-11.4,-6.8],b:[-15,-10.4],w:1.7,h:.5,up:1},{a:[-10.4,8.4],b:[-15.6,11.4],w:1.7,h:.5,up:1}],
   env:{th:3.3,step:3.0,back:20,side:8,front:3,mix:[.85,.05,.06,.04],ground:['#b9642e','#a8562a','#d9914a','#c9a06a'],fog:['#f0c98f',70,190],paths:[[0,13,0,70,2.2]]},
   spots:[
    {id:'pav',x:3.6,z:-8.6,r:2.6,label:'팔각 정자',act:'정자에서 쉬기',type:'lodge',who:'팔각 정자'},
    {id:'selfie',x:-13.6,z:-9,r:2.6,label:'전망 데크',bang:1,act:'말 걸기',type:'talk',who:'준표',lines:['형님, 여기가 인생샷 명당입니다! 저랑 단풍이 다 나오게 찍어 주세요!'],duel:'selfie'},
    {id:'stairs',x:11.4,z:-2.6,r:2.6,label:'긴 돌계단',bang:1,act:'말 걸기',type:'talk',who:'철봉 아저씨',lines:['내 앞으로 추월하면 단톡방에서 체면이 안 서! 정자까지 계단 경주다!'],duel:'stairs'},
    {id:'mat',x:-14.2,z:4.4,r:2.6,label:'돗자리',bang:1,act:'말 걸기',type:'talk',who:'단풍 동호회',lines:['우리 도시락 좀 나눠 담아 줘요! 반찬 틀리면 삐져요!'],duel:'lunch'},
    {id:'tteok',x:12.2,z:6.4,r:2.8,label:'떡 보따리 바위',bang:1,act:'보따리 살펴보기',type:'talk',who:'오누이',lines:['떡 하나 주면 안 잡아먹지~ 하는 호랑이가 고개마다 나와요! 박자 맞춰 떡 좀 던져 주세요!'],duel:'tteok'},
    {id:'photo',x:-13.4,z:10.2,r:2.4,label:'촬영 자리',bang:1,act:'말 걸기',type:'talk',who:'준표',lines:['형님, 썸네일에 쓸 빨간 단풍잎이 필요해요! 빨간 것만 받아 주세요!'],duel:'leaf'},
    {id:'dodge',x:4.5,z:8.6,r:2.2,label:'좁은 돌길',bang:1,act:'돌길 살펴보기',type:'talk',who:'철봉 아저씨',lines:['이 길은 좁아서 눈치가 생명이야! 내려오는 사람들 안 부딪히면 인정해 주지!'],duel:'dodge'},
    {id:'next',x:16.6,z:-8.6,r:1.8,label:'능선 산장으로',act:'능선 산장으로 올라가기 (길 4 달리기는 준비 중)',type:'go',to:'p4',spawn:[0,8.5,Math.PI],note:1},
    {id:'back',x:0,z:11.2,r:2.4,label:'계곡 산장으로',act:'산장으로 내려가기',type:'go',to:'p2',spawn:[-8.4,-7.6,Math.PI/2]}]},
 p4:{title:'능선 산장',sub:'설악산 4구간 · 능선 바람길',spawn:[0,8.5,Math.PI],mode:'day',night:[['boar',3],['ghost',1]],lamps:[[0,11.8],[-9.7,10],[10.3,11.2],[-15.7,.9],[-11.9,-9.9]],bed:[6.6,-3.6,0],
   ways:[{a:[-11.6,5],b:[-14,7.4],w:1.2,h:2.9,lin:1},{a:[-14,7.4],b:[-17,10.2],w:2.3,h:2.9,flat:1}],
   env:{th:3.3,step:3.4,back:20,side:8,front:3,mix:[.12,.12,.06,.7],ground:['#c9a45a','#b8934e','#d9bd7a','#c9a06a'],fog:['#e9dcc0',70,190],paths:[[0,13,0,70,2.2]]},
   spots:[
    {id:'lodge',x:7.4,z:-4.4,r:3,label:'능선 산장',act:'산장 문 두드리기',type:'lodge',who:'능선 산장'},
    {id:'jar',x:1.8,z:-7.6,r:2.6,label:'항아리 줄',bang:1,act:'말 걸기',type:'talk',who:'콩쥐 사장님',lines:['팥쥐가 항아리를 죄다 깨 놨어요! 해 지기 전에 물을 채워야 해요!'],duel:'jar'},
    {id:'ramen',x:9.2,z:4.8,r:2.6,label:'라면 탁자',bang:1,act:'말 걸기',type:'talk',who:'콩쥐 사장님',lines:['점심 손님이 몰려와요! 산장 라면은 순서가 생명! 물, 면, 스프!'],duel:'ramen'},
    {id:'knee',x:-9.5,z:-1.5,r:2.4,label:'강 부장님',bang:1,act:'말 걸기',type:'talk',who:'강 부장님',lines:['쉿! 부하 직원 앞에서 무릎 아픈 티 내면 안 돼! 몰래 보호대 좀 감아 줘.'],duel:'knee'},
    {id:'pack',x:-9.2,z:3.2,r:2,label:'부장님 배낭',bang:1,act:'배낭 살펴보기',type:'talk',who:'강 부장님',lines:['내 배낭 좀 다시 싸 줘! 무거운 건 아래, 가벼운 건 위! 허리 나가면 자네 책임이야!'],duel:'pack'},
    {id:'wind',x:-16,z:9.2,r:2.4,label:'절벽 전망대',bang:1,act:'말 걸기',type:'talk',who:'나그네',lines:['바람 신과 해님 신이 내 외투를 두고 내기를 한다네. 자네가 해님 편 좀 들어 주게. 허허.'],duel:'sunwind'},
    {id:'kite',x:-10.6,z:7.6,r:2,label:'연 날리기 터',bang:1,act:'말 걸기',type:'talk',who:'나그네',lines:['바람은 실컷 읽었다네. 연 날리기 세 판, 누구 연이 더 높이 뜨나 내기하세!'],duel:'kite'},
    {id:'hat',x:-6,z:-8.6,r:2.4,label:'억새밭',bang:1,act:'억새밭 살펴보기',type:'talk',who:'등산객들',lines:['으아아, 바람에 우리 모자가 다 날아가요! 그림자 보고 좀 잡아 줘요!'],duel:'hat'},
    {id:'next',x:-15.4,z:-8.2,r:2.2,label:'길 5 · 너덜길 달리기',act:'다음 길 보기',type:'talk',who:'이정표',lines:['길 5 너덜길 달리기와 바위 그늘 쉼터는 아직 준비 중입니다.']},
    {id:'back',x:0,z:11.6,r:2.2,label:'단풍 정자로',act:'단풍 정자로 내려가기',type:'go',to:'p3',spawn:[14.8,-7.4,Math.PI]}]},
 cave:{title:'약수 동굴',sub:'들머리 마을 안',spawn:[-3.4,8.6,Math.PI],mode:'cave',size:26,ways:[{a:[-3.4,9.6],b:[-3.4,11.7],w:.9,h:0}],
   spots:[
    {id:'out',x:-3.4,z:10.2,r:2,auto:[-3.4,11.3,.6],label:'나가는 문',act:'밖으로 나가기',type:'go',to:'p0',spawn:[8.2,-4.6,0]},
    {id:'chest',x:7.4,z:-.2,r:3.2,label:'보물 상자',act:'상자 열기',type:'talk',who:'보물 상자',lines:['도토리 30개를 찾았다!']},
    {id:'pond',x:-4.4,z:-5.2,r:3.6,label:'지하 샘',act:'샘물 마시기',type:'talk',who:'지하 샘',lines:['차가운 샘물을 마셨다. 기운을 모두 되찾았다!']}]}};

/* ---------- 상태 ---------- */
let placeId=hp.get('p')||(location.hash.match(/#(p0|p1|p2|p3|p4|cave)\b/)||[])[1]||'p0',resMsg=null;
if(hp.has('res')){const st=(hp.get('st')||'').split(':');if(PLACES[st[0]])placeId=st[0];resMsg={win:hp.get('res')==='w',who:st[1]}}
if(hp.has('from')&&PLACES[hp.get('from')])placeId=hp.get('from');
const S=window.__h={place:placeId,x:0,z:0,ry:0,v:0,mode:'load',near:null,dlg:null,walkable:null,go:null,time:hp.get('t')||store.get('lg_time')||'day',hearts:+(store.get('lg_hp')||5),nuts:+(store.get('lg_nuts')||0),clock:+(store.get('lg_clock')||0),inv:0,atk:0,kb:0,kx:0,kz:0,mobs:[]};
let dead=(store.get('lg_dead')||'').split(',').filter(Boolean);
if(resMsg&&/^mob/.test(resMsg.who||'')){if(resMsg.win){dead.push(placeId+':'+resMsg.who.slice(3));store.set('lg_dead',dead.join());S.nuts+=5;store.set('lg_nuts',S.nuts)}else{S.hearts=Math.max(1,S.hearts-1);store.set('lg_hp',S.hearts)}}

/* ---------- three 기본 ---------- */
const cv=$('gl'),R=new THREE.WebGLRenderer({canvas:cv,antialias:!TOUCH,powerPreference:'high-performance'});
R.outputEncoding=THREE.sRGBEncoding;R.toneMapping=THREE.ACESFilmicToneMapping;R.toneMappingExposure=1.05;R.shadowMap.enabled=true;R.shadowMap.type=THREE.PCFSoftShadowMap;
const scene=new THREE.Scene(),cam=new THREE.PerspectiveCamera(34,16/9,.5,400);
const pm=new THREE.PMREMGenerator(R);scene.environment=pm.fromScene(new THREE.RoomEnvironment(),.04).texture;
const hemi=new THREE.HemisphereLight('#fff1d8','#8a6a48',.32),sun=new THREE.DirectionalLight('#ffdcae',1.35);scene.add(hemi,sun,sun.target);
sun.castShadow=true;sun.shadow.mapSize.set(TOUCH?1024:2048,TOUCH?1024:2048);Object.assign(sun.shadow.camera,{left:-30,right:30,top:30,bottom:-30,near:1,far:120});sun.shadow.bias=-.0015;sun.shadow.radius=3;
function resize(){const w=innerWidth,h=innerHeight;R.setPixelRatio(Math.min(devicePixelRatio||1,TOUCH?1.5:2));R.setSize(w,h,false);cam.aspect=w/h;cam.fov=w/h<1?48:34;cam.updateProjectionMatrix()}addEventListener('resize',resize);resize();
const dec=t=>{const bin=atob(t),u=new Uint8Array(bin.length);for(let k=0;k<bin.length;k++)u[k]=bin.charCodeAt(k);return u.buffer};
const parse=buf=>new Promise((res,rej)=>new THREE.GLTFLoader().parse(buf,'',res,rej));
const EXT=window.__EXT||{};
const load=k=>B64[k]?parse(dec(B64[k])):EXT[k]?fetch(EXT[k]).then(r=>r.arrayBuffer()).then(parse).catch(()=>null):Promise.resolve(null);
const clay=(map,o={})=>new THREE.MeshPhysicalMaterial(Object.assign({map,roughness:.55,metalness:0,clearcoat:.38,clearcoatRoughness:.35,envMapIntensity:.2},o));
let sd=7;const rnd=()=>{sd=(sd*16807)%2147483647;return sd/2147483647},ss=(a,b,x)=>{const t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)};

/* ---------- 주인공 ---------- */
const hero=new THREE.Group();scene.add(hero);let mixer,acts={},cur=null;
function fixClip(c){c.tracks.forEach(t=>{if(!t.name.endsWith('.position'))return;const v=t.values,n=t.times.length;if(n<2)return;let mx=0;for(let a=0;a<3;a++)for(let i=0;i<n;i++)mx=Math.max(mx,Math.abs(v[i*3+a]-v[a]));if(mx<1e-4)return;const T0=t.times[0],T1=t.times[n-1];for(let a=0;a<3;a++){const d=v[(n-1)*3+a]-v[a];for(let i=0;i<n;i++)v[i*3+a]-=d*(t.times[i]-T0)/(T1-T0||1)}});return c}
function play(n,f=.18,ts=1){const a=acts[n]||acts.idle;if(!a)return;a.timeScale=ts;if(cur===a)return;a.reset();a.enabled=true;a.setEffectiveWeight(1);a.fadeIn(f);a.play();if(cur)cur.fadeOut(f);cur=a}
const prepChar=(g,h,raw)=>{const s=g.scene;s.traverse(m=>{if(m.isMesh){m.castShadow=true;m.receiveShadow=true;m.frustumCulled=false;m.material=clay(m.material.map,{skinning:true,roughness:.5,clearcoat:.3,clearcoatRoughness:.4,color:new THREE.Color(.86,.86,.86)})}});s.scale.setScalar(h/raw);return s};
const [kim,aw,ar,ai,sunja,sa,aa]=await Promise.all(['kim','a_walk','a_run','a_idle','sunja','s_anim','a_atk'].map(load));
{const k=prepChar(kim,HERO_H,1.7);hero.add(k);mixer=new THREE.AnimationMixer(k);const add=(n,c)=>{if(c)acts[n]=mixer.clipAction(fixClip(c))};add('idle',ai&&ai.animations[0]);add('walk',aw&&aw.animations[0]);add('run',ar&&ar.animations[0]);add('attack',aa&&(aa.animations.find(c=>/^Attack/.test(c.name))||aa.animations[0]));if(acts.attack){acts.attack.setLoop(THREE.LoopOnce,1);acts.attack.clampWhenFinished=true}play('idle',0)}
const heroLight=new THREE.PointLight('#ffd9a0',0,9,2);scene.add(heroLight);

/* ---------- 장소 불러오기 ---------- */
const world=new THREE.Group();scene.add(world);let P=null,H=null,npcs=[],marks=[];
const hAt=(x,z)=>{const i=Math.floor((x-H.x0)/H.cell),j=Math.floor((z-H.z0)/H.cell);if(i<0||j<0||i>=H.W||j>=H.H)return 0;return H.d[j*H.W+i]/12};
const walk1=(x,z)=>Math.abs(hAt(x,z)-H.gy)<.5;
const wayAt=(x,z)=>{for(const w of (P&&P.ways)||[]){const ax=w.a[0],az=w.a[1],bx=w.b[0]-ax,bz=w.b[1]-az,t=Math.max(0,Math.min(1,((x-ax)*bx+(z-az)*bz)/(bx*bx+bz*bz)));if(Math.hypot(x-ax-bx*t,z-az-bz*t)<w.w)return w.flat?w.h:w.arch?w.h*Math.sin(Math.PI*t):w.lin?w.h*t:w.up?w.h*Math.min(1,t/.2):w.h*Math.min(1,Math.min(t,1-t)/.12)}return -1};
const walkable=(x,z)=>{const r=.45;if(wayAt(x,z)>=0)return true;return walk1(x,z)&&walk1(x+r,z)&&walk1(x-r,z)&&walk1(x,z+r)&&walk1(x,z-r)};S.walkable=(x,z)=>walkable(x,z);
function nearestWalk(x,z){if(walkable(x,z))return[x,z];for(let r=.4;r<12;r+=.4)for(let a=0;a<6.3;a+=.35){const px=x+Math.cos(a)*r,pz=z+Math.sin(a)*r;if(walkable(px,pz))return[px,pz]}return[x,z]}
const PROPS={};
async function props(){if(PROPS.ok)return;for(const k of ['maple','maple2','pine','bush','rockA','rockB']){const g=await load(k);if(!g)continue;const q=g.scene;q.updateMatrixWorld(true);const b0=new THREE.Box3().setFromObject(q),hh=b0.max.y-b0.min.y;const parts=[];q.traverse(m=>{if(m.isMesh){const mt=new THREE.Matrix4().makeScale(1/hh,1/hh,1/hh).multiply(new THREE.Matrix4().makeTranslation(0,-b0.min.y,0)).multiply(m.matrixWorld);parts.push({geo:m.geometry,map:m.material.map,mt})}});PROPS[k]=parts}PROPS.ok=1}
function shiftTex(tex,f){const im=tex.image,c=document.createElement('canvas');c.width=im.width;c.height=im.height;const g=c.getContext('2d');g.drawImage(im,0,0);const d=g.getImageData(0,0,c.width,c.height),a=d.data;for(let i=0;i<a.length;i+=4){const q=f(a[i],a[i+1],a[i+2]);a[i]=q[0];a[i+1]=q[1];a[i+2]=q[2]}g.putImageData(d,0,0);const t=new THREE.CanvasTexture(c);t.flipY=tex.flipY;t.encoding=THREE.sRGBEncoding;return t}
const hueF=k=>(r,g,b)=>(r>g*1.5&&r>b*1.5)?[Math.min(255,r*(1+k*.12)),g+(r-g)*k,b*(1-k*.4)]:[r,g,b];
function buildEnv(E,hx,hz,gy){
  const cvs=document.createElement('canvas');cvs.width=4;cvs.height=256;const g2=cvs.getContext('2d'),gr=g2.createLinearGradient(0,0,0,256),SK=E.sky||['#9cc4e4','#f3d9a8','#e9b877'];gr.addColorStop(0,SK[0]);gr.addColorStop(.45,SK[1]);gr.addColorStop(1,SK[2]);g2.fillStyle=gr;g2.fillRect(0,0,4,256);const bt=new THREE.CanvasTexture(cvs);bt.encoding=THREE.sRGBEncoding;scene.background=bt;scene.fog=new THREE.Fog(E.fog[0],E.fog[1],E.fog[2]);
  const out=(x,z)=>Math.max(Math.abs(x)-hx,Math.abs(z)-hz);
  const onPath=(x,z)=>(E.paths||[]).reduce((m,q)=>{const t=Math.max(0,Math.min(1,((x-q[0])*(q[2]-q[0])+(z-q[1])*(q[3]-q[1]))/((q[2]-q[0])**2+(q[3]-q[1])**2))),dx=x-(q[0]+(q[2]-q[0])*t)+Math.sin(z*.25)*1.2*t,dz=z-(q[1]+(q[3]-q[1])*t);return Math.min(m,Math.hypot(dx,dz)/(q[4]||2))},9);
  const hy=(x,z)=>{const d=Math.max(0,out(x,z)-2);const back=ss(4,60,-z-hz)*E.back,side=ss(8,50,Math.abs(x)-hx)*E.side;const n=Math.sin(x*.21+1.3)*Math.sin(z*.17+.4)*1.6+Math.sin(x*.07-z*.11)*2.2+Math.sin(x*.5+z*.43)*.35;return gy-(1-ss(-2.5,.3,out(x,z)))*1.5+ss(0,14,d)*(n*.8)+ss(0,1,d/30)*(back+side)+(z>hz?-ss(0,25,z-hz)*E.front:0)};
  const g=new THREE.PlaneGeometry(240,200,150,125);g.rotateX(-Math.PI/2);const p=g.attributes.position;for(let i=0;i<p.count;i++){const x=p.getX(i),z=p.getZ(i)-35;p.setXYZ(i,x,hy(x,z),z)}g.computeVertexNormals();
  const GC=E.ground||['#a8793a','#7f8a34','#c98a3c','#c9a06a'],C=GC.map(c=>new THREE.Color(c).convertSRGBToLinear()),cc=new THREE.Color(),col=new Float32Array(p.count*3);
  for(let i=0;i<p.count;i++){const x=p.getX(i),z=p.getZ(i),k=.5+.5*Math.sin(x*.9+z*1.3)*Math.sin(x*.37-z*.71+1.2);cc.copy(C[0]).lerp(k<.5?C[1]:C[2],Math.abs(k-.5)*1.6);cc.lerp(C[3],1-ss(.7,1.25,onPath(x,z)));col.set([cc.r,cc.g,cc.b],i*3)}g.setAttribute('color',new THREE.BufferAttribute(col,3));
  const gm=new THREE.Mesh(g,new THREE.MeshPhysicalMaterial({vertexColors:true,roughness:.6,clearcoat:.3,clearcoatRoughness:.35,envMapIntensity:.2,color:new THREE.Color(.7,.7,.7)}));gm.receiveShadow=true;world.add(gm);
  /* 나무·바위: 종류별 InstancedMesh */
  const MX=E.mix||[.6,.22,.1,.08],lists={};['m0','m1','m2','maple2','pine','bush','rockA','rockB'].forEach(k=>{lists['n_'+k]=[];lists['f_'+k]=[]});sd=7;const TX={};
  const stp=E.step*(TOUCH?1.15:1);for(let x=-62;x<62;x+=stp)for(let z=-78;z<30;z+=stp){const px=x+(rnd()-.5)*2.4,pz=z+(rnd()-.5)*2.4,d=out(px,pz);const t=rnd(),u=rnd(),u2=rnd(),u3=rnd();if(d<.6||onPath(px,pz)<1.6)continue;if(u<(d<8?.2:d<20?.6:.85)+(TOUCH?.04:0))continue;const h=E.th*(.8+u2*.55)*(1+Math.min(1,d/35)*.9);
    let k,sc=h;if(t<MX[0])k=['m0','m1','m2','maple2'][Math.floor(u3*4)];else if(t<MX[0]+MX[1]){k='pine';sc=h*1.05}else if(t<MX[0]+MX[1]+MX[2]){k='bush';sc=h*.38}else{k=u3<.5?'rockA':'rockB';sc=h*.45}
    lists[(d<7?'n_':'f_')+k].push([px,hy(px,pz)-.08,pz,sc,u3*6.28])}
  const dm=new THREE.Object3D(),M=new THREE.Matrix4();
  for(const kk in lists){const k=kk.slice(2),near=kk[0]==='n',L=lists[kk],src=PROPS[k.startsWith('m')&&k.length===2?'maple':k];if(!L.length||!src)continue;const hk={m1:.42,m2:.62}[k];
    for(const part of src){const tk=k+src.indexOf(part),map=TX[tk]||(TX[tk]=hk?shiftTex(part.map,hueF(hk)):part.map);const im=new THREE.InstancedMesh(part.geo,clay(map,{color:new THREE.Color(.62,.62,.62)}),L.length);L.forEach((q,i)=>{dm.position.set(q[0],q[1],q[2]);dm.rotation.set(0,q[4],0);dm.scale.setScalar(q[3]);dm.updateMatrix();M.multiplyMatrices(dm.matrix,part.mt);im.setMatrixAt(i,M)});im.castShadow=near;im.receiveShadow=near;im.frustumCulled=false;world.add(im)}}
}
let lamps=[];const skyT={};
function sky(SK){const k=SK.join();if(!skyT[k]){const c=document.createElement('canvas');c.width=4;c.height=256;const g=c.getContext('2d'),gr=g.createLinearGradient(0,0,0,256);gr.addColorStop(0,SK[0]);gr.addColorStop(.45,SK[1]);gr.addColorStop(1,SK[2]);g.fillStyle=gr;g.fillRect(0,0,4,256);skyT[k]=new THREE.CanvasTexture(c);skyT[k].encoding=THREE.sRGBEncoding}scene.background=skyT[k]}
function applyTime(){const n=S.time==='night';
  if(P.mode==='cave'){scene.background=new THREE.Color('#0d0a10');scene.fog=null;hemi.color.set('#5a6a9a');hemi.groundColor.set('#201418');hemi.intensity=.35;sun.color.set('#ffb870');sun.intensity=.75;heroLight.intensity=.9;heroLight.distance=9;R.toneMappingExposure=1.05}
  else{const E=P.env;sky(n?['#060a1c','#111a3a','#2b3560']:(E.sky||['#9cc4e4','#f3d9a8','#e9b877']));scene.fog=new THREE.Fog(n?'#131a38':E.fog[0],n?42:E.fog[1],n?150:E.fog[2]);
    hemi.color.set(n?'#8196dc':'#fff1d8');hemi.groundColor.set(n?'#1b1a33':'#8a6a48');hemi.intensity=n?.2:.32;sun.color.set(n?'#7f9cff':'#ffdcae');sun.intensity=n?.42:1.35;heroLight.intensity=n?1:0;heroLight.distance=11;R.toneMappingExposure=n?.72:1.05;lamps.forEach(l=>l.intensity=n?.8:0);world.traverse(m=>{if(m.material&&m.material.envMapIntensity!==undefined)m.material.envMapIntensity=n?.05:.2})}
  document.body.classList.toggle('night',n);hud()}
function hud(){$('time').textContent=S.time==='night'?'🌙 밤':'☀️ 낮';$('hearts').textContent='♥'.repeat(Math.max(0,S.hearts))+'♡'.repeat(Math.max(0,5-S.hearts));$('nuts').textContent='🌰 '+S.nuts;$('nm').textContent=(TOUCH?'밤: ':'밤 방식: ')+(TOUCH?{hit:'때리기',duel:'대결',hide:'피하기'}[NM]:NMS[NM]);document.body.classList.toggle('nohit',NM!=='hit'&&NM!=='mix');
  store.set('lg_time',S.time);store.set('lg_hp',S.hearts);store.set('lg_nuts',S.nuts);store.set('lg_nm',NM);store.set('lg_clock',S.clock)}
let popT=0;function pop(t){const e=$('toast');e.textContent=t;e.classList.add('on');clearTimeout(popT);popT=setTimeout(()=>e.classList.remove('on'),1500)}
function setTime(t,who,lines,spawn){S.mode='load';$('fade').classList.add('on');setTimeout(()=>{S.time=t;S.clock=0;if(spawn){S.x=spawn[0];S.z=spawn[1];S.ry=spawn[2]||0;camSnap=true}applyTime();spawnMobs();$('fade').classList.remove('on');S.mode='walk';if(lines)say(who,lines)},520)}
/* ---------- 밤에 돌아다니는 것들 ---------- */
const STG={};async function staticSrc(k,hh){if(STG[k]!==undefined)return STG[k];const g=await load(k);if(!g)return STG[k]=null;const o=new THREE.Group(),q=g.scene;q.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(q),sc=hh/(b.max.y-b.min.y);q.scale.multiplyScalar(sc);q.position.set(-(b.min.x+b.max.x)/2*sc,-b.min.y*sc,-(b.min.z+b.max.z)/2*sc);q.traverse(m=>{if(m.isMesh){m.castShadow=true;m.material=clay(m.material.map,{color:new THREE.Color(.9,.9,.9)})}});o.add(q);return STG[k]=o}
const MOBG={};
async function mobSrc(k){if(MOBG[k]!==undefined)return MOBG[k];const D=MOBDEF[k],g=await load('m_'+k);let o;
  if(g){o=new THREE.Group();const q=g.scene;q.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(q),sc=D.h/(b.max.y-b.min.y);q.scale.multiplyScalar(sc);q.position.set(-(b.min.x+b.max.x)/2*sc,-b.min.y*sc,-(b.min.z+b.max.z)/2*sc);
    q.traverse(m=>{if(m.isMesh){m.castShadow=!D.fly;m.material=clay(m.material.map,D.fly?{transparent:true,opacity:.9,emissive:new THREE.Color(.25,.3,.42),emissiveMap:m.material.map}:{color:new THREE.Color(.9,.9,.9)})}});o.add(q)}
  else{o=new THREE.Group();const b=new THREE.Mesh(new THREE.SphereGeometry(D.h*.42,20,14),clay(null,{color:new THREE.Color(D.col)}));b.position.y=D.h*.45;b.castShadow=true;o.add(b);for(const sx of[-1,1]){const e=new THREE.Mesh(new THREE.SphereGeometry(D.h*.07,10,8),new THREE.MeshBasicMaterial({color:'#111'}));e.position.set(sx*D.h*.15,D.h*.55,D.h*.36);o.add(e)}}
  return MOBG[k]=o}
function clearMobs(){S.mobs.forEach(m=>scene.remove(m.g));S.mobs=[]}
async function spawnMobs(){clearMobs();if(S.time!=='night'||!P.night)return;const pid=placeId;let idx=0;
  for(const [k,n] of P.night)for(let i=0;i<n;i++,idx++){if(dead.includes(pid+':'+idx))continue;const src=await mobSrc(k);if(pid!==placeId||S.time!=='night')return;let x=0,z=0;for(let t=0;t<60;t++){x=(Math.random()*2-1)*(H.hx-2);z=(Math.random()*2-1)*(H.hz-2);if(walkable(x,z)&&Math.hypot(x-S.x,z-S.z)>9)break}
    const g=new THREE.Group();g.add(src.clone(true));g.position.set(x,H.gy,z);scene.add(g);S.mobs.push({k,idx,D:MOBDEF[k],g,x,z,ry:0,hp:MOBDEF[k].hp,t:Math.random()*6,wp:null,wt:0,kb:0,kx:0,kz:0,cd:1,wind:0,dash:0,dx:0,dz:0,hit:0})}}
function mobMove(m,nx,nz){if(m.D.fly){m.x=Math.max(-H.hx+1,Math.min(H.hx-1,nx));m.z=Math.max(-H.hz+1,Math.min(H.hz-1,nz));return true}if(walkable(nx,nz)){m.x=nx;m.z=nz;return true}if(walkable(nx,m.z)){m.x=nx;return true}if(walkable(m.x,nz)){m.z=nz;return true}return false}
function hurt(m){S.hearts--;S.inv=1.7;const dx=S.x-m.x,dz=S.z-m.z,d=Math.hypot(dx,dz)||1;S.kb=.22;S.kx=dx/d*13;S.kz=dz/d*13;pop('아야! '+m.D.name+'에게 부딪혔다');hud();
  if(S.hearts<=0){S.hearts=5;S.nuts=Math.floor(S.nuts/2);const bp=P.bed?placeId:(store.get('lg_bed')||'p0'),bed=PLACES[bp].bed;S.mode='load';$('fade').classList.add('on');setTimeout(()=>{S.time='day';S.clock=0;loadPlace(bp,bed).then(()=>say('산장',['눈을 떠 보니 산장이다. 도토리 절반을 잃었다.','밤길은 위험하다. 다음에는 조심하자!']))},500)}}
function mobTalk(m){S.dlg={who:m.D.name,lines:[m.D.say],i:0,ask:1,yes:'대결',no:'도망',then:()=>{const dn=DUELS[m.D.duel]||DUELS.clap;if(dn)leave(dn+'#run&back='+encodeURIComponent(here())+'&st='+encodeURIComponent(placeId+':mob'+m.idx));},cancel:()=>{S.inv=2.5}};S.mode='talk';show()}
function attack(){if((NM!=='hit'&&NM!=='mix')||S.mode!=='walk'||S.atk>0)return;S.atk=.6;S.hitDone=false;if(acts.attack){const a=acts.attack;a.reset();a.enabled=true;a.setEffectiveWeight(1);a.timeScale=a.getClip().duration/.6;a.fadeIn(.06);a.play();if(cur&&cur!==a)cur.fadeOut(.06);cur=a}}
function strike(){const fx=Math.sin(S.ry),fz=Math.cos(S.ry);let n=0;for(const m of S.mobs){if(m.dead)continue;const dx=m.x-S.x,dz=m.z-S.z,d=Math.hypot(dx,dz)||1;if(d>2.9||(dx*fx+dz*fz)/d<.05)continue;n++;m.kb=.26;if(NM==='mix'&&m.D.duel){m.kx=dx/d*7;m.kz=dz/d*7;m.hit=.2;m.cd=1.6;pop(m.D.name+'는 끄떡없다! 대결로 쫓아내야 한다');continue}m.hp--;m.kx=dx/d*11;m.kz=dz/d*11;m.hit=.25;m.dash=0;m.wind=0;m.cd=1.2;
    if(m.hp<=0){m.dead=.01;dead.push(placeId+':'+m.idx);store.set('lg_dead',dead.join());S.nuts+=m.D.nuts;pop(m.D.name+'를 물리쳤다!  🌰 +'+m.D.nuts);hud()}else pop('퍽!')}return n}
function updateMobs(dt){const live=S.mode==='walk';
  for(const m of S.mobs){m.t+=dt;const g=g0(m);if(m.dead){m.dead+=dt;const k=Math.max(0,1-m.dead/.55);g.scale.setScalar(k);g.rotation.y+=dt*18;g.position.y=H.gy+(1-k)*2.2;continue}
    let mv=0;const dx=S.x-m.x,dz=S.z-m.z,d=Math.hypot(dx,dz)||1;m.cd-=dt;m.hit=Math.max(0,m.hit-dt);
    if(m.kb>0){m.kb-=dt;mobMove(m,m.x+m.kx*dt,m.z+m.kz*dt)}
    else if(live){const chase=d<8.5&&S.inv<=0;
      if(m.k==='boar'&&(m.wind>0||m.dash>0||(chase&&m.cd<=0))){if(m.dash>0){m.dash-=dt;mv=9;if(!mobMove(m,m.x+m.dx*mv*dt,m.z+m.dz*mv*dt))m.dash=0;if(m.dash<=0)m.cd=2.2}else if(m.wind>0){m.wind-=dt;m.ry=Math.atan2(dx,dz);if(m.wind<=0){m.dash=.95;m.dx=dx/d;m.dz=dz/d}}else{m.wind=.7}}
      else{let tx,tz,sp=m.D.sp;if(chase&&m.k!=='boar'){tx=S.x;tz=S.z}else{m.wt-=dt;if(!m.wp||m.wt<=0||Math.hypot(m.wp[0]-m.x,m.wp[1]-m.z)<.6){for(let t=0;t<12;t++){const a=Math.random()*6.28,r=3+Math.random()*6,px=m.x+Math.cos(a)*r,pz=m.z+Math.sin(a)*r;if(Math.abs(px)<H.hx-1&&Math.abs(pz)<H.hz-1&&(m.D.fly||walkable(px,pz))){m.wp=[px,pz];break}}m.wt=3+Math.random()*3}tx=m.wp?m.wp[0]:m.x;tz=m.wp?m.wp[1]:m.z;sp*=.55}
        const ex=tx-m.x,ez=tz-m.z,e=Math.hypot(ex,ez);if(e>.3){mv=sp;if(!mobMove(m,m.x+ex/e*sp*dt,m.z+ez/e*sp*dt))m.wt=0;let a=Math.atan2(ex,ez)-m.ry;while(a>Math.PI)a-=6.2832;while(a<-Math.PI)a+=6.2832;m.ry+=a*Math.min(1,dt*8)}}
      if(d<1.25&&S.inv<=0&&m.cd<=1.2){if(NM==='duel'||(NM==='mix'&&m.D.duel)){m.cd=3;mobTalk(m)}else hurt(m)}}
    const y=m.k==='ghost'?.5+Math.sin(m.t*2.2)*.18:m.k==='boar'?(mv?Math.abs(Math.sin(m.t*(mv>5?16:9)))*.14:0):(mv?Math.abs(Math.sin(m.t*6.5))*.5:Math.abs(Math.sin(m.t*3))*.06);
    g.position.set(m.x+(m.wind>0?Math.sin(m.t*60)*.06:0),H.gy+y,m.z);g.rotation.set(0,m.ry,m.k==='ghost'?Math.sin(m.t*1.7)*.09:0);const q=m.hit>0?1+m.hit*1.2:1;g.scale.set(q,m.k==='dokkaebi'&&mv?1+Math.sin(m.t*13)*.06:2-q,q)}
  if(S.mobs.some(m=>m.dead>.6)){S.mobs.filter(m=>m.dead>.6).forEach(m=>scene.remove(m.g));S.mobs=S.mobs.filter(m=>!(m.dead>.6))}}
const g0=m=>m.g;
async function loadPlace(id,spawn){
  S.mode='load';$('fade').classList.add('on');$('load').style.display='block';$('load').textContent='불러오는 중…';
  while(world.children.length){const o=world.children[0];world.remove(o);o.traverse&&o.traverse(m=>{if(m.geometry&&!m.isInstancedMesh)m.geometry.dispose&&0})}
  npcs.forEach(n=>scene.remove(n.g));npcs=[];clearMobs();marks.forEach(m=>m.el.remove());marks=[];
  P=PLACES[id];placeId=S.place=id;const h=HM[id];H=Object.assign({},h,{d:new Uint8Array(dec(h.data))});
  const buf=await (await fetch(FILES[id])).arrayBuffer();const g=await parse(buf),o=g.scene;o.scale.setScalar(h.k);o.position.set(h.off[0],h.off[1],h.off[2]);const cave=P.mode==='cave';
  o.traverse(m=>{if(m.isMesh){m.castShadow=m.receiveShadow=true;const q=m.material;m.material=clay(q.map,{color:new THREE.Color(cave?1:.72,cave?1:.72,cave?1:.72)});if(cave){m.material.emissiveMap=q.map;m.material.emissive=new THREE.Color(.3,.3,.3)}}});world.add(o);
  if(!cave){await props();buildEnv(P.env,h.hx,h.hz,h.gy)}
  lamps=(P.lamps||[]).slice(0,TOUCH?3:6).map(q=>{const l=new THREE.PointLight('#ffb25a',0,13,2);l.position.set(q[0],h.gy+1.7,q[1]);world.add(l);return l});applyTime();
  for(const n of P.npcs||[]){if(!n.model)continue;const src=await staticSrc(n.model,n.h||2.6);if(!src)continue;const g2=new THREE.Group();g2.add(src.clone(true));const p=nearestWalk(n.x,n.z);g2.position.set(p[0],h.gy,p[1]);g2.rotation.y=n.ry||0;scene.add(g2);npcs.push({id:n.id,g:g2,mx:null,A:{},x:p[0],z:p[1],t:Math.random()*6})}
  for(const n of P.npcs||[]){if(n.model||n.skip||!sunja)continue;const src=await load('sunja');const s=prepChar(src,2.5,1.7);const g2=new THREE.Group();g2.add(s);const p=nearestWalk(n.x,n.z);g2.position.set(p[0],h.gy,p[1]);g2.rotation.y=n.ry||0;scene.add(g2);const mx=new THREE.AnimationMixer(s);const cs=sa?sa.animations:src.animations;const A={};['idle','wave','cheer'].forEach((nm,i)=>{if(cs[i])A[nm]=mx.clipAction(fixClip(cs[i].clone()))});(A.idle||Object.values(A)[0]).play();npcs.push({id:n.id,g:g2,mx,A,x:p[0],z:p[1]})}
  for(const sp of P.spots){const n=npcs.find(q=>q.id===sp.id);if(n){sp.x=n.x;sp.z=n.z}const el=document.createElement('div');el.className='mark'+(sp.bang?' bang':'')+(sp.type==='run'?' run':'');el.textContent=sp.bang?'!':sp.label;$('marks').appendChild(el);marks.push({el,sp,y:sp.bang?3.4:(sp.type==='talk'?4.2:4.6)})}
  const sw=spawn||P.spawn,p=nearestWalk(sw[0],sw[1]);S.x=p[0];S.z=p[1];S.ry=sw[2]||0;S.v=0;hero.position.set(S.x,h.gy,S.z);hero.rotation.y=S.ry;camSnap=true;
  $('ttl').textContent=P.title;$('sub').textContent=P.sub;$('load').style.display='none';await new Promise(r=>setTimeout(r,60));$('fade').classList.remove('on');S.mode='walk';spawnMobs();
  if(resMsg){const m=resMsg;resMsg=null;if(/^mob/.test(m.who||''))say('밤길 대결',[m.win?'대결 승리! 녀석이 꽁지 빠지게 달아났다. 🌰 +5':'대결 패배... 기운이 한 칸 줄었다.']);else say(m.who==='sunja'?'순자 할머니':'대결',[m.win?'대결 승리! "아이고, 젊은 사람이 제법이네. 지나가!"':'대결 패배... "한 번 더 해 볼 텐가?"'])}
}

/* ---------- 입력 ---------- */
const K={};let joy={x:0,z:0,on:false};
addEventListener('keydown',e=>{const k=e.key.toLowerCase();if(['arrowup','arrowdown','arrowleft','arrowright',' '].includes(k))e.preventDefault();if(e.repeat)return;K[k]=1;if(k==='x'||k==='enter'||k===' ')action();if(k==='c'||k==='escape')cancel();if(k==='z')attack();if(k==='n')flipTime();});
addEventListener('keyup',e=>{K[e.key.toLowerCase()]=0});addEventListener('blur',()=>{for(const k in K)K[k]=0});
{const pad=$('joy'),nub=$('nub');let id=null,cx=0,cy=0;const set=(x,y)=>{const dx=x-cx,dy=y-cy,d=Math.hypot(dx,dy),m=46,k=d>m?m/d:1;nub.style.transform=`translate(${dx*k}px,${dy*k}px)`;const n=Math.min(1,d/m);joy.x=d?dx/d*n:0;joy.z=d?dy/d*n:0;joy.on=n>.18};
 pad.addEventListener('pointerdown',e=>{id=e.pointerId;pad.setPointerCapture(id);const r=pad.getBoundingClientRect();cx=r.left+r.width/2;cy=r.top+r.height/2;set(e.clientX,e.clientY);e.preventDefault()});
 pad.addEventListener('pointermove',e=>{if(e.pointerId===id)set(e.clientX,e.clientY)});const end=e=>{if(e.pointerId!==id)return;id=null;joy={x:0,z:0,on:false};nub.style.transform=''};pad.addEventListener('pointerup',end);pad.addEventListener('pointercancel',end);
 $('act').addEventListener('pointerdown',e=>{e.preventDefault();action()});$('dlg').addEventListener('pointerdown',e=>{e.preventDefault();action()});$('no').addEventListener('pointerdown',e=>{e.preventDefault();e.stopPropagation();cancel()});
 $('atk').addEventListener('pointerdown',e=>{e.preventDefault();attack()});$('time').addEventListener('pointerdown',e=>{e.preventDefault();flipTime()});
 if(TOUCH)document.body.classList.add('touch')}
function flipTime(){if(S.mode!=='walk'||P.mode==='cave')return;S.time==='night'?setTime('day','아침',['날이 밝았다. 밤에 돌아다니던 것들이 모두 사라졌다.']):setTime('night','해가 졌다',['밤이 되었다. 산짐승과 도깨비가 돌아다닌다.','등산로는 아침까지 닫힌다. 산장에서 자면 아침이 된다.'])}
function nextNM(){const L=Object.keys(NMS);NM=L[(L.indexOf(NM)+1)%L.length];hud();pop('밤 방식: '+NMS[NM])}

/* ---------- 말 걸기, 이동 ---------- */
function say(who,lines,then){S.dlg={who,lines:lines.slice(),i:0,then};S.mode='talk';show()}
function show(){const d=S.dlg;$('who').textContent=d.who;$('txt').textContent=d.lines[d.i];$('dlg').classList.add('on');const lastL=d.ask&&d.i===d.lines.length-1;$('no').style.display=lastL?'inline-block':'none';$('no').textContent=(TOUCH?'':'C ')+(d.no||'아직');$('yes').textContent=(TOUCH?'':'X ')+(lastL?(d.yes||'시작'):'다음')}
function closeDlg(){$('dlg').classList.remove('on');S.dlg=null;S.mode='walk'}
function cancel(){if(S.mode==='talk'){const c=S.dlg&&S.dlg.cancel;closeDlg();if(c)c()}}
const here=()=>location.href.split('#')[0];
function leave(url){S.mode='load';$('fade').classList.add('on');setTimeout(()=>{location.href=url},380)}
function action(){
  if(S.mode==='talk'){const d=S.dlg;if(d.i<d.lines.length-1){d.i++;show();return}const t=d.then;closeDlg();if(t)t();return}
  if(S.mode!=='walk'||!S.near)return;const sp=S.near;
  if(sp.type==='go'){loadPlace(sp.to,sp.spawn);return}
  if(sp.type==='run'&&S.time==='night'){say('등산로 입구',['밤에는 산짐승과 도깨비가 돌아다녀서 산에 오를 수 없다.','산장에서 자고 아침에 출발하자.']);return}
  if(sp.type==='lodge'){const n=S.time==='night';S.dlg={who:sp.who||'산장',lines:[n?'따뜻한 방이 있다. 자고 아침에 출발할까? (기운도 모두 회복됩니다)':'아직 해가 떠 있다. 밤이 될 때까지 쉬어 갈까?'],i:0,ask:1,yes:n?'잔다':'쉰다',then:()=>{store.set('lg_bed',placeId);if(n){S.hearts=5;setTime('day','아침',['푹 잤다! 기운을 모두 되찾았다. 등산로가 다시 열렸다.'],P.bed)}else setTime('night','해가 졌다',['밤이 되었다. 산짐승과 도깨비가 돌아다닌다.','등산로는 아침까지 닫힌다. 산장에서 자면 아침이 된다.'],P.bed)}};S.mode='talk';show();return}
  if(sp.type==='run'){S.dlg={who:sp.title,lines:[sp.desc],i:0,ask:1,then:()=>{if(FILES[sp.href])leave(FILES[sp.href]+'#next='+encodeURIComponent(here()+'#p='+sp.next));else say('안내',['달리기 구간 파일이 연결되지 않았습니다.'])}};S.mode='talk';show();return}
  if(sp.type==='talk'){const n=npcs.find(q=>q.id===sp.id);if(n){const a=Math.atan2(S.x-n.x,S.z-n.z);n.g.rotation.y=a;S.ry=a+Math.PI;if(n.A.wave){n.A.wave.reset().fadeIn(.2).play();setTimeout(()=>n.A.wave.fadeOut(.4),2200)}}
    const go=sp.duel&&DUELS[sp.duel]?()=>leave(DUELS[sp.duel]+'#run&back='+encodeURIComponent(here())+'&st='+encodeURIComponent(placeId+':'+sp.id)):null;
    if(go){S.dlg={who:sp.who,lines:sp.lines.filter(l=>l[0]!=='('),i:0,ask:1,then:go};S.mode='talk';show()}else say(sp.who,sp.lines)}
}
let camSnap=true,autoT=0,autoI=0;const camP=new THREE.Vector3(),camL=new THREE.Vector3(),tv=new THREE.Vector3();
const AUTOPATH={p0:[[0,5],[-8,3],[-12.5,5.5],[2,2],[8,-5.5],[9.3,-7.4]],cave:[[0,2],[4,0],[-3.4,7.8]],p1:[[-4,-2],[8,-3],[0,10]]};
function step(dt){
  let ix=0,iz=0;if(S.mode==='walk'){ix=(K.arrowright||K.d?1:0)-(K.arrowleft||K.a?1:0);iz=(K.arrowdown||K.s?1:0)-(K.arrowup||K.w?1:0);if(joy.on){ix=joy.x;iz=joy.z}
    if(S.go){const dx=S.go[0]-S.x,dz=S.go[1]-S.z,d=Math.hypot(dx,dz);if(d<.5)S.go=null;else{ix=dx/d;iz=dz/d}}}
  S.inv=Math.max(0,S.inv-dt);if(S.kb>0){S.kb-=dt;const nx=S.x+S.kx*dt,nz=S.z+S.kz*dt;if(walkable(nx,nz)){S.x=nx;S.z=nz}}
  if(S.atk>0){S.atk-=dt;if(!S.hitDone&&S.atk<.3){S.hitDone=true;strike()}}
  if(S.mode==='walk'&&P.mode!=='cave'&&S.time==='day'&&!TEST){S.clock+=dt;if(S.clock>DAYLEN)flipTime()}
  const m=Math.hypot(ix,iz);if(m>1){ix/=m;iz/=m}const sp=Math.min(1,m)*SPEED*(S.atk>0?.35:1);
  if(sp>.1){const nx=S.x+ix*sp*dt,nz=S.z+iz*sp*dt;if(walkable(nx,nz)){S.x=nx;S.z=nz}else if(walkable(nx,S.z))S.x=nx;else if(walkable(S.x,nz))S.z=nz;
    const ty=Math.atan2(ix,iz);let d=ty-S.ry;while(d>Math.PI)d-=6.2832;while(d<-Math.PI)d+=6.2832;S.ry+=d*Math.min(1,dt*12)}
  S.v+=(sp-S.v)*Math.min(1,dt*10);if(S.atk>0){}else if(S.v<.4)play('idle',.25);else if(S.v<4)play('walk',.2,.8+S.v/5);else play('run',.2,.8+S.v/14);
  {const wy=Math.max(0,wayAt(S.x,S.z));S.yo=(S.yo||0)+(wy-(S.yo||0))*Math.min(1,dt*12)}hero.position.set(S.x,H.gy+S.yo,S.z);hero.rotation.y=S.ry;hero.visible=!(S.inv>0&&Math.floor(S.inv*12)%2);updateMobs(dt);heroLight.position.set(S.x,H.gy+2.4,S.z+.8);
  /* 가까운 곳 찾기 */
  let best=null,bd=1e9;for(const s of P.spots){const d=Math.hypot(s.x-S.x,s.z-S.z);if(d<s.r&&d<bd){bd=d;best=s}}S.near=best;
  {let au=null;for(const s of P.spots)if(s.auto&&Math.hypot(s.auto[0]-S.x,s.auto[1]-S.z)<s.auto[2]+(S.autoLock===s.id?.9:0))au=s;if(!au)S.autoLock=null;else if(S.autoLock!==au.id&&S.mode==='walk'){S.autoLock=au.id;S.near=au;action();return}}
  const pr=$('prompt');if(best&&S.mode==='walk'){pr.textContent=(TOUCH?'':'X  ')+best.act;pr.classList.add('on');$('act').classList.add('on');$('act').textContent=best.act}else{pr.classList.remove('on');$('act').classList.remove('on')}
  /* 카메라 */
  const cave=P.mode==='cave',port=cam.aspect<1;tv.set(S.x,H.gy+(cave?17:15)*(port?1.25:1),S.z+(cave?13:19)*(port?1.25:1));camL.set(S.x,H.gy+1.5,S.z-(cave?1:3));
  if(camSnap){camP.copy(tv);camSnap=false}else camP.lerp(tv,Math.min(1,dt*5));cam.position.copy(camP);cam.lookAt(camL.x+(camP.x-tv.x),camL.y,camL.z+(camP.z-tv.z));
  if(TOP){cam.position.set(0,H.gy+(cave?42:75),.01);cam.lookAt(0,H.gy,0)}
  sun.position.set(S.x-22,H.gy+34,S.z+18);sun.target.position.set(S.x,H.gy,S.z);
  mixer.update(dt);npcs.forEach(n=>{if(n.mx)n.mx.update(dt);else{n.t+=dt;const k=1+Math.sin(n.t*2.4)*.018;n.g.scale.set(2-k,k,2-k)}});
  /* 표지 */
  const w=innerWidth,h=innerHeight;for(const mk of marks){tv.set(mk.sp.x,H.gy+mk.y,mk.sp.z).project(cam);const vis=tv.z<1&&Math.abs(tv.x)<1.1&&Math.abs(tv.y)<1.1&&S.mode!=='load';mk.el.style.display=vis?'block':'none';if(vis){mk.el.style.left=(tv.x+1)/2*w+'px';mk.el.style.top=(1-tv.y)/2*h+'px';mk.el.classList.toggle('near',S.near===mk.sp)}}
  if(AUTO&&S.mode==='walk'&&!S.go){autoT-=dt;if(autoT<=0){const L=AUTOPATH[placeId]||[];if(autoI<L.length){S.go=L[autoI++];autoT=.3}}}
  if(AUTO&&S.mode==='talk'){autoT-=dt;if(autoT<=0){autoT=.8;cancel()}}
}
if(TEST){R.shadowMap.enabled=false;R.setPixelRatio(.5)}
let last=performance.now();function loop(now){const dt=Math.min(TEST?.08:.05,(now-last)/1000);last=now;if(S.mode!=='load'&&P)step(dt);R.render(scene,cam);S.tri=R.info.render.triangles;S.calls=R.info.render.calls;requestAnimationFrame(loop)}
try{await loadPlace(placeId,null)}catch(e){$('load').textContent='불러오지 못했습니다: '+e.message;console.error(e);return}
requestAnimationFrame(loop);
})();
