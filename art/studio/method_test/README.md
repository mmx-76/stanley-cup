# Testing the method, not the look (2 January 2027)

max asked for the approach to change, not only the result. These are throwaway tests; no fighter uses them yet.

What the old route skips: 53 bones with no twist or helper bones, no corrections to the body's shape when it bends, six face
shapes, and stock library moves shared by everyone.

1. Bending: our MakeHuman body against MHR (Meta's Momentum Human Rig, Apache-2.0, 127 joints, learned pose corrections).
   Hand turned 130 degrees: our wrist keeps 33% of its cross-section, MHR about 100%. Our shoulder folds into a flap when the arm is raised.
2. Movement: exaggerating the stock punch by formula threw the arm across the face. Six key poses with set timing
   (`pose.py`: wind-up, hang, three-frame strike, hold, sink in, return) gave a clear outline and weight.
3. Lighting: `"light": true` in a film plan uses a bright stage. It makes the same model cleaner; it does not fix face or movement.

Not tested: a likeness on the new body, clothes on it, its corrections inside Godot, video capture (SAM 3D Body needs an account
for its download; GVHMR's licence rules out entertainment animation).

Run from the lab: make `mhr/venv` (torch, mhr, scipy), `mhr-download-assets --lod 1` in `mhr/`, put `fit.py` and `pose.py` in `mhr/`, then
`run.sh t_old.py`, `mhr/fit.py`, `mhr/pose.py`, `run.sh t_show.py stills`, `run.sh t_show.py film`, film plans `lit0` and `lit1` for ajay, `t_sheet.py`.
