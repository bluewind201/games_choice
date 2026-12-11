class_name GameState
extends RefCounted

const SAVE_PATH := "user://save_summit_v07.json"
const DATA_PATH := "res://data/korea_mountain.json"

var data: Dictionary = {}
var player_name: String = "김대리"
var hero_gender: String = "m"
var hero_slug: String = "hero_male"

var tier_index: int = 0 # 0=하급(beginner), 1=중급(intermediate), 2=고급/하드(hard)
var max_unlocked_tier: int = 0
var country_tour_order: Array = [] # Randomized 5-country IDs for current tier
var tour_step_index: int = 0 # 0..4 index inside country_tour_order
var cleared_mountains_in_tier: Dictionary = {}
var combo_streak: int = 0
var fever_active: bool = false

var zone_index: int = 0
var current_route: String = "left" # "left" (계곡·비경 우회길) | "right" (암릉·절벽 지름길)
var dist_m: float = 0.0
var last_checkpoint_dist_m: float = 0.0

var lives: int = 5
var max_lives: int = 5
var stamina: float = 100.0
var body_temp: float = 100.0

var acorns: int = 480
var zone_earned_acorns: int = 0
var badges: int = 4

var current_weather_id: String = "clear"
var judge_buff_active: bool = false

var cleared_npcs: Dictionary = {}
var npc_best_stars: Dictionary = {}
var cleared_hidden: Dictionary = {}
var owned_items: Dictionary = {
	"head_none": true,
	"top_suit": true,
	"bottom_slacks": true,
	"shoes_sneakers": true,
	"pack_office": true,
	"hand_none": true,
	"acc_none": true
}
var equipped: Dictionary = {
	"head": "head_none",
	"top": "top_suit",
	"bottom": "bottom_slacks",
	"shoes": "shoes_sneakers",
	"backpack": "pack_office",
	"hand": "hand_none",
	"acc": "acc_none"
}
var unlocked_achievements: Dictionary = {}
var _rng := RandomNumberGenerator.new()

func load_master_data() -> bool:
	_rng.randomize()
	var f := FileAccess.open(DATA_PATH, FileAccess.READ)
	if f == null:
		push_error("Cannot open master data: " + DATA_PATH)
		return false
	var parsed = JSON.parse_string(f.get_as_text())
	if typeof(parsed) != TYPE_DICTIONARY:
		push_error("Invalid JSON in " + DATA_PATH)
		return false
	data = parsed
	if get_zones().size() > 0:
		current_weather_id = str(get_zone(0).get("default_weather", "clear"))
	if country_tour_order.is_empty():
		roll_random_country_tour()
	return true

func roll_random_country_tour() -> void:
	country_tour_order.clear()
	var ids: Array = []
	for m in data.get("world_mountains", []):
		ids.append(str(m.get("id", "")))
	for i in range(ids.size() - 1, 0, -1):
		var j := _rng.randi_range(0, i)
		var tmp = ids[i]
		ids[i] = ids[j]
		ids[j] = tmp
	country_tour_order = ids
	tour_step_index = 0
	cleared_mountains_in_tier.clear()

func get_current_mountain() -> Dictionary:
	var mountains: Array = data.get("world_mountains", [])
	if mountains.is_empty():
		return {}
	if country_tour_order.is_empty():
		roll_random_country_tour()
	var cur_id := str(country_tour_order[clampi(tour_step_index, 0, country_tour_order.size() - 1)])
	for m in mountains:
		if str(m.get("id", "")) == cur_id:
			return m
	return mountains[0]

func set_country_direct(country_id: String) -> Dictionary:
	if country_tour_order.is_empty():
		roll_random_country_tour()
	var found_idx := country_tour_order.find(country_id)
	if found_idx >= 0:
		tour_step_index = found_idx
	else:
		country_tour_order.insert(0, country_id)
		tour_step_index = 0
	zone_index = 1 if get_zones().size() > 1 else 0
	dist_m = 35.0
	last_checkpoint_dist_m = 0.0
	return get_current_mountain()

func cycle_country() -> Dictionary:
	var mountains: Array = data.get("world_mountains", [])
	if mountains.is_empty():
		return {}
	var cur_id := str(get_current_mountain().get("id", "kr_gureumbawi"))
	var idx := 0
	for i in range(mountains.size()):
		if str(mountains[i].get("id", "")) == cur_id:
			idx = i
			break
	var next_id := str(mountains[(idx + 1) % mountains.size()].get("id", "kr_gureumbawi"))
	return set_country_direct(next_id)

