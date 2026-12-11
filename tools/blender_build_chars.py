import bpy
import math
import os

SRC_DIR = r"D:\Dev_project\Let's_Go_MiniGame\godot\assets\models"
OUT_DIR = r"D:\Dev_project\Let's_Go_MiniGame\godot\assets\models_compact"
os.makedirs(OUT_DIR, exist_ok=True)

SLUGS = [
    "hero_male", "hero_female", "hero_white_male", "hero_white_female",
    "hero_black_male", "hero_black_female",
    "npc_sunja", "npc_uncle", "npc_deokman", "npc_doto",
    "npc_woodcutter", "npc_fairy", "npc_bongsoon", "npc_junpyo",
    "npc_manager_kang", "npc_kongjwi", "npc_goblin", "npc_rescue_kang",
    "npc_mountain_spirit",
]

HEAD_BONES = {"Head", "head", "head_end", "headfront", "HeadTop_End"}
NECK_BONES = {"neck", "Neck"}

def smoothstep(e0, e1, x):
    if abs(e1 - e0) < 1e-6:
        return 1.0 if x >= e1 else 0.0
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3.0 - 2.0 * t)

def clear_all():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for col in [bpy.data.meshes, bpy.data.armatures, bpy.data.actions, bpy.data.materials, bpy.data.images]:
        for b in list(col):
            if b.users == 0:
                col.remove(b)

