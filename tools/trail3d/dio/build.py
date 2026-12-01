# usage: python3 build.py outdir [duelfile] -> outdir/trail-3d.html + dio1.glb + dio2.glb (tiles are fetched, the rest is inlined)
import base64,json,os,sys,shutil,subprocess
d=os.path.dirname(os.path.abspath(__file__));M=os.environ.get('TRAIL_GLB',d+'/../m3d');N='/tmp/claude-0/node_modules/three/'
rd=lambda p:open(p,encoding='utf-8').read()
subprocess.check_call([sys.executable,'mk.py'],cwd=d)
VAR=os.environ.get('TRAIL_VARIANT','');F1,F2={'valley':('dio3','trail2-3d.html'),'maple':('dio4','trail3-3d.html')}.get(VAR,('dio1','trail-3d.html'));HK=',hiker:"n_hiker.glb"' if VAR=='maple' else ''
files={'kim':'kim.glb','a_walk':'a_walk.glb','a_run':'a_run.glb','a_all':'a_all.glb','sunja':'sunja.glb','rockA':'rockA.glb','rockB':'rockB.glb','pine':'pine.glb','maple':'maple.glb','maple2':'maple2.glb','bush':'bush.glb','lantern':'lantern.glb','cliff':'cliff.glb','a_idle':'a_idle.glb','s_anim':'s_anim.glb','hat':'prop_hat_bucket.glb','bag':'prop_backpack_brown.glb'}
glb={k:base64.b64encode(open(os.path.join(M,f),'rb').read()).decode() for k,f in files.items()}
js='\n'.join(rd(N+'examples/js/'+f).replace('</script','<\\/script') for f in ['loaders/GLTFLoader.js','environments/RoomEnvironment.js','shaders/CopyShader.js','shaders/BokehShader.js','shaders/GammaCorrectionShader.js','postprocessing/EffectComposer.js','postprocessing/RenderPass.js','postprocessing/ShaderPass.js','postprocessing/BokehPass.js'])
t=rd(M+'/trail.html').replace('%%THREE%%',rd(N+'build/three.min.js').replace('</script','<\\/script')).replace('%%LOADER%%',js).replace('%%GLB%%',json.dumps(glb)+';window.__TILES={forest:"'+F1+'.glb",rest:"dio2.glb",low:"'+F1+'_low.glb"'+HK+'}').replace('%%DUEL%%',json.dumps(sys.argv[2] if len(sys.argv)>2 else '')).replace('%%JS%%',rd(d+'/trail.js'))
o=sys.argv[1];os.makedirs(o,exist_ok=True);open(o+'/'+F2,'w',encoding='utf-8').write(t)
for f in [F1+'.glb','dio2.glb',F1+'_low.glb']:
    if os.path.abspath(o)!=d: shutil.copy(d+'/'+f.replace('.glb','_c.glb'),o+'/'+f)  # recoloured tiles (recolor.js)
print(o,len(t)//1024,'KB')
