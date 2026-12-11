# Turns the motion_*.glb files from the inbox into small animation-only GLBs for the game.
# Drops mesh and textures, keeps the skeleton and the one named motion, and refits it from the
# body it was made on to the hero's rest pose (hips height, bone rest rotations).
# usage: python -I _motions.py <inbox folder> <hero motions glb> <output folder>
import json, struct, sys, glob, os, uuid

def load(f):
    d = open(f, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    j = json.loads(d[20:20 + n])
    b = d[20 + n + 8:]
    return j, b

def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx + ax*bw + ay*bz - az*by, aw*by - ax*bz + ay*bw + az*bx,
            aw*bz + ax*by - ay*bx + az*bw, aw*bw - ax*bx - ay*by - az*bz)

def qinv(a): return (-a[0], -a[1], -a[2], a[3])

def read(j, b, ai):
    a = j['accessors'][ai]; v = j['bufferViews'][a['bufferView']]
    assert a['componentType'] == 5126 and 'byteStride' not in v
    w = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return list(struct.unpack_from('<%df' % (a['count'] * w), b, o)), w, a['type']

inbox, hero_glb, out = sys.argv[1:4]
hj, _ = load(hero_glb)
hero = {n['name']: n for n in hj['nodes']}
META = open(hero_glb + '.meta', encoding='utf-8').read()
old_guid = META.split('guid: ')[1].split()[0]

for f in sorted(glob.glob(os.path.join(inbox, 'motion_*.glb'))):
    name = os.path.splitext(os.path.basename(f))[0]
    j, b = load(f)
    anim = [a for a in j['animations'] if a['name'] == name]
    assert len(anim) == 1, (name, [a['name'] for a in j['animations']])
    anim = anim[0]
    nodes = j['nodes']
    blob = bytearray(); views = []; accs = []; cache = {}

    def put(vals, typ, minmax=False):
        off = len(blob); blob.extend(struct.pack('<%df' % len(vals), *vals))
        w = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[typ]
        views.append({'buffer': 0, 'byteOffset': off, 'byteLength': len(vals) * 4})
        a = {'bufferView': len(views) - 1, 'componentType': 5126, 'count': len(vals) // w, 'type': typ}
        if minmax: a['min'] = [min(vals)]; a['max'] = [max(vals)]
        accs.append(a); return len(accs) - 1

    samplers = []; channels = []
    for ch in anim['channels']:
        s = anim['samplers'][ch['sampler']]
        assert s.get('interpolation', 'LINEAR') in ('LINEAR', 'STEP'), s
        node = nodes[ch['target']['node']]; path = ch['target']['path']
        if s['input'] not in cache:
            t, _, _ = read(j, b, s['input']); cache[s['input']] = put(t, 'SCALAR', True)
        vals, w, typ = read(j, b, s['output'])
        h = hero.get(node['name'])
        if h is not None and path == 'rotation' and node['name'] != 'Hips':
            rs = tuple(node.get('rotation', [0, 0, 0, 1])); rh = tuple(h.get('rotation', [0, 0, 0, 1]))
            fix = qmul(qinv(rs), rh)  # q_hero = q_src * rest_src^-1 * rest_hero (delta kept in the bone's own frame)
            o = []
            for i in range(0, len(vals), 4): o.extend(qmul(tuple(vals[i:i+4]), fix))
            vals = o
        if h is not None and path == 'translation' and node['name'] == 'Hips':
            rs = node['translation']; rh = h['translation']; k = rh[1] / rs[1]
            vals = [rh[i % 3] + (v - rs[i % 3]) * k for i, v in enumerate(vals)]
        samplers.append({'input': cache[s['input']], 'output': put(vals, typ), 'interpolation': s.get('interpolation', 'LINEAR')})
        channels.append({'sampler': len(samplers) - 1, 'target': {'node': ch['target']['node'], 'path': path}})

    for n in nodes:
        n.pop('mesh', None); n.pop('skin', None)
        if n.get('name') in hero:
            for k in ('translation', 'rotation', 'scale'):
                if k in hero[n['name']]: n[k] = hero[n['name']][k]
    g = {'asset': {'version': '2.0', 'generator': 'ClayClimb _motions.py'}, 'scene': 0, 'scenes': j['scenes'], 'nodes': nodes,
         'animations': [{'name': name, 'samplers': samplers, 'channels': channels}],
         'accessors': accs, 'bufferViews': views, 'buffers': [{'byteLength': len(blob)}]}
    js = json.dumps(g, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4); blob += b'\0' * (-len(blob) % 4)
    data = struct.pack('<4sII', b'glTF', 2, 28 + len(js) + len(blob)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(blob), b'BIN\0') + bytes(blob)
    dst = os.path.join(out, name + '.glb')
    open(dst, 'wb').write(data)
    if not os.path.exists(dst + '.meta'):
        open(dst + '.meta', 'w', encoding='utf-8', newline='\n').write(META.replace(old_guid, uuid.uuid4().hex))
    print(name, len(data), 'bytes', len(channels), 'channels')
