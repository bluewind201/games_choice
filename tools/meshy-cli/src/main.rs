use base64::{engine::general_purpose::STANDARD as B64, Engine as _};
use serde_json::{json, Value};
use std::env;
use std::fs;
use std::io::Read;
use std::path::{Path, PathBuf};
use std::thread;
use std::time::Duration;

const DEFAULT_KEY_FILE: &str = r"D:\SynologyDrive\Obsidian\GIT 프로젝트\Meshy키.md";
const API_BASE: &str = "https://api.meshy.ai/openapi/v1";

fn load_api_key() -> Result<String, String> {
    if let Ok(k) = env::var("MESHY_API_KEY") {
        let trimmed = k.trim().replace("\\_", "_");
        if trimmed.starts_with("msy_") {
            return Ok(trimmed);
        }
    }
    let raw = fs::read_to_string(DEFAULT_KEY_FILE)
        .map_err(|e| format!("Failed to read key file {}: {}", DEFAULT_KEY_FILE, e))?;
    let cleaned = raw.replace("\\_", "_");
    for token in cleaned.split_whitespace() {
        let t = token.trim_matches(|c: char| !c.is_alphanumeric() && c != '_' && c != '-');
        if t.starts_with("msy_") && t.len() >= 20 {
            return Ok(t.to_string());
        }
    }
    Err("Could not find valid msy_... API key in Obsidian key note".to_string())
}

fn api_get(key: &str, url: &str) -> Result<Value, String> {
    let resp = ureq::get(url)
        .set("Authorization", &format!("Bearer {}", key))
        .timeout(Duration::from_secs(30))
        .call()
        .map_err(|e| format!("GET {} failed: {}", url, e))?;
    resp.into_json::<Value>()
        .map_err(|e| format!("JSON parse error on {}: {}", url, e))
}

fn api_post(key: &str, url: &str, body: Value) -> Result<Value, String> {
    let resp = ureq::post(url)
        .set("Authorization", &format!("Bearer {}", key))
        .set("Content-Type", "application/json")
        .timeout(Duration::from_secs(60))
        .send_json(body);
    match resp {
        Ok(r) => r
            .into_json::<Value>()
            .map_err(|e| format!("JSON parse error on POST {}: {}", url, e)),
        Err(ureq::Error::Status(code, r)) => {
            let err_body = r.into_string().unwrap_or_default();
            Err(format!("POST {} HTTP {}: {}", url, code, err_body))
        }
        Err(e) => Err(format!("POST {} transport error: {}", url, e)),
    }
}

fn download_binary(url: &str, dest: &Path) -> Result<u64, String> {
    let resp = ureq::get(url)
        .timeout(Duration::from_secs(120))
        .call()
        .map_err(|e| format!("Download failed {}: {}", url, e))?;
    let mut bytes = Vec::new();
    resp.into_reader()
        .read_to_end(&mut bytes)
        .map_err(|e| format!("Read stream error: {}", e))?;
    if let Some(parent) = dest.parent() {
        fs::create_dir_all(parent).map_err(|e| e.to_string())?;
    }
    fs::write(dest, &bytes).map_err(|e| format!("Write file {:?} failed: {}", dest, e))?;
    Ok(bytes.len() as u64)
}

fn poll_task(key: &str, endpoint_prefix: &str, task_id: &str, label: &str) -> Result<Value, String> {
    let url = format!("{}/{}/{}", API_BASE, endpoint_prefix, task_id);
    for attempt in 1..=150 {
        let v = api_get(key, &url)?;
        let status = v
            .get("status")
            .and_then(|s| s.as_str())
            .unwrap_or("UNKNOWN");
        let progress = v.get("progress").and_then(|p| p.as_i64()).unwrap_or(0);
        println!(
            "[{}] {} ({}) -> status={} progress={}%",
            attempt, label, task_id, status, progress
        );
        match status {
            "SUCCEEDED" => return Ok(v),
            "FAILED" | "CANCELED" | "EXPIRED" => {
                return Err(format!("Task {} ended with {}: {}", task_id, status, v));
            }
            _ => thread::sleep(Duration::from_secs(8)),
        }
    }
    Err(format!("Timeout waiting for {} ({})", label, task_id))
}

