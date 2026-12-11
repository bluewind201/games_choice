import bpy
import bmesh
import math
import os
import random

RAW_DIR = r"D:\Dev_project\Let's_Go_MiniGame\godot\assets\models_env_raw"
OUT_DIR = r"D:\Dev_project\Let's_Go_MiniGame\godot\assets\env_compact"
os.makedirs(OUT_DIR, exist_ok=True)

def clear_all():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for col in [bpy.data.meshes, bpy.data.materials, bpy.data.images]:
        for b in list(col):
            if b.users == 0:
                col.remove(b)

def remaster_raw_diorama_prop(slug, min_island_faces=25, roughness=0.68, trim_base_disc=False):
    """
    Preserves the rich, realistic miniature diorama rock/wood/pine textures from models_env_raw/*.glb
    (which match Obsidian 2.2 scenes 01 & 02!), removes tiny floating photogrammetry crumbs,
    strips noisy tangent normal maps, and exports crisp 1024x1024 single-surface GLB for MultiMesh!
    """
    clear_all()
    in_path = os.path.join(RAW_DIR, f"{slug}.glb")
    bpy.ops.import_scene.gltf(filepath=in_path)

    for o in list(bpy.data.objects):
        if o.type == "MESH" and len(o.data.vertices) < 60:
            bpy.data.objects.remove(o, do_unlink=True)

    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"No mesh in {in_path}")

    bpy.ops.object.select_all(action="DESELECT")
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = slug
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Clean tiny disconnected floating triangle crumbs using bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0008)

    # Optional: trim flat turntable rim on trees/boulders if needed
    if trim_base_disc:
        zs = [v.co.z for v in bm.verts]
        z0 = min(zs)
        to_del = [v for v in bm.verts if (v.co.z - z0) < 0.035 and math.hypot(v.co.x, v.co.y) > 0.55]
        if to_del and len(to_del) < len(bm.verts) * 0.35:
            bmesh.ops.delete(bm, geom=to_del, context="VERTS")

    # Remove tiny floating disconnected islands (< min_island_faces)
    bm.faces.ensure_lookup_table()
    visited = set()
    small_faces = []
    for f in bm.faces:
        if f.index in visited:
            continue
        comp = []
        stack = [f]
        visited.add(f.index)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf.index not in visited:
                        visited.add(nf.index)
                        stack.append(nf)
        if len(comp) < min_island_faces:
            small_faces.extend(comp)
    if small_faces and len(small_faces) < len(bm.faces) * 0.5:
        bmesh.ops.delete(bm, geom=small_faces, context="FACES")

    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()

    # Re-center bottom at z = 0.0 so props sit flush on terrain!
    zs2 = [v.co.z for v in obj.data.vertices]
    if zs2:
        z_shift = -min(zs2)
        for v in obj.data.vertices:
            v.co.z += z_shift
    for poly in obj.data.polygons:
        poly.use_smooth = True
    obj.data.update()

    # Keep crisp 1024x1024 BaseColor texture, strip noisy tangent normal map!
    for mat in obj.data.materials:
        if not mat or not mat.use_nodes:
            continue
        nt = mat.node_tree
        for nd in list(nt.nodes):
            if nd.type == "NORMAL_MAP":
                for lk in list(nd.outputs[0].links):
                    nt.links.remove(lk)
                nt.nodes.remove(nd)
            elif nd.type == "BSDF_PRINCIPLED":
                nd.inputs["Roughness"].default_value = roughness
                nd.inputs["Metallic"].default_value = 0.0
                if "Specular IOR Level" in nd.inputs:
                    nd.inputs["Specular IOR Level"].default_value = 0.28
            elif nd.type == "TEX_IMAGE" and nd.image:
                is_base = any(lk.to_socket.name == "Base Color" for lk in nd.outputs["Color"].links)
                if is_base:
                    if nd.image.size[0] > 1024:
                        nd.image.scale(1024, 1024)
                        nd.image.pack()
                else:
                    for lk in list(nd.outputs[0].links):
                        nt.links.remove(lk)
                    nt.nodes.remove(nd)

    out_path = os.path.join(OUT_DIR, f"{slug}.glb")
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(
        filepath=out_path,
        export_format="GLB",
        use_selection=True,
        export_yup=True,
        export_apply=True,
        export_normals=True,
        export_image_format="WEBP",
        export_image_quality=92,
    )
    print(f"[OK] Remastered High-Detail Diorama Prop: {out_path} ({os.path.getsize(out_path)//1024} KB)")

# ------------------------------------------------------------------------------
# Sculpted Miniature Clay-Leaf Shingle Trees (matching 06-seamless-scrolling & 2.2!)
# 160 overlapping sculpted maple/sakura leaf pads + furrowed wood-bark trunk!
# ------------------------------------------------------------------------------
def hex_rgb(h):
    h = h.lstrip("#")
    return (int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0)

