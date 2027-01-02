# A friend on the new body (2 January 2027, Ajay first, not in the game)

The head shape max picked (`style_head/head.py`, eye size B), on the MHR body (Apache-2.0), with attacks built from key poses.

1. `run.sh a_src.py`, `run.sh a_bare.py ajay`: clothes and bare body from the earlier Ajay build.
2. `mhr/fit_body.py ajay`: shapes the new body to them (mean gap 3.8 mm).
3. `run.sh a_hair.py ajay`: grows the hair on the new head. What is Ajay's (brows, nose, colours, curls) is in `faces.py`.
4. `mhr/moves.py ajay`: key poses in `K`, timing in `MV`, solved so that planted feet do not slide.
5. `mhr/person.py ajay`: writes `out/ajay/ajay_new.glb`. Skin corrections for bending go in as 32 shapes keyed in each clip, so Godot needs no extra code.
6. `mhr/check.py ajay`: reads the file as a game would and compares it with the real body (2.6 mm at worst over 40 frames).
7. `round.sh`, or `new.sh ajay newfilm`: films it. **Filming opens a window even though it is off the screen, which pulls max out of a
   full-screen game.** The film scripts refuse to run while Deadlock is open; check for other games first.

`core.py`, `fit_body.py`, `glb.py`, `moves.py`, `person.py`, `people_hair.py` and `check.py` live in the lab's `mhr/` folder, the rest in the lab itself.

Left to do before the game: 190,000 triangles and 62 MB must come down, hair tips are rough, armpits still crease.