func get_zone_display_name(z_idx: int = -1) -> String:
	var target := zone_index if z_idx < 0 else z_idx
	var cur_m := get_current_mountain()
	var titles: Array = cur_m.get("zone_titles", [])
	if target >= 0 and target < titles.size():
		return str(titles[target])
	return str(get_zone(target).get("name", ""))

func award_country_treasure(prefer_index: int = -1) -> Dictionary:
	var cur_m := get_current_mountain()
	var t_ids: Array = cur_m.get("treasure_ids", [])
	if t_ids.is_empty():
		return {}
	var chosen_id := ""
	if prefer_index >= 0 and prefer_index < t_ids.size():
		chosen_id = str(t_ids[prefer_index])
	else:
		for tid in t_ids:
			var ts := str(tid)
			if not owned_items.has(ts):
				chosen_id = ts
				break
		if chosen_id.is_empty():
			chosen_id = str(t_ids[clampi(tier_index, 0, t_ids.size() - 1)])
	grant_reward_item(chosen_id)
	unlocked_achievements["ach_country_treasure"] = true
	for item in data.get("equipment", []):
		if str(item.get("id", "")) == chosen_id:
			return item
	return {}

func get_current_tier() -> Dictionary:
	var tiers: Array = data.get("difficulty_tiers", [])
	if tiers.is_empty():
		return { "id": "beginner", "order": 0, "short_label": "🌱 하급", "acorn_mult": 1.0 }
	return tiers[clampi(tier_index, 0, tiers.size() - 1)]

func cycle_hero() -> Dictionary:
	var heroes: Array = data.get("playable_heroes", [])
	if heroes.is_empty():
		return {}
	var idx := 0
	for i in range(heroes.size()):
		if str(heroes[i].get("slug", "")) == hero_slug:
			idx = i
			break
	var next_h: Dictionary = heroes[(idx + 1) % heroes.size()]
	hero_slug = str(next_h.get("slug", "hero_male"))
	player_name = str(next_h.get("name", "김대리"))
	hero_gender = "f" if hero_slug.contains("female") else "m"
	return next_h

func complete_current_mountain_and_advance() -> Dictionary:
	var cur_m := get_current_mountain()
	var cur_id := str(cur_m.get("id", "kr_gureumbawi"))
	cleared_mountains_in_tier[cur_id] = true
	unlocked_achievements["ach_summit_1950"] = true
	badges += 2 + tier_index
	var treasure_drop := award_country_treasure()

	if cleared_mountains_in_tier.size() >= data.get("world_mountains", []).size():
		var prev_tier := tier_index
		if tier_index < 2:
			tier_index += 1
			max_unlocked_tier = maxi(max_unlocked_tier, tier_index)
			if tier_index == 1:
				unlocked_achievements["ach_tier_intermediate"] = true
			elif tier_index == 2:
				unlocked_achievements["ach_tier_hard"] = true
		roll_random_country_tour()
		zone_index = 0
		dist_m = 0.0
		last_checkpoint_dist_m = 0.0
		cleared_npcs.clear()
		cleared_hidden.clear()
		return {
			"promoted": tier_index > prev_tier,
			"all_cleared": true,
			"new_tier": get_current_tier(),
			"next_mountain": get_current_mountain(),
			"treasure_drop": treasure_drop
		}
	else:
		tour_step_index = mini(country_tour_order.size() - 1, tour_step_index + 1)
		zone_index = 0
		dist_m = 0.0
		last_checkpoint_dist_m = 0.0
		cleared_npcs.clear()
		cleared_hidden.clear()
		return {
			"promoted": false,
			"all_cleared": false,
			"new_tier": get_current_tier(),
			"next_mountain": get_current_mountain(),
			"treasure_drop": treasure_drop
		}

func get_zones() -> Array:
	return data.get("zones", [])

func get_zone(idx: int = -1) -> Dictionary:
	var z_arr := get_zones()
	var target := zone_index if idx < 0 else idx
	target = clampi(target, 0, maxi(0, z_arr.size() - 1))
	return z_arr[target] if z_arr.size() > 0 else {}

func get_weathers() -> Array:
	return data.get("weathers", [])

func get_weather(w_id: String = "") -> Dictionary:
	var target := current_weather_id if w_id.is_empty() else w_id
	for w in get_weathers():
		if str(w.get("id", "")) == target:
			return w
	return get_weathers()[0] if get_weathers().size() > 0 else {}

