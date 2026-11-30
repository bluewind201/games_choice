import base64,json,os,sys
d=os.path.dirname(os.path.abspath(__file__));G=os.environ.get("TRAIL_GLB",d);N='/tmp/claude-0/node_modules/three/'
rd=lambda p:open(p,encoding='utf-8').read()
files={'kim':'kim.glb','a_walk':'a_walk.glb','a_run':'a_run.glb','a_all':'a_all.glb','sunja':'sunja.glb','pine':'pine.glb','lantern':'lantern.glb','maple':'maple.glb','maple2':'maple2.glb','bush':'bush.glb','rockA':'rockA.glb','rockB':'rockB.glb','cliff':'cliff.glb','cabin':'cabin.glb','a_idle':'a_idle.glb','s_anim':'s_anim.glb','hat':'prop_hat_bucket.glb','bag':'prop_backpack_brown.glb'}
glb={k:base64.b64encode(open(os.path.join(G,f),'rb').read()).decode() for k,f in files.items() if os.path.exists(os.path.join(G,f))}
print('glb',{k:len(v)//1024 for k,v in glb.items()})
t=rd(d+'/trail.html').replace('%%THREE%%',rd(N+'build/three.min.js').replace('</script','<\\/script')).replace('%%LOADER%%','\n'.join(rd(N+'examples/js/'+f).replace('</script','<\\/script') for f in ['loaders/GLTFLoader.js','environments/RoomEnvironment.js','shaders/CopyShader.js','shaders/BokehShader.js','shaders/GammaCorrectionShader.js','postprocessing/EffectComposer.js','postprocessing/RenderPass.js','postprocessing/ShaderPass.js','postprocessing/BokehPass.js'])).replace('%%GLB%%',json.dumps(glb)).replace('%%DUEL%%',json.dumps(sys.argv[2] if len(sys.argv)>2 else '')).replace('%%JS%%',rd(d+'/trail.js'))
open(sys.argv[1],'w',encoding='utf-8').write(t);print(sys.argv[1],len(t)//1024,'KB')
