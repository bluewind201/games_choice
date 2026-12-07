# Copies what 워누님 drops into "정리" to the names the game looks for. Originals stay where they are.
# Run: python -I _sort.py   (prints what was copied and what it could not place)
import os, shutil, glob, sys
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, '정리')
MAP = [  # keyword in the file name -> (folder, game name)
 ('fingertip', 'rocks', 'rock_hold_crimp_a'), ('dome', 'rocks', 'rock_hold_sloper_a'), ('moss-shelf', 'rocks', 'rock_hold_rest'),
 ('cracked', 'rocks', 'rock_hold_crumble'), ('pebble-foothold', 'rocks', 'rock_hold_foot_a'), ('moss-boulder', 'rocks', 'rock_boulder_moss_a'),
 ('layered-cliff', 'rocks', 'rock_cliff_chunk_a'), ('overhang', 'rocks', 'rock_overhang'), ('standing-shelf', 'rocks', 'rock_ledge'),
 ('cairn', 'rocks', 'rock_cairn'), ('jug', 'rocks', 'rock_hold_jug_a'),
 ('bench', 'places', 'place_summit_bench'), ('signpost', 'places', 'place_summit_sign'), ('flag', 'places', 'place_summit_flag'),
 ('spring', 'places', 'place_water_spring'), ('lodge', 'places', 'place_shelter_lodge'), ('cabin', 'places', 'place_shelter_lodge'),
 ('campfire', 'places', 'place_shelter_campfire'), ('lantern', 'places', 'place_shelter_lantern'), ('stall', 'places', 'place_shelter_stall'),
 ('table', 'places', 'place_shelter_table'), ('anchor', 'places', 'place_rope_anchor'), ('summit-stone', 'places', 'place_summit_stone'),
 ('pavilion', 'places', 'place_shelter_pavilion'), ('mountain-shelter', 'places', 'place_shelter_lodge'),
 ('granite-mountain', 'background', 'bg_peak_rocky'),
 ('korean-pine', 'background', 'bg_tree_pine'), ('korean-maple', 'background', 'bg_tree_maple'), ('oak', 'background', 'bg_tree_oak'),
 ('ridge', 'background', 'bg_ridge_far'), ('peak', 'background', 'bg_peak_rocky'), ('hill', 'background', 'bg_hill_forest'),
 ('cloud', 'background', 'bg_cloud_a'), ('waterfall', 'background', 'bg_waterfall'), ('bush', 'background', 'bg_bush_a'),
 ('grass', 'background', 'bg_grass_tuft'), ('bird', 'background', 'bg_bird'), ('sparrow', 'background', 'bg_bird'),
]
done, lost = [], []
for f in sorted(glob.glob(os.path.join(SRC, '**', '*.glb'), recursive=True)):
    n = os.path.basename(f).lower().replace('_', '-').replace(' ', '-')
    if n.startswith('motion-'): continue   # motions go through _motions.py, not the model folders
    hit = next((m for m in MAP if m[0] in n), None)
    if n.startswith(('rock-', 'place-', 'bg-', 'npc-')) and hit is None:
        hit = ('', {'rock': 'rocks', 'plac': 'places', 'bg-': 'background', 'npc-': 'npc'}[n[:4] if n[:3] != 'bg-' else 'bg-'], os.path.basename(f)[:-4].replace('-', '_'))
    if hit is None: lost.append(os.path.basename(f)); continue
    dst = os.path.join(HERE, hit[1], hit[2] + '.glb'); os.makedirs(os.path.dirname(dst), exist_ok=True)
    if not os.path.exists(dst) or os.path.getmtime(dst) < os.path.getmtime(f) or os.path.getsize(dst) != os.path.getsize(f):
        shutil.copy2(f, dst); done.append(os.path.basename(f) + ' -> ' + hit[1] + '/' + hit[2] + '.glb')
print('COPIED', len(done)); [print('  ' + d) for d in done]
print('UNPLACED', len(lost)); [print('  ' + d) for d in lost]
