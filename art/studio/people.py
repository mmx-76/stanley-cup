# One entry per friend. Measurements come from fit.py; this holds what a person would say about them.
def lin(h): c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]; return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
def tom_hair(a, up, x, h):
    """Short at the sides and back, longer on top, brushed forward and over to his right with an untidy fringe."""
    if up > 0.28 or (a < 62 and h > -0.01 and up > 0.10):
        front = max(0, 1 - a / 70); return dict(long=0.054 + 0.016 * front, lift=0.70 - 0.30 * front, wide=0.015, layer=0.016, mess=0.55, sweep=(-0.55, -0.55, 0), heavy=0.55 * front, lanes=(0, 6), fall=0.10)
    t = min(1, max(0, h / 0.06)); return dict(long=0.014 + 0.020 * t, lift=0.16 + 0.15 * t, wide=0.012, layer=0.0025 + 0.006 * t, mess=0.18, lanes=(0, 5), fall=0.05, heavy=0.3)
PEOPLE = dict(
    tom=dict(fit="tomb", body=dict(gender=1.0, age=0.5, muscle=0.72, weight=0.5, height=0.62, proportions=0.8), skin="young_caucasian_male", eyes="grey", brow=lin("8a6844"),
        brows="eyebrow012", hold="rl", hold_size=1.15, rest={"mouth-corner-puller": 0.22}, boots="perfect_tom_body.glb", rosy=0.55, clothes=["male_casualsuit01"], roll=0.50,
        hair=dict(seed=5, crown=(0.02, 0.20), dense=30000, deep=0.011, colour=(lin("6a4a2c"), lin("b48a58")), zone=tom_hair, line=[(0, 0.073), (30, 0.069), (48, 0.058), (62, 0.035), (70, -0.006), (80, -0.014), (88, 0.006), (102, 0.010), (112, -0.016), (140, -0.055), (180, -0.066)])))