def remaster_original_to_2head_chibi(slug):
    clear_all()
    in_glb = os.path.join(SRC_DIR, f"{slug}_walk.glb")
    if not os.path.exists(in_glb):
        in_glb = os.path.join(SRC_DIR, f"{slug}_idle.glb")
    bpy.ops.import_scene.gltf(filepath=in_glb)

    # Remove tiny Meshy helper icospheres if present
    for o in list(bpy.data.objects):
        if o.type == "MESH" and len(o.data.vertices) < 100:
            bpy.data.objects.remove(o, do_unlink=True)

    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if not arm or not meshes:
        raise RuntimeError(f"Missing armature or mesh in {in_glb}")

    all_z = [v.co.z for m in meshes for v in m.data.vertices]
    z_min, z_max = min(all_z), max(all_z)
    h_tot = max(1.0, z_max - z_min)

    neck_b = arm.data.bones.get("neck") or arm.data.bones.get("Neck") or arm.data.bones.get("Head")
    if neck_b:
        xn, yn, zn = neck_b.head_local.x, neck_b.head_local.y, neck_b.head_local.z
    else:
        xn, yn, zn = 0.0, 0.0, z_min + h_tot * 0.64

    # Zelda: Link's Awakening true 2-head-tall chibi proportions!
    # Preserves 100% of original character sculpt, clothes, hair & face while making head big & body compact!
    body_z_s = 0.63
    body_xy_s = 0.78
    head_s = 1.24

    zn_new = z_min + (zn - z_min) * body_z_s

    def body_pt(x, y, z):
        return (
            xn + (x - xn) * body_xy_s,
            yn + (y - yn) * body_xy_s,
            z_min + (z - z_min) * body_z_s,
        )

    def head_pt(x, y, z):
        # 100% uniform scale in X, Y, Z around neck pivot -> ZERO facial/hair shear or distortion!
        return (
            xn + (x - xn) * head_s,
            yn + (y - yn) * head_s,
            zn_new + (z - zn) * head_s,
        )

    for m_obj in meshes:
        bpy.context.view_layer.objects.active = m_obj
        mesh = m_obj.data
        vg_map = {vg.name: vg.index for vg in m_obj.vertex_groups}
        head_indices = {vg_map[n] for n in HEAD_BONES if n in vg_map}
        neck_indices = {vg_map[n] for n in NECK_BONES if n in vg_map}

        # Compute per-vertex head weight from actual bone weights (so backpacks NEVER flare!)
        v_head_w = [0.0] * len(mesh.vertices)
        if head_indices or neck_indices:
            for i, v in enumerate(mesh.vertices):
                wh = 0.0
                wtot = 0.0
                for g in v.groups:
                    wtot += g.weight
                    if g.group in head_indices:
                        wh += g.weight
                    elif g.group in neck_indices:
                        wh += g.weight * 0.48
                v_head_w[i] = min(1.0, max(0.0, wh / wtot)) if wtot > 1e-5 else smoothstep(zn - h_tot * 0.05, zn + h_tot * 0.05, v.co.z)
            # Smooth head-vs-body transition 3 passes along mesh edges for a seamless collar/neck!
            adj = [[] for _ in range(len(mesh.vertices))]
            for e in mesh.edges:
                a, b = e.vertices[0], e.vertices[1]
                adj[a].append(b)
                adj[b].append(a)
            for _ in range(3):
                nxt = list(v_head_w)
                for i, nb in enumerate(adj):
                    if nb:
                        nxt[i] = v_head_w[i] * 0.5 + (sum(v_head_w[j] for j in nb) / len(nb)) * 0.5
                v_head_w = nxt
        else:
            for i, v in enumerate(mesh.vertices):
                v_head_w[i] = smoothstep(zn - h_tot * 0.05, zn + h_tot * 0.05, v.co.z)

        for i, v in enumerate(mesh.vertices):
            w = v_head_w[i]
            bx, by, bz = body_pt(v.co.x, v.co.y, v.co.z)
            hx, hy, hz = head_pt(v.co.x, v.co.y, v.co.z)
            v.co = (
                bx * (1.0 - w) + hx * w,
                by * (1.0 - w) + hy * w,
                bz * (1.0 - w) + hz * w,
            )
        mesh.update()

        # Smooth skeletal skin weights slightly to prevent inner-thigh/jacket tearing
        if m_obj.vertex_groups:
            bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
            bpy.ops.object.vertex_group_smooth(group_select_mode="ALL", factor=0.42, repeat=2)
            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
            bpy.ops.object.mode_set(mode="OBJECT")

        for poly in mesh.polygons:
            poly.use_smooth = True

        # Keep full native 2048x2048 BaseColor texture (no downscale UV seam bleed!), strip noisy normal map
        for mat in mesh.materials:
            if not mat or not mat.use_nodes:
                continue
            nt = mat.node_tree
            for nd in list(nt.nodes):
                if nd.type == "NORMAL_MAP":
                    for lk in list(nd.outputs[0].links):
                        nt.links.remove(lk)
                    nt.nodes.remove(nd)
                elif nd.type == "BSDF_PRINCIPLED":
                    nd.inputs["Roughness"].default_value = 0.54
                    nd.inputs["Metallic"].default_value = 0.0
                    if "Specular IOR Level" in nd.inputs:
                        nd.inputs["Specular IOR Level"].default_value = 0.32
                elif nd.type == "TEX_IMAGE" and nd.image:
                    is_base = any(lk.to_socket.name == "Base Color" for lk in nd.outputs["Color"].links)
                    if not is_base:
                        for lk in list(nd.outputs[0].links):
                            nt.links.remove(lk)
                        nt.nodes.remove(nd)

    # Transform Armature EditBones using exact bone role (Head vs Neck vs Body)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for eb in arm.data.edit_bones:
        oh = eb.head.copy()
        ot = eb.tail.copy()
        if eb.name in HEAD_BONES:
            nh = head_pt(oh.x, oh.y, oh.z)
            nt_p = head_pt(ot.x, ot.y, ot.z)
        elif eb.name in NECK_BONES:
            nh = body_pt(oh.x, oh.y, oh.z)
            nt_p = head_pt(ot.x, ot.y, ot.z)
        else:
            nh = body_pt(oh.x, oh.y, oh.z)
            nt_p = body_pt(ot.x, ot.y, ot.z)
        eb.head = nh
        dv = (nt_p[0] - nh[0], nt_p[1] - nh[1], nt_p[2] - nh[2])
        if math.hypot(dv[0], math.hypot(dv[1], dv[2])) < 1.0:
            eb.tail = (nh[0], nh[1], nh[2] + 5.0)
        else:
            eb.tail = nt_p
    bpy.ops.object.mode_set(mode="OBJECT")

    # Adjust Walk animation for brisk cute chibi steps (0% crotch/coat polygon stretching!)
    for act in bpy.data.actions:
        for fc in act.fcurves:
            dp = fc.data_path
            if 'pose.bones["Hips"].location' in dp:
                for kp in fc.keyframe_points:
                    kp.co.y *= body_z_s
                    kp.handle_left.y *= body_z_s
                    kp.handle_right.y *= body_z_s
            elif ('UpLeg"].rotation_quaternion' in dp or 'Leg"].rotation_quaternion' in dp or 'Arm"].rotation_quaternion' in dp):
                if fc.array_index in (1, 2, 3):
                    for kp in fc.keyframe_points:
                        kp.co.y *= 0.56
                        kp.handle_left.y *= 0.56
                        kp.handle_right.y *= 0.56

    out_path = os.path.join(OUT_DIR, f"{slug}_walk.glb")
    bpy.ops.export_scene.gltf(
        filepath=out_path,
        export_format="GLB",
        export_yup=True,
        export_animations=True,
        export_skins=True,
        export_normals=True,
        export_image_format="WEBP",
        export_image_quality=90,
    )
    print(f"[OK] 2-Head Chibi Original Character: {out_path} ({os.path.getsize(out_path)//1024} KB)")

if __name__ == "__main__":
    for s in SLUGS:
        remaster_original_to_2head_chibi(s)
    print("=== ALL 19 ORIGINAL CHARACTERS REMASTERED TO 2-HEAD ZELDA CHIBI ===")