fn image_to_data_uri(path: &Path) -> Result<String, String> {
    let bytes = fs::read(path).map_err(|e| format!("Cannot read image {:?}: {}", path, e))?;
    let ext = path
        .extension()
        .and_then(|s| s.to_str())
        .unwrap_or("png")
        .to_ascii_lowercase();
    let mime = if ext == "jpg" || ext == "jpeg" {
        "image/jpeg"
    } else if ext == "webp" {
        "image/webp"
    } else {
        "image/png"
    };
    Ok(format!("data:{};base64,{}", mime, B64.encode(&bytes)))
}

fn run_character_pipeline(key: &str, slug: &str, img_path: &Path, out_dir: &Path) -> Result<(), String> {
    fs::create_dir_all(out_dir).map_err(|e| e.to_string())?;
    let meta_path = out_dir.join(format!("{}_meta.json", slug));

    // Skip if already generated & rigged
    let walk_out = out_dir.join(format!("{}_walk.glb", slug));
    let rigged_out = out_dir.join(format!("{}_rigged.glb", slug));
    if walk_out.exists() && rigged_out.exists() {
        println!(
            "[SKIP] {} already has rigged & walk GLB in {:?}",
            slug, out_dir
        );
        return Ok(());
    }

    println!("=== [1/3] Submitting Image-to-3D for '{}' ({:?}) ===", slug, img_path);
    let data_uri = image_to_data_uri(img_path)?;
    let create_body = json!({
        "image_url": data_uri,
        "should_remesh": true,
        "should_texture": true,
        "enable_pbr": true,
        "pose_mode": "a-pose",
        "topology": "triangle",
        "target_polycount": 18000
    });
    let created = api_post(key, &format!("{}/image-to-3d", API_BASE), create_body)?;
    let mesh_task_id = created
        .get("result")
        .and_then(|v| v.as_str())
        .ok_or_else(|| format!("Unexpected image-to-3d response: {}", created))?
        .to_string();

    let mesh_done = poll_task(key, "image-to-3d", &mesh_task_id, &format!("{}:mesh", slug))?;
    let mesh_glb_url = mesh_done
        .pointer("/model_urls/glb")
        .and_then(|v| v.as_str())
        .ok_or_else(|| format!("Missing model_urls.glb in {}", mesh_done))?;
    let mesh_file = out_dir.join(format!("{}_mesh.glb", slug));
    let sz_mesh = download_binary(mesh_glb_url, &mesh_file)?;
    println!("Downloaded {:?} ({} bytes)", mesh_file, sz_mesh);

    if let Some(thumb) = mesh_done.get("thumbnail_url").and_then(|v| v.as_str()) {
        if !thumb.is_empty() {
            let _ = download_binary(thumb, &out_dir.join(format!("{}_thumb.png", slug)));
        }
    }

    println!("=== [2/3] Submitting Auto-Rigging for '{}' (input={}) ===", slug, mesh_task_id);
    let rig_body = json!({
        "input_task_id": mesh_task_id,
        "height_meters": 1.45
    });
    let mut rig_meta = Value::Null;
    match api_post(key, &format!("{}/rigging", API_BASE), rig_body) {
        Ok(rig_created) => {
            if let Some(rig_task_id) = rig_created.get("result").and_then(|v| v.as_str()) {
                match poll_task(key, "rigging", rig_task_id, &format!("{}:rig", slug)) {
                    Ok(rig_done) => {
                        let result_obj = rig_done.get("result").unwrap_or(&rig_done);
                        let rigged_url = result_obj
                            .pointer("/rigged_character_glb_url")
                            .or_else(|| rig_done.pointer("/model_urls/glb"))
                            .and_then(|v| v.as_str());
                        if let Some(u) = rigged_url {
                            let sz = download_binary(u, &rigged_out)?;
                            println!("Downloaded rigged GLB {:?} ({} bytes)", rigged_out, sz);
                        }
                        let walk_url = result_obj
                            .pointer("/basic_animations/walking_glb_url")
                            .or_else(|| rig_done.pointer("/basic_animations/walking_glb_url"))
                            .and_then(|v| v.as_str());
                        if let Some(u) = walk_url {
                            let sz = download_binary(u, &walk_out)?;
                            println!("Downloaded walk GLB {:?} ({} bytes)", walk_out, sz);
                        }
                        let run_url = result_obj
                            .pointer("/basic_animations/running_glb_url")
                            .or_else(|| rig_done.pointer("/basic_animations/running_glb_url"))
                            .and_then(|v| v.as_str());
                        if let Some(u) = run_url {
                            let run_out = out_dir.join(format!("{}_run.glb", slug));
                            let sz = download_binary(u, &run_out)?;
                            println!("Downloaded run GLB {:?} ({} bytes)", run_out, sz);
                        }

                        // [3/3] Also request Idle animation (action_id: 0)
                        println!("=== [3/3] Requesting Idle Animation (action_id=0) for '{}' ===", slug);
                        let anim_body = json!({
                            "rig_task_id": rig_task_id,
                            "action_id": 0
                        });
                        if let Ok(anim_created) = api_post(key, &format!("{}/animations", API_BASE), anim_body) {
                            if let Some(anim_id) = anim_created.get("result").and_then(|v| v.as_str()) {
                                if let Ok(anim_done) = poll_task(key, "animations", anim_id, &format!("{}:idle", slug)) {
                                    let idle_url = anim_done
                                        .pointer("/result/animation_glb_url")
                                        .or_else(|| anim_done.pointer("/animation_glb_url"))
                                        .or_else(|| anim_done.pointer("/model_urls/glb"))
                                        .and_then(|v| v.as_str());
                                    if let Some(u) = idle_url {
                                        let idle_out = out_dir.join(format!("{}_idle.glb", slug));
                                        let _ = download_binary(u, &idle_out);
                                    }
                                }
                            }
                        }
                        rig_meta = rig_done;
                    }
                    Err(e) => println!("[WARN] Rigging poll warning for {}: {}", slug, e),
                }
            }
        }
        Err(e) => println!("[WARN] Rigging submission warning for {} (static mesh kept): {}", slug, e),
    }

    let summary = json!({
        "slug": slug,
        "source_image": img_path.to_string_lossy(),
        "mesh_task_id": mesh_task_id,
        "rig_result": rig_meta
    });
    fs::write(&meta_path, serde_json::to_string_pretty(&summary).unwrap_or_default())
        .map_err(|e| e.to_string())?;
    Ok(())
}

