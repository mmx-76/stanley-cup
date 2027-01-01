# One entry per friend. Measurements come from fit.py; this holds what a person would say about them.
def lin(h): c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]; return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
def tom_lock(a, up, x, h):
    """The same cut as solid locks: big pointed ones on top swept forward and over to one side, smaller ones at the sides and back."""
    if up > 0.30 or (a < 62 and up > 0.10):
        f = max(0, 1 - a / 75); return dict(gap=0.0175, long=0.108 - 0.040 * f * (up < 0.45), wide=0.034, body=0.0135, lift=0.30 + 0.17 * f + 0.12 * (up > 0.7), sweep=(0.80 * min(1, max(0, 1 - x / 0.065)), -0.85, 0), heavy=0.25 * f, mess=0.36, fall=0.28, vary=0.35)
    t = min(1, max(0, h / 0.06)); return dict(gap=0.0135, long=0.034 + 0.026 * t, wide=0.0215, body=0.0065 + 0.004 * t, lift=0.08, heavy=0.5, mess=0.12, fall=0.35, vary=0.30)
def tom_hair(a, up, x, h):
    """Short at the sides and back, longer on top, brushed forward and over to his right with an untidy fringe."""
    if up > 0.28 or (a < 62 and h > -0.01 and up > 0.10):
        front = max(0, 1 - a / 70); return dict(long=0.052 + 0.010 * front, lift=0.42 - 0.20 * front, wide=0.013, layer=0.014, mess=0.50, sweep=(0.12 + 0.34 * x / 0.06, -0.62, 0), heavy=0.45 * front, lanes=(0, 6), fall=0.10)
    t = min(1, max(0, h / 0.06)); return dict(long=0.014 + 0.020 * t, lift=0.16 + 0.15 * t, wide=0.012, layer=0.0025 + 0.006 * t, mess=0.18, lanes=(0, 5), fall=0.05, heavy=0.3)
PEOPLE = dict(
    tom=dict(fit="tomc", anime=dict(skin=lin("f0b795"), iris_top=(0.13, 0.20, 0.20), iris_low=(0.38, 0.50, 0.44), iris_rim=(0.05, 0.08, 0.09), lash_c=lin("24150e"), brow_c=lin("5e3d22"), eye_out=-0.0065, eye_w=0.040, eye_h=0.0245, iris_r=0.0112, lash=0.0036, brow_t=0.0066, brow_w=0.041, jaw=0.22, short=0.18, nose_lift=0.007, nose_h=0.0135, mouth_w=0.034, mouth_lift=0.002, eye_down=0.006), caricature=1.12, gilet=0.004, head_size=1.10, clean=0.85, shape={"torso/torso-vshape-incr": 0.30, "torso/torso-muscle-pectoral-incr": 0.25, "torso/torso-muscle-dorsi-incr": 0.2, "torso/measure-shoulder-dist-incr": 0.0, "arms/*-upperarm-muscle-incr": 0.55, "arms/*-upperarm-shoulder-muscle-incr": 0.35, "arms/*-lowerarm-muscle-incr": 1.0, "hands/*-hand-scale-incr": 0.45, "legs/*-upperleg-muscle-incr": 0.35, "legs/*-lowerleg-muscle-incr": 0.4, "eyes/*-eye-scale-incr": 0.35, "chin/chin-width-incr": 0.35, "mouth/mouth-lowerlip-volume-decr": 0.7, "mouth/mouth-upperlip-volume-decr": 0.5, "neck/neck-scale-horiz-incr": 0.35, "cheek/*-cheek-bones-incr": 0.25},
        body=dict(gender=1.0, age=0.5, muscle=0.80, weight=0.5, height=0.62, proportions=0.8), skin="young_caucasian_male", eyes="grey", brow=lin("5e432c"), browdark=1.0, browshape=dict(thick=0.0088, hairs=1000), iris=(0.46, 0.42, 0.37), iris_in=(0.55, 0.43, 0.31), lips=(0.84, 0.82, 0.90), tired=0.38, tone=(1.0, 0.91, 0.915),
        brows="eyebrow012", hold="rl", hold_size=1.15, rest={}, boots="perfect_tom_body.glb", rosy=1.0, clothes=["male_casualsuit01"], roll=0.50,
        hair=dict(seed=5, crown=(0.02, 0.20), dense=38000, deep=0.011, colour=(lin("6e5034"), lin("c39d6c")), zone=tom_hair, lock=tom_lock, line=[(0, 0.073), (30, 0.069), (48, 0.058), (62, 0.035), (70, -0.006), (80, -0.014), (88, 0.006), (102, 0.010), (112, -0.022), (140, -0.070), (180, -0.082)])))
