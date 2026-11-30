// usage: node strip.mjs in.glb out.glb  -> keeps skeleton + animations only
import {NodeIO} from '@gltf-transform/core';import {prune} from '@gltf-transform/functions';
const io=new NodeIO();const doc=await io.read(process.argv[2]);const r=doc.getRoot();
r.listNodes().forEach(n=>{if(n.getMesh()){n.setMesh(null);n.setSkin(null)}});
r.listMeshes().forEach(m=>m.dispose());r.listMaterials().forEach(m=>m.dispose());r.listTextures().forEach(t=>t.dispose());r.listSkins().forEach(s=>s.dispose());
await doc.transform(prune({keepLeaves:true,keepAttributes:true}));
console.log(r.listAnimations().map(a=>a.getName()+':'+a.listChannels().length).join(', '));
await io.write(process.argv[3],doc);
