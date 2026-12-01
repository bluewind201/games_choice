// node recolor.js in.glb out.glb : gives the red clay maples a mix of red, orange and yellow by position (smooth noise in model space)
const {NodeIO}=require('/tmp/claude-0/node_modules/@gltf-transform/core');const {ALL_EXTENSIONS}=require('/tmp/claude-0/node_modules/@gltf-transform/extensions');const sharp=require('/tmp/claude-0/node_modules/sharp');
(async()=>{const io=new NodeIO().registerExtensions(ALL_EXTENSIONS);const doc=await io.read(process.argv[2]);const tex=doc.getRoot().listTextures()[0];
const {data,info}=await sharp(Buffer.from(tex.getImage())).removeAlpha().raw().toBuffer({resolveWithObject:true});const W=info.width,H=info.height;
const map=new Uint8Array(W*H);const SEED=+(process.argv[4]||0);
const noise=(x,z)=>Math.sin(x*6.1+1.3+SEED)*Math.sin(z*7.7+.7+SEED*2)+.6*Math.sin(x*11.3+z*4.9+2.1+SEED*3)+.3*Math.sin(x*3.1-z*2.3);
for(const mesh of doc.getRoot().listMeshes())for(const pr of mesh.listPrimitives()){const P=pr.getAttribute('POSITION').getArray(),U=pr.getAttribute('TEXCOORD_0').getArray(),I=pr.getIndices().getArray();
 for(let t=0;t<I.length;t+=3){const a=I[t],b=I[t+1],c=I[t+2];const cx=(P[a*3]+P[b*3]+P[c*3])/3,cz=(P[a*3+2]+P[b*3+2]+P[c*3+2])/3;const v=Math.max(1,Math.min(255,Math.round(128+noise(cx,cz)*66)));
  const x0=U[a*2]*W,y0=U[a*2+1]*H,x1=U[b*2]*W,y1=U[b*2+1]*H,x2=U[c*2]*W,y2=U[c*2+1]*H;const mnx=Math.max(0,Math.floor(Math.min(x0,x1,x2))-1),mxx=Math.min(W-1,Math.ceil(Math.max(x0,x1,x2))+1),mny=Math.max(0,Math.floor(Math.min(y0,y1,y2))-1),mxy=Math.min(H-1,Math.ceil(Math.max(y0,y1,y2))+1);
  const d=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0);if(Math.abs(d)<1e-9)continue;
  for(let y=mny;y<=mxy;y++)for(let x=mnx;x<=mxx;x++){const px=x+.5,py=y+.5;const w1=((px-x0)*(y2-y0)-(x2-x0)*(py-y0))/d,w2=((x1-x0)*(py-y0)-(px-x0)*(y1-y0))/d,w0=1-w1-w2;const e=-.6/Math.sqrt(Math.abs(d));if(w0>=e&&w1>=e&&w2>=e)map[y*W+x]=v}}}
for(let it=0;it<6;it++){const m2=map.slice();for(let y=1;y<H-1;y++)for(let x=1;x<W-1;x++){const i=y*W+x;if(map[i])continue;m2[i]=map[i-1]||map[i+1]||map[i-W]||map[i+W]}map.set(m2)}
let n=0;for(let i=0;i<W*H;i++){let r=data[i*3]/255,g=data[i*3+1]/255,b=data[i*3+2]/255;const mx=Math.max(r,g,b),mn=Math.min(r,g,b),dl=mx-mn;if(dl<.001)continue;let h=mx===r?((g-b)/dl+6)%6:mx===g?(b-r)/dl+2:(r-g)/dl+4;h*=60;const s=dl/mx;let v=mx;
 if((h<17||h>338)&&s>.5&&v>.18){const k=Math.max(0,Math.min(1,((map[i]||128)-128)/66*.9+.15));const sh=k<.25?0:(k-.25)/.75;const hh=h>180?h-360:h;h=(hh+sh*38+360)%360;v=Math.min(1,v*(.84+sh*.3));n++
  const c=v*s,xx=c*(1-Math.abs((h/60)%2-1)),m=v-c;let R,G,B;const q=Math.floor(h/60)%6;[R,G,B]=q===0?[c,xx,0]:q===1?[xx,c,0]:q===2?[0,c,xx]:q===3?[0,xx,c]:q===4?[xx,0,c]:[c,0,xx];data[i*3]=Math.round((R+m)*255);data[i*3+1]=Math.round((G+m)*255);data[i*3+2]=Math.round((B+m)*255)}
 else if(h>=17&&h<36&&s>.6){const k=.84,vv=v*.94,g2=vv-(vv-g*vv/v)*k,b2=vv-(vv-b*vv/v)*k;data[i*3]=Math.round(vv*255);data[i*3+1]=Math.round(g2*255);data[i*3+2]=Math.round(b2*255)}}
tex.setImage(await sharp(data,{raw:{width:W,height:H,channels:3}}).webp({quality:90}).toBuffer()).setMimeType('image/webp');await io.write(process.argv[3],doc);console.log(process.argv[3],W,H,'red px',n);
if(process.argv[5])await sharp(data,{raw:{width:W,height:H,channels:3}}).resize(700).jpeg().toFile(process.argv[5])})();