fn run_prop_pipeline(key: &str, slug: &str, img_path: &Path, out_dir: &Path) -> Result<(), String> {
    fs::create_dir_all(out_dir).map_err(|e| e.to_string())?;
    let mesh_file = out_dir.join(format!("{}.glb", slug));
    if mesh_file.exists() {
        println!("[SKIP] Prop {} already exists at {:?}", slug, mesh_file);
        return Ok(());
    }
    println!("=== [PROP] Submitting Image-to-3D for '{}' ({:?}) ===", slug, img_path);
    let data_uri = image_to_data_uri(img_path)?;
    let create_body = json!({
        "image_url": data_uri,
        "should_remesh": true,
        "should_texture": true,
        "enable_pbr": true,
        "topology": "triangle",
        "target_polycount": 5500
    });
    let created = api_post(key, &format!("{}/image-to-3d", API_BASE), create_body)?;
    let mesh_task_id = created
        .get("result")
        .and_then(|v| v.as_str())
        .ok_or_else(|| format!("Unexpected prop image-to-3d response: {}", created))?
        .to_string();

    let mesh_done = poll_task(key, "image-to-3d", &mesh_task_id, &format!("prop:{}", slug))?;
    let mesh_glb_url = mesh_done
        .pointer("/model_urls/glb")
        .and_then(|v| v.as_str())
        .ok_or_else(|| format!("Missing model_urls.glb in {}", mesh_done))?;
    let sz_mesh = download_binary(mesh_glb_url, &mesh_file)?;
    println!("[PROP DONE] Downloaded {:?} ({} bytes)", mesh_file, sz_mesh);

    if let Some(thumb) = mesh_done.get("thumbnail_url").and_then(|v| v.as_str()) {
        if !thumb.is_empty() {
            let _ = download_binary(thumb, &out_dir.join(format!("{}_thumb.png", slug)));
        }
    }
    Ok(())
}