func get_altitude_m() -> int:
	var z := get_zone()
	var m := get_current_mountain()
	var scale_h := float(m.get("summit_m", 1950)) / 1950.0
	var a0 := float(z.get("altitude_start_m", 80)) * scale_h
	var a1 := float(z.get("altitude_end_m", 180)) * scale_h
	var len_m := maxf(1.0, float(z.get("length_m", 600)))
	var t := clampf(dist_m / len_m, 0.0, 1.0)
	return int(round(lerpf(a0, a1, t)))

func add_acorns(amount: int) -> int:
	var tier_mult := float(get_current_tier().get("acorn_mult", 1.0))
	var fever_mult := 2.0 if (fever_active and tier_index >= 1) else 1.0
	var final_amt := int(round(float(amount) * tier_mult * fever_mult)) if amount > 0 else amount
	acorns += final_amt
	if final_amt > 0:
		zone_earned_acorns += final_amt
	return final_amt

func record_minigame_win(is_win: bool) -> void:
	if is_win:
		combo_streak += 1
		if tier_index >= 1 and combo_streak >= 3:
			fever_active = true
	else:
		combo_streak = 0
		fever_active = false

func apply_defeat_penalty(loss: int = 1) -> Dictionary:
	record_minigame_win(false)
	lives = maxi(0, lives - loss)
	if lives == 0:
		var penalty := int(floor(float(zone_earned_acorns) * 0.5))
		acorns = maxi(0, acorns - penalty)
		zone_earned_acorns = maxi(0, zone_earned_acorns - penalty)
		dist_m = last_checkpoint_dist_m
		lives = max_lives
		stamina = 100.0
		body_temp = 100.0
		return { "retreated": true, "lost_acorns": penalty }
	return { "retreated": false, "lost_acorns": 0 }

func advance_to_next_zone() -> bool:
	if zone_index + 1 >= get_zones().size():
		return false
	zone_index += 1
	dist_m = 0.0
	last_checkpoint_dist_m = 0.0
	zone_earned_acorns = 0
	badges += 1
	var z := get_zone()
	var pool: Array = z.get("weather_pool", ["clear"])
	if pool.size() > 0:
		current_weather_id = str(pool[zone_index % pool.size()])
	return true

func get_available_hidden_missions() -> Array:
	var result: Array = []
	for hm in data.get("hidden_missions", []):
		if int(hm.get("zone_index", -1)) != zone_index:
			continue
		var req := str(hm.get("weather_req", "any"))
		var ok := false
		match req:
			"any":
				ok = true
			"rain":
				ok = (current_weather_id == "rain")
			"fog_or_rain":
				ok = (current_weather_id == "fog" or current_weather_id == "rain")
			"snow_or_fog":
				ok = (current_weather_id == "snow" or current_weather_id == "fog")
			_:
				ok = (current_weather_id == req)
		if ok:
			result.append(hm)
	return result

func buy_or_equip_item(item_id: String) -> Dictionary:
	for item in data.get("equipment", []):
		if str(item.get("id", "")) == item_id:
			var slot := str(item.get("slot", "head"))
			var req_tier := int(item.get("min_tier", 0))
			if max_unlocked_tier < req_tier and tier_index < req_tier and not owned_items.has(item_id):
				return { "ok": false, "reason": "상위 난이도 해금 필요" }
			if owned_items.has(item_id):
				equipped[slot] = item_id
				if bool(item.get("is_country_treasure", false)):
					unlocked_achievements["ach_country_treasure"] = true
				return { "ok": true, "action": "equipped", "name": item.get("name", "") }
			var p_acorn := int(item.get("price_acorns", 0))
			var p_badge := int(item.get("price_badges", 0))
			if acorns < p_acorn or badges < p_badge:
				return { "ok": false, "reason": "재화 부족" }
			acorns -= p_acorn
			badges -= p_badge
			owned_items[item_id] = true
			equipped[slot] = item_id
			if bool(item.get("is_country_treasure", false)):
				unlocked_achievements["ach_country_treasure"] = true
			return { "ok": true, "action": "bought_and_equipped", "name": item.get("name", "") }
	return { "ok": false, "reason": "아이템 없음" }

func grant_reward_item(item_id: String) -> void:
	if item_id.is_empty():
		return
	owned_items[item_id] = true
	for item in data.get("equipment", []):
		if str(item.get("id", "")) == item_id:
			equipped[str(item.get("slot", "head"))] = item_id
			if bool(item.get("is_country_treasure", false)):
				unlocked_achievements["ach_country_treasure"] = true
			break

