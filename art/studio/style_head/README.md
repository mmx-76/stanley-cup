# The face shape for every fighter (2 January 2027)

max picked a head shape (a plain stylised head with floating eyes) and wants it for all characters. `head.py` is our own head to those
proportions, sculpted from rounded volumes; nothing of the picture's mesh is used.

- `D` holds the proportions, as shares of head height: skull, face, cheek, chin, jaw, sunken eye area, nose, mouth. Change a few per friend.
- Edge loops run out from the mouth over the whole head to the neck, so the mouth opens cleanly.
- Eyes, lashes and brows are separate pieces laid on the face (`eyes`). `ex` sets the expression: open, up, wide, smile.
- `run.sh t_head.py <out> <a|b> <calm|smile|grin|shout|grit|hurt> <views>` films it; `t_sheet2.py` makes the two sheets.

Waiting for max: the shape, and eye size a (smaller) or b (larger). Not done: joining it to the new body, skin, hair, a friend's likeness.