/// Rig an existing mesh GLB again and fetch a set of library motions as one merged GLB
/// (one clip per action id). Used when the old rig task has expired.
fn run_animate_pipeline(key: &str, slug: &str, mesh: &Path, out_dir: &Path, ids: &[i64], height: f64) -> Result<(), String> {
    fs::create_dir_all(out_dir).map_err(|e| e.to_string())?;
    let bytes = fs::read(mesh).map_err(|e| format!("Cannot read {:?}: {}", mesh, e))?;
    let uri = format!("data:model/gltf-binary;base64,{}", B64.encode(&bytes));
    println!("=== [1/2] Rigging '{}' from {:?} ===", slug, mesh);
    let created = api_post(key, &format!("{}/rigging", API_BASE), json!({"model_url": uri, "height_meters": height}))?;
    let rig_id = created.get("result").and_then(|v| v.as_str()).ok_or_else(|| format!("No rig id in {}", created))?.to_string();
    let rig_done = poll_task(key, "rigging", &rig_id, &format!("{}:rig", slug))?;
    let res = rig_done.get("result").unwrap_or(&rig_done);
    for (ptr, name) in [("/rigged_character_glb_url", "body"), ("/basic_animations/walking_glb_url", "walk_basic"), ("/basic_animations/running_glb_url", "run_basic")] {
        if let Some(u) = res.pointer(ptr).and_then(|v| v.as_str()) {
            let f = out_dir.join(format!("{}_{}.glb", slug, name));
            println!("Downloaded {:?} ({} bytes)", f, download_binary(u, &f)?);
        }
    }
    println!("=== [2/2] Requesting {} motions for '{}' ===", ids.len(), slug);
    let mut anim_meta = Vec::new();
    for (n, chunk) in ids.chunks(10).enumerate() {
        let a = api_post(key, &format!("{}/animations", API_BASE), json!({"rig_task_id": rig_id, "action_ids": chunk}))?;
        let aid = a.get("result").and_then(|v| v.as_str()).ok_or_else(|| format!("No animation id in {}", a))?.to_string();
        let done = poll_task(key, "animations", &aid, &format!("{}:motions{}", slug, n))?;
        let u = done.pointer("/result/animation_glb_url").and_then(|v| v.as_str()).ok_or_else(|| format!("No glb url in {}", done))?;
        let f = out_dir.join(format!("{}_motions{}.glb", slug, if n == 0 { String::new() } else { format!("_{}", n + 1) }));
        println!("Downloaded {:?} ({} bytes)", f, download_binary(u, &f)?);
        anim_meta.push(json!({"task_id": aid, "action_ids": chunk}));
    }
    let meta = json!({"slug": slug, "source_mesh": mesh.to_string_lossy(), "rig_task_id": rig_id,
        "rig_expires_at": rig_done.get("expires_at"), "height_meters": height, "motions": anim_meta});
    fs::write(out_dir.join(format!("{}_meta.json", slug)), serde_json::to_string_pretty(&meta).unwrap()).map_err(|e| e.to_string())?;
    Ok(())
}

