# Mirrors `meshy-cli animate` (tools/meshy-cli/src/main.rs). Key is read at run time, never stored.
import sys, re, json, time, base64, urllib.request, urllib.error, os
API = "https://api.meshy.ai/openapi/v1"
def key():
    s = open(r"D:\SynologyDrive\Obsidian\GIT 프로젝트\Meshy키.md", encoding="utf-8").read().replace("\_", "_")
    return re.search(r"msy_[A-Za-z0-9_\-]{16,}", s).group(0)
K = key()
def call(method, url, body=None):
    req = urllib.request.Request(url, method=method, headers={"Authorization": "Bearer " + K, "Content-Type": "application/json"},
                                 data=json.dumps(body).encode() if body is not None else None)
    try:
        return json.load(urllib.request.urlopen(req, timeout=300))
    except urllib.error.HTTPError as e:
        raise SystemExit(f"{method} {url} HTTP {e.code}: {e.read().decode()[:500]}")
def poll(prefix, tid, label):
    for i in range(200):
        v = call("GET", f"{API}/{prefix}/{tid}")
        print(i, label, v.get("status"), v.get("progress"), flush=True)
        if v.get("status") == "SUCCEEDED": return v
        if v.get("status") in ("FAILED", "CANCELED", "EXPIRED"): raise SystemExit(str(v)[:800])
        time.sleep(8)
    raise SystemExit("timeout")
def dl(url, dest):
    urllib.request.urlretrieve(url, dest); print("saved", dest, os.path.getsize(dest), flush=True)
slug, mesh, out, ids = sys.argv[1], sys.argv[2], sys.argv[3], [int(x) for x in sys.argv[4].split(",")]
h = float(sys.argv[5]) if len(sys.argv) > 5 else 1.45
meta_path = os.path.join(out, slug + "_meta.json")
meta = json.load(open(meta_path)) if os.path.exists(meta_path) else {}
if "rig_task_id" not in meta:
    uri = "data:model/gltf-binary;base64," + base64.b64encode(open(mesh, "rb").read()).decode()
    rid = call("POST", API + "/rigging", {"model_url": uri, "height_meters": h})["result"]
    meta = {"slug": slug, "source_mesh": mesh, "rig_task_id": rid, "height_meters": h, "motions": []}
    json.dump(meta, open(meta_path, "w"), indent=1)
    rd = poll("rigging", rid, "rig"); r = rd.get("result", rd)
    meta["rig_expires_at"] = rd.get("expires_at")
    dl(r["rigged_character_glb_url"], os.path.join(out, slug + "_body.glb"))
    ba = r.get("basic_animations") or {}
    for k, n in (("walking_glb_url", "walk_basic"), ("running_glb_url", "run_basic")):
        if ba.get(k): dl(ba[k], os.path.join(out, f"{slug}_{n}.glb"))
    json.dump(meta, open(meta_path, "w"), indent=1)
aid = call("POST", API + "/animations", {"rig_task_id": meta["rig_task_id"], "action_ids": ids})["result"]
meta["motions"].append({"task_id": aid, "action_ids": ids}); json.dump(meta, open(meta_path, "w"), indent=1)
d = poll("animations", aid, "motions")
n = len(meta["motions"])
dl(d["result"]["animation_glb_url"], os.path.join(out, f"{slug}_motions{'' if n == 1 else '_' + str(n)}.glb"))
