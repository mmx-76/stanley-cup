# One entry per friend. Measurements come from fit.py; this holds what a person would say about them.
def lin(h): c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]; return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
def tom_lock(a, up, x, h):
    """The same cut as solid locks: long ones on top swept forward and over to one side, small flat ones at the sides and back."""
    if up > 0.30 or (a < 62 and up > 0.10):
        f = max(0, 1 - a / 75); return dict(gap=0.0125, long=0.082 - 0.030 * f * (up < 0.45), wide=0.021, body=0.0105, lift=0.50 - 0.05 * f, sweep=(0.95 + 0.2 * x / 0.06, -0.80, 0), heavy=0.22 * f, mess=0.34, fall=0.25, vary=0.45)
    t = min(1, max(0, h / 0.06)); return dict(gap=0.0095, long=0.028 + 0.020 * t, wide=0.0125, body=0.0045 + 0.004 * t, lift=0.06, heavy=0.45, mess=0.14, fall=0.35, vary=0.35)
def tom_hair(a, up, x, h):
    """Short at the sides and back, longer on top, brushed forward and over to his right with an untidy fringe."""
    if up > 0.28 or (a < 62 and h > -0.01 and up > 0.10):
        front = max(0, 1 - a / 70); return dict(long=0.052 + 0.010 * front, lift=0.42 - 0.20 * front, wide=0.013, layer=0.014, mess=0.50, sweep=(0.12 + 0.34 * x / 0.06, -0.62, 0), heavy=0.45 * front, lanes=(0, 6), fall=0.10)
    t = min(1, max(0, h / 0.06)); return dict(long=0.014 + 0.020 * t, lift=0.16 + 0.15 * t, wide=0.012, layer=0.0025 + 0.006 * t, mess=0.18, lanes=(0, 5), fall=0.05, heavy=0.3)
PEOPLE = dict(
    tom=dict(fit="tomc", caricature=1.12, gilet=0.022, head_size=1.10, clean=0.85, shape={"torso/torso-vshape-incr": 0.55, "torso/torso-muscle-pectoral-incr": 0.7, "torso/torso-muscle-dorsi-incr": 0.5, "torso/measure-shoulder-dist-incr": 0.12, "arms/*-upperarm-muscle-incr": 0.55, "arms/*-upperarm-shoulder-muscle-incr": 0.6, "arms/*-lowerarm-muscle-incr": 1.0, "hands/*-hand-scale-incr": 0.45, "legs/*-upperleg-muscle-incr": 0.35, "legs/*-lowerleg-muscle-incr": 0.4, "eyes/*-eye-scale-incr": 0.35, "chin/chin-width-incr": 0.35, "cheek/*-cheek-volume-incr": 0.35, "mouth/mouth-lowerlip-volume-decr": 0.7, "mouth/mouth-upperlip-volume-decr": 0.5, "neck/neck-scale-horiz-incr": 0.35, "cheek/*-cheek-bones-incr": 0.25},
        body=dict(gender=1.0, age=0.5, muscle=0.86, weight=0.5, height=0.62, proportions=0.8), skin="young_caucasian_male", eyes="grey", brow=lin("5e432c"), browdark=1.0, browshape=dict(thick=0.0088, hairs=1000), iris=(0.46, 0.42, 0.37), iris_in=(0.55, 0.43, 0.31), lips=(0.84, 0.82, 0.90), tired=0.38, tone=(1.0, 0.91, 0.915),
        brows="eyebrow012", hold="rl", hold_size=1.15, rest={"mouth-corner-puller": 0.34}, boots="perfect_tom_body.glb", rosy=1.0, clothes=["male_casualsuit01"], roll=0.50,
        hair=dict(seed=5, crown=(0.02, 0.20), dense=38000, deep=0.011, colour=(lin("5e4530"), lin("a37f5c")), zone=tom_hair, lock=tom_lock, line=[(0, 0.073), (30, 0.069), (48, 0.058), (62, 0.035), (70, -0.006), (80, -0.014), (88, 0.006), (102, 0.010), (112, -0.022), (140, -0.070), (180, -0.082)])))
