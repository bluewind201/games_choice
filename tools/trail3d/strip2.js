const {NodeIO}=require('/tmp/claude-0/node_modules/@gltf-transform/core');const {prune}=require('/tmp/claude-0/node_modules/@gltf-transform/functions');
(async()=>{const io=new NodeIO();const doc=await io.read(process.argv[2]);const r=doc.getRoot();r.listNodes().forEach(n=>{if(n.getMesh()){n.setMesh(null);n.setSkin(null)}});
r.listMeshes().forEach(m=>m.dispose());r.listMaterials().forEach(m=>m.dispose());r.listTextures().forEach(t=>t.dispose());r.listSkins().forEach(s=>s.dispose());await doc.transform(prune({keepLeaves:true,keepAttributes:true}));await io.write(process.argv[3],doc)})();
