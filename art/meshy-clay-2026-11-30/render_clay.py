import bpy, sys, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
glb, out, mode = argv[0], argv[1], argv[2]  # mode: texture | clay

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
# freeze animation at frame 0 (pose)
scn = bpy.context.scene
scn.frame_set(int(argv[3]) if len(argv) > 3 else 0)

meshes = [o for o in scn.objects if o.type == 'MESH']
# bounds in world space (evaluated)
dg = bpy.context.evaluated_depsgraph_get()
pts = []
for o in meshes:
    ev = o.evaluated_get(dg)
    me = ev.to_mesh()
    pts += [ev.matrix_world @ v.co for v in me.vertices]
    ev.to_mesh_clear()
def pct(axis, q):
    a = sorted(p[axis] for p in pts); return a[int(q * (len(a) - 1))]
mn = Vector((pct(0, .002), pct(1, .002), pct(2, .002)))
mx = Vector((pct(0, .998), pct(1, .998), pct(2, .998)))
print('BOUNDS raw z', min(p.z for p in pts), max(p.z for p in pts), 'robust', mn.z, mx.z)
center = (mn + mx) / 2
height = mx.z - mn.z

if mode == "clay":
    for o in meshes:
        for slot in o.material_slots:
            m = slot.material
            if not m or not m.use_nodes: continue
            nt = m.node_tree
            bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
            if not bsdf: continue
            for name in ("Roughness", "Metallic"):
                inp = bsdf.inputs[name]
                for l in list(inp.links): nt.links.remove(l)
            print('CLAYMAT', m.name)
            bsdf.inputs["Roughness"].default_value = 0.85
            bsdf.inputs["Metallic"].default_value = 0.0
            if "Specular IOR Level" in bsdf.inputs:
                bsdf.inputs["Specular IOR Level"].default_value = 0.3
            if "Coat Weight" in bsdf.inputs:
                bsdf.inputs["Coat Weight"].default_value = 0.0
            # replace normal map with faint noise bump
            for l in list(bsdf.inputs["Normal"].links): nt.links.remove(l)
            tc = nt.nodes.new("ShaderNodeTexCoord")
            noise = nt.nodes.new("ShaderNodeTexNoise")
            noise.inputs["Scale"].default_value = 180.0 / max(height, 1e-3)
            noise.inputs["Detail"].default_value = 4.0
            bump = nt.nodes.new("ShaderNodeBump")
            bump.inputs["Strength"].default_value = 0.08
            bump.inputs["Distance"].default_value = 0.002 * height
            nt.links.new(tc.outputs["Object"], noise.inputs["Vector"])
            nt.links.new(noise.outputs["Fac"], bump.inputs["Height"])
            nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])

# world: warm beige
world = bpy.data.worlds.new("W"); scn.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.86, 0.76, 0.62, 1)
bg.inputs[1].default_value = 0.35

# camera: front 3/4 (character faces -Y in glTF→Blender convention)
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 70
cam = bpy.data.objects.new("Cam", cam_data); scn.collection.objects.link(cam)
dist = height * 2.2
ang = math.radians(-35)
cam.location = center + Vector((math.sin(-ang) * dist * -1, -math.cos(ang) * dist, height * 0.18))
cam.location = Vector((center.x + dist * math.sin(math.radians(40)), center.y - dist * math.cos(math.radians(40)), center.z + height * 0.12))
d = center - cam.location
cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
scn.camera = cam

def light(name, typ, loc, energy, size=1.0, color=(1, 1, 1)):
    ld = bpy.data.lights.new(name, typ); ld.energy = energy; ld.color = color
    if typ == 'AREA': ld.size = size * height
    o = bpy.data.objects.new(name, ld); scn.collection.objects.link(o)
    o.location = center + Vector(loc) * height
    o.rotation_euler = (center - o.location).to_track_quat('-Z', 'Y').to_euler()
k = height * height
light("Key", 'AREA', (1.2, -1.4, 1.3), 90 * k, 1.2, (1.0, 0.95, 0.88))
light("Fill", 'AREA', (-1.6, -1.0, 0.4), 30 * k, 1.5, (0.9, 0.93, 1.0))
light("Rim", 'AREA', (-0.4, 1.6, 1.2), 50 * k, 0.8)

# ground shadow catcher in beige
bpy.ops.mesh.primitive_plane_add(size=height * 20, location=(center.x, center.y, mn.z))
pl = bpy.context.active_object
pm = bpy.data.materials.new("Ground"); pm.use_nodes = True
pb = pm.node_tree.nodes["Principled BSDF"]
pb.inputs["Base Color"].default_value = (0.80, 0.68, 0.52, 1); pb.inputs["Roughness"].default_value = 1.0
pl.data.materials.append(pm)

scn.render.engine = 'CYCLES'
scn.cycles.samples = 96
scn.cycles.use_denoising = True
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type = 'OPTIX'; prefs.get_devices()
    for dv in prefs.devices: dv.use = True
    scn.cycles.device = 'GPU'
except Exception:
    pass
scn.view_settings.view_transform = 'Standard'
scn.view_settings.look = 'None'
scn.render.film_transparent = True
pm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.86, 0.76, 0.62, 1)
pl.is_shadow_catcher = True
# composite over solid warm beige
scn.use_nodes = True
ct = scn.node_tree
for n in list(ct.nodes): ct.nodes.remove(n)
rl = ct.nodes.new('CompositorNodeRLayers')
rgb = ct.nodes.new('CompositorNodeRGB'); rgb.outputs[0].default_value = (0.86, 0.76, 0.62, 1)
ao = ct.nodes.new('CompositorNodeAlphaOver')
comp = ct.nodes.new('CompositorNodeComposite')
ct.links.new(rgb.outputs[0], ao.inputs[1]); ct.links.new(rl.outputs['Image'], ao.inputs[2]); ct.links.new(ao.outputs[0], comp.inputs['Image'])
scn.render.image_settings.color_mode = 'RGB'
scn.render.resolution_x = scn.render.resolution_y = 1024
scn.render.filepath = out
bpy.ops.render.render(write_still=True)
print("RENDERED", out, "height", height)
