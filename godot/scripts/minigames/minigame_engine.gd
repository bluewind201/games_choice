class_name MinigameEngine
extends RefCounted

var active: bool = false
var mg_type: String = "stair_race"
var title: String = ""
var time_limit: float = 25.0
var elapsed: float = 0.0
var difficulty: int = 1
var tier_order: int = 0 # 0=하급, 1=중급, 2=하드
var tier_speed_mult: float = 1.0
var judge_bonus: float = 1.0

# 공통 점수/상태
var progress: float = 0.0 # 0..100
var rival_progress: float = 0.0
var breath: float = 20.0
var bridge_tilt: float = 0.0 # -1.0..+1.0 for wobbly_bridge & rope_swing
var rope_phase: float = 0.0
var last_key: String = ""
var active_lane: int = 1 # 0=Z, 1=X, 2=C
var danger_lane: int = -1 # 낙석/함정 레인
var lane_timer: float = 0.0
var needle_pos: float = 0.5 # 0..1 for timing/balance
var needle_vel: float = 1.2
var sequence: Array = []
var seq_index: int = 0
var finished: bool = false
var won: bool = false
var stars: int = 0
var status_hint: String = ""

var _rng := RandomNumberGenerator.new()

func start(type_id: String, mg_title: String, zone_idx: int, has_judge_buff: bool = false, custom_duration: float = 0.0, diff_tier: int = 0) -> void:
	_rng.randomize()
	active = true
	finished = false
	won = false
	stars = 0
	mg_type = type_id
	title = mg_title
	tier_order = clampi(diff_tier, 0, 2)
	tier_speed_mult = 1.0 if tier_order == 0 else (1.24 if tier_order == 1 else 1.48)
	difficulty = clampi(zone_idx + 1, 1, 8)
	var tier_judge := 1.0 if tier_order == 0 else (0.88 if tier_order == 1 else 0.76)
	judge_bonus = (1.25 if has_judge_buff else 1.0) * tier_judge
	elapsed = 0.0
	time_limit = custom_duration if custom_duration > 0.0 else (28.0 if type_id == "stair_race" or type_id == "medley" else 18.0)
	progress = 50.0 if type_id == "balance" else 0.0
	rival_progress = 0.0
	breath = 20.0
	bridge_tilt = 0.0
	rope_phase = 0.0
	last_key = ""
	active_lane = _rng.randi_range(0, 2)
	danger_lane = (active_lane + 1 + _rng.randi_range(0, 1)) % 3
	lane_timer = 0.0
	needle_pos = 0.5
	needle_vel = (1.1 + float(difficulty) * 0.16) * tier_speed_mult
	_rebuild_sequence()
	status_hint = get_rule_summary()

func _rebuild_sequence() -> void:
	sequence.clear()
	var keys := ["Z", "X", "C"]
	var count := mini(8, 3 + int(difficulty / 2) + tier_order)
	for i in range(count):
		sequence.append(keys[_rng.randi_range(0, 2)])
	seq_index = 0

func get_rule_summary() -> String:
	match mg_type:
		"cliff_traverse":
			return "🧗 절벽 벼랑 통과! 낙석 그림자를 피해 초록 안전 발판(좌:Z / 중:X / 우:C)으로 게걸음 이동!"
		"rock_climbing":
			return "⛰️ 수직 암벽 클라이밍! 반짝이는 컬러 홀드(좌:Z / 중:X / 우:C)를 정확히 짚어 꼭대기까지 등반!"
		"rope_swing":
			return "🪢 흔들리는 외줄 밧줄! Z(좌)·C(우)로 반동을 키우고 초록 스윗스팟 순간 X로 점프 전진!"
		"wobbly_bridge":
			return "🌉 흔들거리는 출렁다리! 강풍 기울기를 Z(좌)·C(우)로 수평 유지하면서 X 연타로 다리 완주!"
		"stair_race":
			return "Z·X 번갈아 계단 오르기! 숨 게이지 60~90% 초록 구간에서 C 심호흡!"
		"mash":
			return "제한 시간 안에 Z · X · C 번갈아 빠르게 연타해 게이지 100% 달성!"
		"timing":
			return "바늘이 정중앙 초록 구간(40~60%)에 들어왔을 때 X 버튼 정확히 입력!"
		"catch", "dodge":
			return "불이 켜진 칸(좌:Z / 중:X / 우:C)을 재빠르게 눌러 처리하세요!"
		"rhythm", "memory":
			return "화면에 제시된 Z · X · C 순서를 그대로 따라 입력하세요!"
		"balance":
			return "바람·흔들림에 맞서 Z(왼쪽) / C(오른쪽)로 중심을 30~70% 안에 유지!"
		"medley":
			return "산신령 최종 메들리! 표시되는 칸(Z·X·C)을 연속으로 정확히 돌파하세요!"
		_:
			return "Z · X · C 3버튼으로 목표 게이지 100%를 채우세요!"

