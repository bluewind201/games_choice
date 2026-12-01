// node clear.js tile.glb pz gy -> prints the clear walking lane across the tile: lateral offset (model units, relative to pz line) per x sample
const {NodeIO}=require('/tmp/claude-0/node_modules/@gltf-transform/core');const {ALL_EXTENSIONS}=require('/tmp/claude-0/node_modules/@gltf-transform/extensions');
(async()=>{const io=new NodeIO().registerExtensions(ALL_EXTENSIONS);const doc=await io.read(process.argv[2]);const pz=+process.argv[3],gy=+process.argv[4];
let P=null;for(const m of doc.getRoot().listMeshes())for(const pr of m.listPrimitives())P=pr.getAttribute('POSITION').getArray();
let mn=[1e9,1e9,1e9],mx=[-1e9,-1e9,-1e9];for(let i=0;i<P.length;i+=3)for(let k=0;k<3;k++){mn[k]=Math.min(mn[k],P[i+k]);mx[k]=Math.max(mx[k],P[i+k])}
const C=.012,NX=Math.ceil((mx[0]-mn[0])/C),NZ=Math.ceil((mx[2]-mn[2])/C),H=new Float32Array(NX*NZ).fill(-1e9);
for(let i=0;i<P.length;i+=3){const x=Math.min(NX-1,Math.floor((P[i]-mn[0])/C)),z=Math.min(NZ-1,Math.floor((P[i+2]-mn[2])/C));if(P[i+1]>H[z*NX+x])H[z*NX+x]=P[i+1]}
const g=mn[1]+gy*(mx[1]-mn[1]),TH=.04,R=4; // clear = nothing taller than 0.04 (0.32 world) within R cells
const blocked=(x,z)=>{for(let dz=-R;dz<=R;dz++)for(let dx=-2;dx<=2;dx++){const xx=x+dx,zz=z+dz;if(xx<0||xx>=NX||zz<0||zz>=NZ)continue;if(H[zz*NX+xx]-g>TH)return true}return false};
const zc0=Math.round(pz*(mx[2]-mn[2])/C);const INF=1e9;let cost=new Float64Array(NZ).fill(INF),back=[];
for(let z=0;z<NZ;z++)cost[z]=(blocked(0,z)?500:0)+Math.abs(z-zc0)*.6;
for(let x=1;x<NX;x++){const nc=new Float64Array(NZ).fill(INF),bk=new Int16Array(NZ);for(let z=0;z<NZ;z++){let best=INF,bi=z;for(let d=-1;d<=1;d++){const zz=z+d;if(zz<0||zz>=NZ)continue;const c=cost[zz]+Math.abs(d)*1.5;if(c<best){best=c;bi=zz}}nc[z]=best+(blocked(x,z)?500:0)+Math.abs(z-zc0)*.05;bk[z]=bi}back.push(bk);cost=nc}
let z=0,b=INF;for(let i=0;i<NZ;i++){const c=cost[i]+Math.abs(i-zc0)*.6;if(c<b){b=c;z=i}}const path=new Array(NX);path[NX-1]=z;for(let x=NX-1;x>0;x--){z=back[x-1][z];path[x-1]=z}
let nb=0;for(let x=0;x<NX;x++)if(blocked(x,path[x]))nb++;
const S=48,out=[];for(let i=0;i<=S;i++){const x=Math.min(NX-1,Math.round(i/S*(NX-1)));let a=0,n=0;for(let d=-3;d<=3;d++){const xx=x+d;if(xx>=0&&xx<NX){a+=path[xx];n++}}out.push(+(((a/n)-zc0)*C).toFixed(4))}
console.log(JSON.stringify({blockedCols:nb,NX,NZ,lane:out}))})();
