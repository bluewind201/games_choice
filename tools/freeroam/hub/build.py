# usage: python3 build.py outdir [wasm] -> outdir/hub.html + place models (p0, p1, cave). "wasm" names the models .wasm for hosts that refuse .glb
import base64,json,os,sys,shutil
d=os.path.dirname(os.path.abspath(__file__));M=os.environ.get('HUB_GLB',d+'/../m3d');N='/tmp/claude-0/node_modules/three/'
rd=lambda p:open(p,encoding='utf-8').read();o=sys.argv[1];ext='.wasm' if len(sys.argv)>2 and sys.argv[2]=='wasm' else '.glb';os.makedirs(o,exist_ok=True)
files={'kim':'kim.glb','a_walk':'a_walk.glb','a_run':'a_run.glb','a_idle':'a_idle.glb','sunja':'sunja.glb','s_anim':'s_anim.glb','maple':'maple.glb','maple2':'maple2.glb','pine':'pine.glb','bush':'bush.glb','rockA':'rockA.glb','rockB':'rockB.glb'}
files.update({k:f for k,f in {'a_atk':'a_atk.glb','m_dokkaebi':'m_dokkaebi.glb','m_ghost':'m_ghost.glb','m_boar':'m_boar.glb','m_mulgwi':'m_mulgwi.glb','m_fox':'m_fox.glb','m_wisp':'m_wisp.glb','n_woodcutter':'n_woodcutter.glb','n_seonnyeo':'n_seonnyeo.glb','n_bongsun':'n_bongsun.glb','n_junpyo':'n_junpyo.glb','n_chulbong':'n_chulbong.glb','n_sibling':'n_sibling.glb','n_clublady':'n_clublady.glb'}.items() if os.path.exists(os.path.join(M,f))})
# creature and NPC models go out as separate files so the page stays under the host's 16MB page limit
extk=[k for k in files if k[:2] in ('m_','n_')];ext_map={k:k+ext for k in extk}
glb={k:base64.b64encode(open(os.path.join(M,f),'rb').read()).decode() for k,f in files.items() if k not in extk}
hm={k:json.load(open(f'{d}/{k}.json')) for k in ['p0','p1','p2','p3','p4','cave']}
places={k:k+ext for k in hm};places['trail']='trail-3d.html';places['trail2']='trail2-3d.html';places['trail3']='trail3-3d.html'
duels={k:k+'-2d-duel.html' for k in ['clap','tutorial','water','ssireum','lantern','skip','axe','echo','robe','pajeon','bridge','stairs','selfie','leaf','dodge','lunch','tteok','knee','jar','ramen','pack','sunwind','kite','hat']}
js='\n'.join(rd(N+'examples/js/'+f).replace('</script','<\\/script') for f in ['loaders/GLTFLoader.js','environments/RoomEnvironment.js'])
t=rd(d+'/hub.html').replace('%%THREE%%',rd(N+'build/three.min.js').replace('</script','<\\/script')).replace('%%LOADER%%',js).replace('%%GLB%%',json.dumps(glb)).replace('%%HM%%',json.dumps(hm)).replace('%%PLACES%%',json.dumps(places)).replace('%%DUELS%%',json.dumps(duels)).replace('%%EXT%%',json.dumps(ext_map)).replace('%%JS%%',rd(d+'/hub.js'))
open(o+'/hub.html','w',encoding='utf-8').write(t)
for k in hm:shutil.copy(f'{d}/{k}.glb',f'{o}/{k}{ext}')
for k in extk:shutil.copy(os.path.join(M,files[k]),f'{o}/{k}{ext}')
print(o,len(t)//1024,'KB')