func step(delta: float) -> void:
	if not active or finished:
		return
	elapsed += delta
	var speed_scale := (1.0 + float(difficulty - 1) * 0.11) * tier_speed_mult

	match mg_type:
		"cliff_traverse":
			lane_timer += delta * speed_scale
			if lane_timer >= 1.25:
				lane_timer = 0.0
				active_lane = _rng.randi_range(0, 2)
				danger_lane = (active_lane + 1) % 3
		"rock_climbing":
			lane_timer += delta * speed_scale
			if lane_timer >= 1.4:
				lane_timer = 0.0
				active_lane = _rng.randi_range(0, 2)
		"rope_swing":
			rope_phase += delta * 2.9 * speed_scale
			needle_pos = 0.5 + sin(rope_phase) * 0.46
		"wobbly_bridge":
			var gust := sin(elapsed * 3.1) * 0.72 * speed_scale + cos(elapsed * 5.3) * 0.35 * float(tier_order + 1) * 0.4
			bridge_tilt = clampf(bridge_tilt + gust * delta, -1.0, 1.0)
			needle_pos = clampf(0.5 + bridge_tilt * 0.5, 0.0, 1.0)
			if absf(bridge_tilt) >= 0.96:
				_conclude(false)
				return
		"stair_race":
			rival_progress = minf(100.0, rival_progress + delta * (2.5 + float(difficulty) * 0.32) * tier_speed_mult)
			breath = maxf(0.0, breath - delta * 6.0)
			if rival_progress >= 100.0:
				_conclude(false)
				return
		"timing":
			needle_pos += needle_vel * delta * speed_scale
			if needle_pos > 1.0:
				needle_pos = 1.0
				needle_vel = -absf(needle_vel)
			elif needle_pos < 0.0:
				needle_pos = 0.0
				needle_vel = absf(needle_vel)
		"catch", "dodge", "medley":
			lane_timer += delta * speed_scale
			if lane_timer >= 1.35:
				lane_timer = 0.0
				active_lane = _rng.randi_range(0, 2)
		"balance":
			var drift := sin(elapsed * 2.3) * 26.0 * speed_scale
			progress = clampf(progress + drift * delta, 0.0, 100.0)
			if progress <= 4.0 or progress >= 96.0:
				_conclude(false)
				return
			if elapsed >= time_limit:
				_conclude(true)
				return

	if elapsed >= time_limit and not finished:
		if mg_type == "balance":
			_conclude(progress >= 25.0 and progress <= 75.0)
		else:
			_conclude(progress >= 100.0)