func buy_consumable(cons_id: String) -> bool:
	for c in data.get("shop_consumables", []):
		if str(c.get("id", "")) == cons_id:
			var pa := int(c.get("price_acorns", 0))
			var pb := int(c.get("price_badges", 0))
			if acorns < pa or badges < pb:
				return false
			acorns -= pa
			badges -= pb
			match str(c.get("effect", "")):
				"heal_1":
					lives = mini(max_lives, lives + 1)
				"judge_buff":
					judge_buff_active = true
				"stamina_full":
					stamina = 100.0
					body_temp = 100.0
				"max_heart_1":
					if max_lives < 8:
						max_lives += 1
						lives = max_lives
			return true
	return false

func save_to_disk() -> bool:
	var payload := {
		"player_name": player_name,
		"hero_gender": hero_gender,
		"hero_slug": hero_slug,
		"tier_index": tier_index,
		"max_unlocked_tier": max_unlocked_tier,
		"country_tour_order": country_tour_order,
		"tour_step_index": tour_step_index,
		"cleared_mountains_in_tier": cleared_mountains_in_tier,
		"zone_index": zone_index,
		"current_route": current_route,
		"dist_m": dist_m,
		"lives": lives,
		"max_lives": max_lives,
		"acorns": acorns,
		"badges": badges,
		"current_weather_id": current_weather_id,
		"cleared_npcs": cleared_npcs,
		"npc_best_stars": npc_best_stars,
		"cleared_hidden": cleared_hidden,
		"owned_items": owned_items,
		"equipped": equipped,
		"unlocked_achievements": unlocked_achievements
	}
	var f := FileAccess.open(SAVE_PATH, FileAccess.WRITE)
	if f == null:
		return false
	f.store_string(JSON.stringify(payload, "  "))
	return true

func load_from_disk() -> bool:
	if not FileAccess.file_exists(SAVE_PATH):
		return false
	var f := FileAccess.open(SAVE_PATH, FileAccess.READ)
	if f == null:
		return false
	var parsed = JSON.parse_string(f.get_as_text())
	if typeof(parsed) != TYPE_DICTIONARY:
		return false
	player_name = str(parsed.get("player_name", player_name))
	hero_gender = str(parsed.get("hero_gender", hero_gender))
	hero_slug = str(parsed.get("hero_slug", hero_slug))
	tier_index = int(parsed.get("tier_index", tier_index))
	max_unlocked_tier = int(parsed.get("max_unlocked_tier", max_unlocked_tier))
	if typeof(parsed.get("country_tour_order")) == TYPE_ARRAY and parsed["country_tour_order"].size() > 0:
		country_tour_order = parsed["country_tour_order"]
	tour_step_index = int(parsed.get("tour_step_index", tour_step_index))
	if typeof(parsed.get("cleared_mountains_in_tier")) == TYPE_DICTIONARY:
		cleared_mountains_in_tier = parsed["cleared_mountains_in_tier"]
	zone_index = int(parsed.get("zone_index", zone_index))
	current_route = str(parsed.get("current_route", current_route))
	dist_m = float(parsed.get("dist_m", dist_m))
	lives = int(parsed.get("lives", lives))
	max_lives = int(parsed.get("max_lives", max_lives))
	acorns = int(parsed.get("acorns", acorns))
	badges = int(parsed.get("badges", badges))
	current_weather_id = str(parsed.get("current_weather_id", current_weather_id))
	if typeof(parsed.get("cleared_npcs")) == TYPE_DICTIONARY:
		cleared_npcs = parsed["cleared_npcs"]
	if typeof(parsed.get("npc_best_stars")) == TYPE_DICTIONARY:
		npc_best_stars = parsed["npc_best_stars"]
	if typeof(parsed.get("cleared_hidden")) == TYPE_DICTIONARY:
		cleared_hidden = parsed["cleared_hidden"]
	if typeof(parsed.get("owned_items")) == TYPE_DICTIONARY:
		owned_items = parsed["owned_items"]
	if typeof(parsed.get("equipped")) == TYPE_DICTIONARY:
		equipped = parsed["equipped"]
	if typeof(parsed.get("unlocked_achievements")) == TYPE_DICTIONARY:
		unlocked_achievements = parsed["unlocked_achievements"]
	return true
