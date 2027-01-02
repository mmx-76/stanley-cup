# Tom from a free character (2 January 2027, a sample, not in the game)

Base body and peasant outfit by Quaternius, CC0 1.0, from quaternius.itch.io ("Universal Base Characters" and "Modular Character Outfits -
Fantasy", the free Standard versions). Unpacked into the lab's `packs/base` and `packs/outfits`; not committed. max approved both downloads.

- `src.py` reads the packs. Body and outfit share one 65-bone skeleton with the same rest pose, so parts swap freely.
- `motion.py` carries our key-pose attacks (`new_body/moves.py`) over: same turns per bone, legs re-solved so planted feet stay put. It reads
  `q/mhr_motion.npz`, the joints of `ajay_moves.npz`, its rest pose and its flat-footed pose, saved from `new_body/core.py`.
- `build.py` writes the untouched character (`out/baseq`) and Tom (`out/tomq`): blond hair, softer brows, rosier skin, a little of the
  outfit's own muscle shape, and the outfit repainted as check shirt, jeans and muddy boots over the artist's shading. 17,400 triangles.
- `new.sh tomq qfilm`, then the same for `baseq`, then `side.py`: the two side by side. Filming opens a window: never while a game is running.

To do: no facial expressions (the free version has none), red stud and buckle should be metal, small gap inside the collar.