func press_button(key: String) -> String:
	if not active or finished:
		return ""
	var k := key.to_upper()
	if k != "Z" and k != "X" and k != "C":
		return ""

	match mg_type:
		"cliff_traverse":
			var safe_key: String = ["Z", "X", "C"][active_lane]
			if k == safe_key:
				progress = minf(100.0, progress + 18.5 * maxf(0.85, judge_bonus))
				active_lane = _rng.randi_range(0, 2)
				danger_lane = (active_lane + 1 + _rng.randi_range(0, 1)) % 3
				lane_timer = 0.0
				status_hint = "절벽 발판 안착! 낙석 회피 성공!"
			else:
				progress = maxf(0.0, progress - 8.0)
				status_hint = "위험! 낙석 없는 [%s] 발판으로 피하세요!" % safe_key
			if progress >= 100.0:
				_conclude(true)
		"rock_climbing":
			var hold_key: String = ["Z", "X", "C"][active_lane]
			if k == hold_key:
				progress = minf(100.0, progress + 14.5 * maxf(0.85, judge_bonus))
				var prev := active_lane
				active_lane = (prev + _rng.randi_range(1, 2)) % 3
				lane_timer = 0.0
				status_hint = "영차! 컬러 홀드 그립 성공! (고도 %.0f%%)" % progress
			else:
				progress = maxf(0.0, progress - 6.0)
				status_hint = "손 미끄러짐! 빛나는 [%s] 홀드를 잡으세요!" % hold_key
			if progress >= 100.0:
				_conclude(true)
		"rope_swing":
			if k == "Z" or k == "C":
				breath = minf(100.0, breath + 18.0)
				status_hint = "밧줄 반동 충전 중! (탄력 %.0f%%) 초록 중앙에서 X 점프!" % breath
			elif k == "X":
				var sweet := 0.22 * maxf(0.75, judge_bonus)
				if absf(needle_pos - 0.5) <= sweet:
					var boost := 28.0 + (12.0 if breath >= 35.0 else 0.0)
					progress = minf(100.0, progress + boost)
					breath = 0.0
					status_hint = "환상적인 타잔 밧줄 스윙 점프!"
				else:
					progress = maxf(0.0, progress - 7.0)
					status_hint = "타이밍이 어긋났어요! 밧줄이 중앙 초록 구간일 때 X!"
			if progress >= 100.0:
				_conclude(true)
		"wobbly_bridge":
			if k == "Z":
				bridge_tilt = clampf(bridge_tilt - 0.26, -1.0, 1.0)
				status_hint = "왼쪽 체중 이동! 수평 유지 중!"
			elif k == "C":
				bridge_tilt = clampf(bridge_tilt + 0.26, -1.0, 1.0)
				status_hint = "오른쪽 체중 이동! 수평 유지 중!"
			elif k == "X":
				if absf(bridge_tilt) <= 0.58:
					progress = minf(100.0, progress + 11.5 * maxf(0.85, judge_bonus))
					status_hint = "출렁다리 전진! (%.0f%%)" % progress
				else:
					bridge_tilt = clampf(bridge_tilt * 1.15, -1.0, 1.0)
					status_hint = "다리가 너무 기울었어요! Z·C로 먼저 수평을 잡으세요!"
			needle_pos = clampf(0.5 + bridge_tilt * 0.5, 0.0, 1.0)
			if progress >= 100.0:
				_conclude(true)
		"stair_race":
			if k == "C":
				if breath >= 58.0 and breath <= 94.0:
					breath = maxf(0.0, breath - 55.0)
					progress = minf(100.0, progress + 6.0 * judge_bonus)
					status_hint = "시원한 심호흡 성공! 가속!"
				else:
					status_hint = "호흡 타이밍 삐끗!"
			else:
				if k == last_key:
					status_hint = "같은 발 연속 입력으로 휘청!"
				elif breath >= 98.0:
					status_hint = "숨이 차서 C 심호흡이 필요해요!"
				else:
					last_key = k
					progress = minf(100.0, progress + 4.2 * judge_bonus)
					breath = minf(100.0, breath + 7.5)
					status_hint = "영차! 한 계단 상승!"
			if progress >= 100.0:
				_conclude(true)
		"mash":
			var gain := (6.2 if k != last_key else 2.8) * judge_bonus
			last_key = k
			progress = minf(100.0, progress + gain)
			status_hint = "빠른 연타! %.0f%%" % progress
			if progress >= 100.0:
				_conclude(true)
		"timing":
			var half_window := 0.14 * judge_bonus
			if k == "X" and absf(needle_pos - 0.5) <= half_window:
				progress = minf(100.0, progress + 35.0)
				status_hint = "정확한 타이밍 적중!"
			else:
				progress = maxf(0.0, progress - 8.0)
				status_hint = "아깝다! 초록 중앙에서 X!"
			if progress >= 100.0:
				_conclude(true)
		"catch", "dodge", "medley":
			var target_key: String = ["Z", "X", "C"][active_lane]
			if k == target_key:
				progress = minf(100.0, progress + (16.0 if mg_type == "medley" else 20.0) * judge_bonus)
				active_lane = _rng.randi_range(0, 2)
				lane_timer = 0.0
				status_hint = "나이스 캐치!"
			else:
				progress = maxf(0.0, progress - 6.0)
				status_hint = "틀린 칸! 지금은 [%s]!" % target_key
			if progress >= 100.0:
				_conclude(true)
		"rhythm", "memory":
			var expected := str(sequence[seq_index])
			if k == expected:
				seq_index += 1
				progress = minf(100.0, progress + (100.0 / float(maxi(1, sequence.size() * 2))) * judge_bonus)
				status_hint = "정답! (%d/%d)" % [seq_index, sequence.size()]
				if seq_index >= sequence.size():
					_rebuild_sequence()
				if progress >= 100.0:
					_conclude(true)
			else:
				seq_index = 0
				status_hint = "순서 실수! 처음부터 [%s]!" % str(sequence[0])
		"balance":
			if k == "Z":
				progress = clampf(progress - 11.0, 0.0, 100.0)
				status_hint = "왼쪽 균형 보정!"
			elif k == "C":
				progress = clampf(progress + 11.0, 0.0, 100.0)
				status_hint = "오른쪽 균형 보정!"

	return status_hint

func _conclude(is_win: bool) -> void:
	finished = true
	active = false
	won = is_win
	if not is_win:
		stars = 0
		status_hint = "아쉽게 패배! 라이프 감소"
		return
	var remain_ratio := clampf((time_limit - elapsed) / maxf(1.0, time_limit), 0.0, 1.0)
	if remain_ratio >= 0.35:
		stars = 3
	elif remain_ratio >= 0.15:
		stars = 2
	else:
		stars = 1
	status_hint = "클리어 성공! ★%d 달성!" % stars