fn main() {
    let args: Vec<String> = env::args().collect();
    let cmd = args.get(1).map(|s| s.as_str()).unwrap_or("balance");
    let key = match load_api_key() {
        Ok(k) => k,
        Err(e) => {
            eprintln!("ERROR: {}", e);
            std::process::exit(1);
        }
    };

    match cmd {
        "balance" => match api_get(&key, &format!("{}/balance", API_BASE)) {
            Ok(v) => println!("Meshy Balance: {}", v),
            Err(e) => {
                eprintln!("Balance check failed: {}", e);
                std::process::exit(1);
            }
        },
        "character" => {
            if args.len() < 5 {
                eprintln!("Usage: meshy-cli character <slug> <image_path> <out_dir>");
                std::process::exit(1);
            }
            let slug = &args[2];
            let img = PathBuf::from(&args[3]);
            let out = PathBuf::from(&args[4]);
            if let Err(e) = run_character_pipeline(&key, slug, &img, &out) {
                eprintln!("Pipeline failed for {}: {}", slug, e);
                std::process::exit(1);
            }
        }
        "animate" => {
            if args.len() < 6 {
                eprintln!("Usage: meshy-cli animate <slug> <mesh.glb> <out_dir> <id,id,...> [height_m]");
                std::process::exit(1);
            }
            let ids: Vec<i64> = args[5].split(',').filter_map(|t| t.trim().parse().ok()).collect();
            let h = args.get(6).and_then(|t| t.parse().ok()).unwrap_or(1.45);
            if let Err(e) = run_animate_pipeline(&key, &args[2], &PathBuf::from(&args[3]), &PathBuf::from(&args[4]), &ids, h) {
                eprintln!("Animate pipeline failed for {}: {}", args[2], e);
                std::process::exit(1);
            }
        }
        "prop" => {
            if args.len() < 5 {
                eprintln!("Usage: meshy-cli prop <slug> <image_path> <out_dir>");
                std::process::exit(1);
            }
            let slug = &args[2];
            let img = PathBuf::from(&args[3]);
            let out = PathBuf::from(&args[4]);
            if let Err(e) = run_prop_pipeline(&key, slug, &img, &out) {
                eprintln!("Prop pipeline failed for {}: {}", slug, e);
                std::process::exit(1);
            }
        }
        "prop-batch" => {
            if args.len() < 4 {
                eprintln!("Usage: meshy-cli prop-batch <in_dir> <out_dir>");
                std::process::exit(1);
            }
            let in_dir = PathBuf::from(&args[2]);
            let out_dir = PathBuf::from(&args[3]);
            let mut handles = Vec::new();
            let entries = fs::read_dir(&in_dir).expect("Failed to read prop input dir");
            for entry in entries.flatten() {
                let p = entry.path();
                let ext = p.extension().and_then(|s| s.to_str()).unwrap_or("").to_ascii_lowercase();
                if ext == "jpg" || ext == "jpeg" || ext == "png" || ext == "webp" {
                    let slug = p.file_stem().and_then(|s| s.to_str()).unwrap_or("prop").to_string();
                    let k = key.clone();
                    let o = out_dir.clone();
                    handles.push(thread::spawn(move || {
                        if let Err(e) = run_prop_pipeline(&k, &slug, &p, &o) {
                            eprintln!("[ERROR] {}: {}", slug, e);
                        }
                    }));
                }
            }
            for h in handles {
                let _ = h.join();
            }
            println!("=== ALL PARALLEL PROPS COMPLETED ===");
        }
        _ => {
            eprintln!("Unknown command '{}'. Use 'balance', 'character', 'animate', 'prop', or 'prop-batch'.", cmd);
            std::process::exit(1);
        }
    }
}