def build_sculpted_foliage_tree(slug, leaf_hexes, seed=77):
    clear_all()
    rng = random.Random(seed)
    sz = 512
    img = bpy.data.images.new(f"Tex_{slug}", width=sz, height=sz, alpha=False)
    px = [1.0] * (sz * sz * 4)

    # Bottom row (y=0..127): furrowed bark texture; Top 3 rows (y=128..511): 6 dappled leaf-shingle shades!
    bark_a, bark_b = hex_rgb("#5a3924"), hex_rgb("#3e2617")
    for y in range(128):
        for x in range(sz):
            grain = 0.5 + 0.5 * math.sin(x * 0.28 + math.sin(y * 0.11) * 2.5)
            off = (y * sz + x) * 4
            px[off]     = bark_b[0] * (1 - grain) + bark_a[0] * grain
            px[off + 1] = bark_b[1] * (1 - grain) + bark_a[1] * grain
            px[off + 2] = bark_b[2] * (1 - grain) + bark_a[2] * grain

    cols = [hex_rgb(h) for h in leaf_hexes]
    band_w = sz // len(cols)
    for y in range(128, sz):
        v_grad = (y - 128) / (sz - 128)  # darker leaf base -> sunlit leaf tip!
        for x in range(sz):
            ci = min(len(cols) - 1, x // band_w)
            cr, cg, cb = cols[ci]
            vein = 1.0 - 0.08 * abs(math.sin((x % band_w) * 0.18))
            shade = (0.76 + 0.30 * v_grad) * vein
            off = (y * sz + x) * 4
            px[off]     = min(1.0, cr * shade)
            px[off + 1] = min(1.0, cg * shade)
            px[off + 2] = min(1.0, cb * shade)
    img.pixels = px
    img.pack()

    mat = bpy.data.materials.new(f"Mat_{slug}")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out_n = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.56
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.30
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = img
    nt.links.new(tex_n.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out_n.inputs["Surface"])

    parts = []

    def add_bark_limb(r1, r2, length, loc, rot):
        bpy.ops.mesh.primitive_cone_add(vertices=18, radius1=r1, radius2=r2, depth=length, location=loc, rotation=rot)
        o = bpy.context.active_object
        for v in o.data.vertices:
            ang = math.atan2(v.co.y, v.co.x)
            furrow = 1.0 + 0.06 * math.cos(ang * 6.0)
            v.co.x *= furrow
            v.co.y *= furrow
        mesh = o.data
        if not mesh.uv_layers:
            mesh.uv_layers.new(name="UVMap")
        uv_l = mesh.uv_layers.active.data
        for poly in mesh.polygons:
            poly.use_smooth = True
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                u = 0.5 + math.atan2(co.y, co.x) / (2.0 * math.pi)
                v_uv = 0.04 + 0.16 * ((co.z + length * 0.5) / max(0.01, length))
                uv_l[li].uv = (min(0.96, max(0.04, u)), min(0.22, max(0.03, v_uv)))
        parts.append(o)

    # Organic furrowed trunk + 4 main branches (matching 06-seamless-scrolling & 03-inplace-minigame!)
    add_bark_limb(0.26, 0.18, 0.95, (0, 0, 0.46), (0, 0.08, 0))
    add_bark_limb(0.18, 0.11, 0.85, (0.04, 0, 1.18), (0, -0.10, 0))
    for bx, by, rx, ry in [(-0.34, 0.12, 0.12, -0.55), (0.36, -0.10, -0.10, 0.52), (0.05, 0.34, 0.52, 0.0), (-0.06, -0.32, -0.48, 0.0)]:
        add_bark_limb(0.10, 0.055, 0.68, (bx * 0.55, by * 0.55, 1.34), (rx, ry, 0))

    # Build ONE plump sculpted 3-lobed clay maple/blossom leaf shingle template, then stamp 165 shingles across 4 boughs!
    boughs = [
        (0.0,  0.0,  1.62, 0.86, 0.42, 42, 0),  # Wide lush lower skirt bough
        (-0.34, 0.18, 1.88, 0.64, 0.38, 34, 1),  # Left mid bough
        ( 0.36, -0.14, 1.92, 0.64, 0.38, 34, 2), # Right mid bough
        ( 0.02, 0.26, 2.02, 0.58, 0.36, 28, 1),  # Back-upper bough
        ( 0.0, -0.04, 2.30, 0.52, 0.40, 32, 3),  # Top sunlit crown bough
    ]

    bm = bmesh.new()
    uv_lay = bm.loops.layers.uv.new("UVMap")

    # Add solid dark-shaded inner core cushions inside each bough so zero light leaks through gaps!
    for cx, cy, cz, rad_xy, rad_z, _cnt, c_bias in boughs:
        ret = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
        u_core = ((0) + 0.5) / len(cols)
        for v in ret["verts"]:
            v.co.x = cx + v.co.x * (rad_xy * 0.76)
            v.co.y = cy + v.co.y * (rad_xy * 0.76)
            v.co.z = cz + v.co.z * (rad_z * 0.72)
        for f in bm.faces:
            if all(vv in ret["verts"] for vv in f.verts):
                f.smooth = True
                for lp in f.loops:
                    lp[uv_lay].uv = (u_core, 0.35)

    # Stamp 170 plump 3-lobed miniature clay leaf pads shingled outward like 06-seamless-scrolling-ingame-view.jpg!
    golden_ang = 2.39996323
    for b_idx, (cx, cy, cz, rad_xy, rad_z, count, c_bias) in enumerate(boughs):
        for i in range(count):
            t = (i + 0.5) / count  # 0 = bottom of bough, 1 = top of bough
            theta = i * golden_ang + b_idx * 1.1
            ring_r = rad_xy * math.sin(t * math.pi * 0.86 + 0.18)
            lx = cx + math.cos(theta) * ring_r
            ly = cy + math.sin(theta) * ring_r
            lz = cz + (t - 0.46) * (rad_z * 1.85)

            # Create plump 3-lobed miniature clay leaf pad (12 verts, smooth shaded!)
            ret = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
            l_scale = rng.uniform(0.19, 0.25) * (1.08 - 0.22 * t)
            pitch_out = 0.55 + (1.0 - t) * 0.48 + rng.uniform(-0.08, 0.08)
            cp, sp = math.cos(pitch_out), math.sin(pitch_out)
            ct, st = math.cos(theta), math.sin(theta)

            col_idx = min(len(cols) - 1, max(0, c_bias + (1 if t > 0.58 else 0) + rng.choice([0, 0, 1, -1])))
            u_min = (col_idx + 0.15) / len(cols)
            u_max = (col_idx + 0.85) / len(cols)

            v_set = set(ret["verts"])
            for v in ret["verts"]:
                # Sculpt 3-lobed plump maple/petal pad in local space
                ang_l = math.atan2(v.co.y, v.co.x)
                lobe = 1.0 + 0.22 * math.cos(ang_l * 3.0)
                px_l = v.co.x * l_scale * 1.05 * lobe
                py_l = v.co.y * l_scale * 0.88 * lobe
                pz_l = v.co.z * l_scale * 0.36
                # Tilt outward along radial angle theta
                rx = px_l * cp + pz_l * sp
                rz = -px_l * sp + pz_l * cp
                wx = rx * ct - py_l * st
                wy = rx * st + py_l * ct
                v.co = (lx + wx, ly + wy, lz + rz)

            for f in bm.faces:
                if all(vv in v_set for vv in f.verts):
                    f.smooth = True
                    for lp in f.loops:
                        radial_t = 0.5 + 0.35 * ((lp.vert.co.z - lz) / max(0.05, l_scale))
                        lp[uv_lay].uv = ((u_min + u_max) * 0.5, min(0.96, max(0.32, 0.35 + radial_t * 0.58)))

    foliage_mesh = bpy.data.meshes.new(f"Foliage_{slug}")
    bm.normal_update()
    bm.to_mesh(foliage_mesh)
    bm.free()
    foliage_obj = bpy.data.objects.new(f"Foliage_{slug}", foliage_mesh)
    bpy.context.collection.objects.link(foliage_obj)
    parts.append(foliage_obj)

    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.data.materials.clear()
        p.data.materials.append(mat)
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = slug
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    out_path = os.path.join(OUT_DIR, f"{slug}.glb")
    bpy.ops.export_scene.gltf(
        filepath=out_path,
        export_format="GLB",
        use_selection=True,
        export_yup=True,
        export_apply=True,
        export_normals=True,
        export_image_format="WEBP",
        export_image_quality=92,
    )
    print(f"[OK] Built Sculpted 170-Leaf Shingle Diorama Tree: {out_path} ({os.path.getsize(out_path)//1024} KB)")

if __name__ == "__main__":
    # 1..6: High-res textured miniature diorama props directly from models_env_raw!
    remaster_raw_diorama_prop("env_cliff_crag",   min_island_faces=20, roughness=0.78)
    remaster_raw_diorama_prop("env_moss_boulder", min_island_faces=35, roughness=0.72, trim_base_disc=True)
    remaster_raw_diorama_prop("env_pine_tree",    min_island_faces=18, roughness=0.66, trim_base_disc=True)
    remaster_raw_diorama_prop("env_log_cabin",    min_island_faces=20, roughness=0.68)
    remaster_raw_diorama_prop("env_pavilion",     min_island_faces=20, roughness=0.64)
    remaster_raw_diorama_prop("env_rope_bridge",  min_island_faces=15, roughness=0.72)

    # 7..8: Sculpted 170-leaf-shingle miniature clay foliage trees (matching 06-seamless-scrolling & 03-inplace-minigame!)
    build_sculpted_foliage_tree("env_maple_tree",  ["#8c241b", "#bd3626", "#d9562b", "#eb7e2e", "#f29d38"], seed=101)
    build_sculpted_foliage_tree("env_sakura_tree", ["#c96480", "#e68aa4", "#f5abc1", "#fcd0de", "#ffeaf0"], seed=202)
    print("=== ALL 8 HIGH-DETAIL OBSIDIAN 2.2 DIORAMA ENVIRONMENT PROPS BUILT ===")
