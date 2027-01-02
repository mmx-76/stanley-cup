# Photo to fighter

Turns a photo of a friend (who has said yes) into a human model with skeleton, face shapes, clothes, hair and moves.
Everything runs on this PC. Photos are never uploaded, never committed and never used as texture: only the shape of
the face is measured from them, and colours are picked by hand.

**Rule: max approves the look (pictures and clip) before a fighter goes into the game.**

## Steps for a new friend

The scripts expect a working folder holding downloads and photos: `tools/studio/lab` (ignored by git). Copy this folder's
files there, and run from there in Git Bash.

1. Put photos in `photos/` and write `photos/<name>.cfg.json`:
   `{"lam":0.06,"deep":3,"views":[{"img":"<name>.jpg","box":[left,top,right,bottom],"f":1.6}]}`.
   `box` is roughly the head, `f` the lens (1.6 is about a phone's normal lens). More views make a better head.
   Best set: front, three-quarter, side; relaxed face, even light, hair off the forehead.
2. `venv/Scripts/python fit.py <name>` matches the head (about 40 seconds). Aim for a mean gap under 1% of face width.
   If the profile looks odd, raise `lam` or `deep`.
3. Add an entry to `people.py`: body, skin, eyes, brows, clothes, hair, what they hold. `hair` takes a hairline (angle from
   the front, height above the eyes) and a function giving length, lift and direction for each part of the head.
4. Choose moves in `anims_list.py`. `time` retimes a move with (new frame, share of the old move) pairs, so a strike can
   wind up, snap and settle. `chin` lifts the head. `tweak` in `anim.py`'s `bake` can change any bone for a unique attack.
5. `bash go.sh <name>` builds, animates and films off screen (about a minute). It writes `out/<name>/<name>_human.glb`,
   `cmp.png` (moves) and `cmp2.png` (face).
6. `bash movie.sh <name>` makes the clip. Edit `show/clip.json` to choose shots.
   `bash face.sh <name>` builds and films only the stills; `bash waist.sh <name>` films the waist in every move.
   `bash versus.sh <name>` puts the model beside the photo, from the photo's own camera (for your eyes only, it stays in the lab).
7. Show max. Change what they ask. Only then put the fighter in the game.

`build.py` still borrows Tom's boots and swords from `models/perfect_tom_body.glb`; another friend needs their own.

## The look max asked for (1 January 2027)

Anime-like, for every friend: mostly flat, smooth faces with no detail but a small clear nose, a thin mouth and large clean
eyes; solid pointed locks of hair; a simple top half; clothes may keep real material detail. Real jeans shape and realistic
legs were liked. Still clearly the friend, through hair, colouring, brows, face shape and outfit. In `people.py`:

- `anime` turns the drawn face on (`anime.py`). The head keeps its own outline from the photo; then eyes, nose, mouth and brows
  are redrawn from a few sizes in metres: `eye_w`, `eye_h`, `eye_out`, `eye_down`, `iris_r`, `lash`, `brow_w`, `brow_t`, `brow_z`, `brow_tilt`,
  `nose_h`, `nose_w`, `nose_lift`, `mouth_w`, `mouth_at`, `jaw`, `short`, `cheek`, `tuck`, and the colours. Skin, eyes and mouth are painted,
  nothing comes from the photo or a skin picture. Blink, shout, hurt, strain, worn and smile still work.
- `bash head.sh <name>` builds and shows the head from the front, three-quarter, side and back, with its expressions.
- `caricature` exaggerates what makes the face theirs, `head_size` the head, `shape` adds muscle and bolder features.
- `clean` paints the skin smoother. `browshape` sets how strong the brows are (`brows.py`).
- `hair` with a `layer` function is the style for every human: three overlapping layers of curved sheets (`hair.sheets`), each
  painted with fine strands that part into points. `layer(angle, up, x, height, n)` sets length, width, lift and sweep for layer n;
  each friend keeps their own cut and colour. `lock_atlas.py lock_atlas.png` draws the strands; run it once before the first build.
- `hair` with a `lock` function gives solid, tapered locks (`hair.locks`); with `zone` alone it gives thin strands.
- `gilet` cuts a quilted gilet from the shirt itself (`gilet.py`), so it fits and bends with any body.

`anim.py` keeps arms, hands and blades outside the body in every frame, and prints how deep each was before and after.

Trails: the model has `blade_r_base`, `blade_r_tip`, `blade_l_base` and `blade_l_tip`, which move with the hands.

## The faces now (2 January 2027): max found the redrawn anime faces odd, so this replaces them

`gameface.py`, switched on by `game(...)` at the end of `people.py`. It keeps the person's own fitted head, with its real brow,
nose, lips, jaw and chin, and only tidies it: smoother planes, eyes a little larger than life, clean painted skin, a painted
iris on the real eyeball, solid lashes and brows. `anime.py` is used only for a person without a `game` entry.

- `eyes` and `eye_tall` size the eyes, `iris` the iris in metres; `nose_small`, `nose_up`, lips and `tache` do what they say.
- Tom: no gilet, more muscle, `blade` shortens the knives. `ease` in `anims_list.py` straightens a move towards standing upright
  (trunk, legs) and keeps the feet on the ground.
- Cal: `belly` is one round shape (centre, radii); `ball` in the outfit keeps it round while it moves.
- Luc: `yoke` is the black top of the puffer.
- `bash all.sh tom cal luc ajay` builds, animates and checks everyone, with a sheet each (`c_<person>.png`).

Known faults: Tom's blades still pass through the body in 6 of 90 frames of the roll (worst 52 mm), Ajay's arms cut 11 mm into
the body in the roll, and Cal shows some belly between shirt and jeans.

## Cal, Luc and Ajay

Everyone but Tom gets their clothes from `outfit.py`: each garment is cut and measured on the person's own body, and the
choices (colours, trims, cap, badge, stripes, pint) are the `outfit` part of their entry in `people.py`. Their moves are in
`anims_list.py`. Ajay has no photo, so that head is made by hand from earlier pictures.

- `bash trio.sh cal luc ajay` builds them, with a check sheet each (`c_<person>.png`).
- `bash moves.sh <person>` shows every move from two sides (`m_<person>.png`) and writes the clip plan.
- `film.ps1 <person> film`, then `bash movie.sh <person> film`, makes the clip.
- `python lineup.py 1`, then `lineup.ps1`, films everyone side by side.

Linen trousers are `linen` in the `legs` part. A shirt with `hug` rests on the belly, and `calm_belly` softens how the body
itself bends there, because shirt and skin must move as one or the skin pokes through.

Known fault: Cal's shirt still folds over itself when bending right down.

## Setting up the working folder again

- Blender 5.3 in `tools/blender` and Godot in `tools/godot`, as for the rest of the game.
- `blender_user/`: a private Blender profile with the MPFB 2.0.18 add-on.
- `mhdata/`: MakeHuman asset packs unzipped together (system assets, bodyparts04, eyebrows01, eyelashes01, faceunits01,
  hair01, shirts01, pants01, shoes01, skins01 to 03), and that folder set as MPFB's second data folder.
- `packs/ual1`, `packs/ual2`: Universal Animation Library 1 and 2, Standard version.
- `dl/face_landmarker.task`: Google's face finder.
- `venv/`: Python 3.12 with mediapipe, opencv-contrib-python, scipy, trimesh, embreex, pillow, imageio-ffmpeg.
- `bash run.sh setup_fit.py` once, for the plain head and its 392 shapes. `atlas.py` redraws `hair_atlas.png`.

## Licences

| What | Where from | Licence |
| --- | --- | --- |
| MPFB add-on | extensions.blender.org/add-ons/mpfb | GPL code, models made with it are CC0 |
| MakeHuman packs listed above | static.makehumancommunity.org/assets/assetpacks.html | CC0 |
| Universal Animation Library 1 and 2 | quaternius.com | CC0 |
| MediaPipe face finder | Google | only a tool on this PC, nothing of it is in the game |

Packs hair02, hair03, shirts02, shirts03, shoes02, shoes03 and pants02 hold CC-BY work: using any needs a credit in the
game. The Bandai Namco motion set is non-commercial, so it is not used. Mixamo needs an account: ask max first.

## Still to do before the first one goes in the game

- Bring 139,000 triangles (21,000 of them hair) and 26 MB down (about 60,000 and 2K textures), then measure four fighters at 2560x1440.
- Load a `Skeleton3D` fighter in the game: named clips, same face shape names, and the old 12 joints kept as real nodes
  on the matching bones, so that hits, held things and effects still work.
