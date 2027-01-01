# The small head of every fighter that stands for a life. Flat shapes with a thick dark line, so they still read at 24 pixels. Writes icons/<id>.svg
import os, re
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); INK = "#17121f"

def p(d, fill, line=3.2): return f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="{line}" stroke-linejoin="round" stroke-linecap="round"/>'
def flat(d, fill): return f'<path d="{d}" fill="{fill}"/>'
def stroke(d, c=INK, w=2.6): return f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
def dot(x, y, r, c, line=0, ry=None): return f'<ellipse cx="{x}" cy="{y}" rx="{r}" ry="{ry or r}" fill="{c}"' + (f' stroke="{INK}" stroke-width="{line}"' if line else "") + "/>"

def ears(skin, x=15.5, y=36): return dot(x, y, 4.2, skin, 3, 5.2) + dot(64 - x, y, 4.2, skin, 3, 5.2)
def face(skin, w=15, chin=56, jaw=10, top=16): return p(f"M{32-w} {top+8}C{32-w} {top-2} {32+w} {top-2} {32+w} {top+8}L{32+w} 40C{32+w} 48 {32+jaw} {chin} 32 {chin}C{32-jaw} {chin} {32-w} 48 {32-w} 40Z", skin)
def eyes(y=36, gap=7, r=2.5, c=INK): return dot(32 - gap, y, r, c, 0, r * 1.25) + dot(32 + gap, y, r, c, 0, r * 1.25)
def brows(c, y=30.5, gap=7.5, tilt=1.2, w=3): return stroke(f"M{32-gap-4} {y+tilt*.3}L{32-gap+3.5} {y+tilt}", c, w) + stroke(f"M{32+gap+4} {y+tilt*.3}L{32+gap-3.5} {y+tilt}", c, w)
def smile(y=46, w=5, c=INK): return stroke(f"M{32-w} {y}Q32 {y+4} {32+w} {y}", c)
def collar(c, d="M12 64C14 55 24 53 32 57C40 53 50 55 52 64Z"): return p(d, c)
def shag(points, c): return p("M" + "L".join(f"{x} {y}" for x, y in points) + "Z", c)

def curls(c, light, ring, r):
    return "".join(dot(x, y, r, c, 3) for x, y in ring) + "".join(dot(x, y, r - 1.2, c) for x, y in ring) + "".join(stroke(f"M{x-2.5} {y-1}q2.5 -3.5 5 0", light, 1.8) for x, y in ring[::2])

def halo(body):
    """The same shapes behind, all pale and a little fatter: an edge that keeps dark hair visible on a dark stage."""
    b = re.sub(r'stroke-width="([\d.]+)"', lambda m: f'stroke-width="{float(m[1]) + 5:.1f}"', body)
    return re.sub(r' (fill|stroke)="#[0-9a-f]+"', r' \1="#f4efe6"', b)

ICONS = {}
def icon(f): ICONS[f.__name__] = f(); return f

@icon
def cal():
    s = "#eab08e"; return collar("#1f8a4c") + ears(s, 12.5) + face(s, 18, 58, 15) + flat("M15 44C16 54 24 57 32 57C40 57 48 54 49 44C46 50 40 48 32 48C24 48 18 50 15 44Z", "#b98468") + dot(20, 42, 3.4, "#e27d6a") + dot(44, 42, 3.4, "#e27d6a") + eyes(36.5, 7.5) + brows("#3a2114") + stroke("M26 50Q32 54 38 50") + shag([(12,32),(10,22),(14,12),(23,6),(34,4),(45,7),(52,14),(54,24),(51,33),(48,24),(43,28),(40,20),(35,27),(31,19),(26,27),(22,20),(17,26)], "#7a4a2a")
@icon
def ajay():
    s = "#9c6646"; return collar("#26242e") + stroke("M22 59Q32 63 42 59", "#d42a30", 3) + ears(s) + face(s, 14.5) + eyes() + brows("#120c0c") + smile() + curls("#241a1c", "#5d4643", [(13,28),(51,28),(12,19),(52,19),(17,11),(47,11),(25,7),(39,7),(32,13),(22,17),(42,17),(32,5)], 6.6)
@icon
def arun():
    s = "#8f5a3a"; return shag([(9,58),(12,48),(6,50),(10,38),(7,34),(10,20),(18,9),(30,4),(44,7),(54,18),(57,34),(54,38),(58,50),(52,48),(55,58),(45,54),(19,54)], "#1c171d") + collar("#24a58a") + face(s, 13.5) + eyes() + brows("#120c0c", tilt=2.6) + smile(47, 4) + shag([(14,36),(13,20),(22,9),(33,7),(45,11),(51,22),(50,37),(45,26),(41,31),(37,20),(32,30),(27,20),(23,31),(19,25)], "#2b242c") + stroke("M22 15L18 24M33 11L32 20M44 16L46 24", "#63545f", 1.8)
@icon
def luc():
    s = "#f0bd9a"; return collar("#d2292e") + stroke("M20 60L44 60", "#20222a", 4) + ears(s) + face(s, 14.5) + eyes() + brows("#8a5c2c") + p("M23 46Q28 42 32 44.5Q36 42 41 46Q36 48.5 32 47Q28 48.5 23 46Z", "#a8713a", 2) + p("M13 36C8 18 18 6 32 9C46 6 56 18 51 36C50 26 42 22 33 11C24 22 14 26 13 36Z", "#c68f45") + stroke("M20 17Q17 22 16 27M44 17Q47 22 48 27", "#eac07c", 2)
@icon
def perfect_tom():
    s = "#f2c3a0"; return collar("#cc2a2c") + stroke("M17 59L47 59M24 55L24 63M40 55L40 63", INK, 2.6) + ears(s) + face(s, 14.5) + eyes() + brows("#b98a3c") + smile(46, 6) + shag([(14,32),(11,20),(17,13),(16,8),(24,9),(27,4),(33,8),(40,4),(42,9),(50,9),(48,15),(54,22),(50,32),(47,23),(40,26),(35,20),(29,26),(23,21),(18,25)], "#f0cf6c")
@icon
def freddy():
    s = "#f0bd9b"; return collar("#2a7de0") + ears(s, 15) + dot(14.5, 42, 1.8, "#f4f4f8", 1.2) + face(s, 13, 59, 8, 13) + eyes(35) + brows("#4a2e1a", 29.5) + p("M26 46Q32 47.5 38 46Q36 52 32 52Q28 52 26 46Z", "#ffffff", 2.2) + shag([(18,28),(16,17),(20,10),(29,6),(39,7),(46,12),(48,20),(46,28),(43,20),(38,21),(34,18),(29,21),(24,19),(21,21)], "#6b442a")
@icon
def alex():
    s = "#efbf9f"; return collar("#c9b3ea") + stroke("M23 59Q32 64 41 59", "#e4e8f0", 3) + ears(s) + face(s, 14.5) + eyes(37, 7.5, 2.1) + "".join(f'<circle cx="{x}" cy="37" r="6.6" fill="#dff2ff" fill-opacity=".35" stroke="#2b3b52" stroke-width="2.8"/>' for x in (24, 40)) + stroke("M30.6 36L33.4 36", "#2b3b52") + stroke("M25.5 47Q32 43.5 38.5 47", "#4a2c1c", 3) + p("M28.5 52L35.5 52L32 58Z", "#4a2c1c", 1.6) + shag([(14,30),(12,20),(17,11),(25,10),(28,5),(36,8),(42,6),(46,12),(52,16),(51,30),(46,22),(40,24),(34,19),(27,25),(20,22)], "#6e4128")
@icon
def ethan():
    s = "#f0bf9f"; return collar("#2b2b33") + p("M26 57L32 64L38 57Z", "#f2f2f2", 2) + ears(s) + face(s, 14.5, 56, 11) + eyes() + brows("#3a2418", 30, 7.5, 2) + smile(47, 5) + p("M14 34C10 22 13 12 22 12C26 4 44 2 50 11C55 17 54 26 50 34C49 26 47 22 42 20C34 22 24 20 20 22C16 25 15 29 14 34Z", "#70452a") + stroke("M22 16Q33 7 46 13M25 18Q36 12 47 18", "#a9744c", 2)
@icon
def dan():
    s = "#eab592"; return p("M6 64C4 46 14 42 20 46L44 46C50 42 60 46 58 64Z", "#565b66") + ears(s, 12.5) + face(s, 17.5, 57, 16, 15) + eyes(36, 7.5) + brows("#33211a", 30, 8, 2.6, 4) + stroke("M25 48L39 48") + stroke("M43 41L47 45", "#b4604e", 2.2) + shag([(14,27),(13,17),(19,9),(27,9),(31,6),(37,9),(44,8),(51,16),(50,27),(46,20),(39,22),(32,19),(25,22),(18,20)], "#4b3022")
@icon
def kieran():
    s = "#f2c7a6"; return p("M8 64C8 50 20 48 32 58C44 48 56 50 56 64Z", "#7c4c30") + ears(s) + face(s, 14) + eyes() + brows("#6e4a2c") + smile(47, 4) + curls("#a9794a", "#d8ac78", [(14,26),(50,26),(14,17),(50,17),(21,11),(43,11),(32,8),(26,17),(38,17)], 6.4)
@icon
def marcus():
    s = "#ecb793"; return p("M14 30L10 60L22 56L42 56L54 60L50 30Z", "#3b2a25") + face(s, 13) + flat("M19.5 43C20 54 26 57.5 32 57.5C38 57.5 44 54 44.5 43C40 47 36 43.5 32 43.5C28 43.5 24 47 19.5 43Z", "#b5632c") + stroke("M28 49.5L36 49.5") + eyes(36.5, 6.5) + brows("#3b2a25", 32, 6.5) + p("M2 27C12 20 52 20 62 27C52 33 12 33 2 27Z", "#2b2a33") + p("M17 24C17 8 22 7 32 7C42 7 47 8 47 24C40 27 24 27 17 24Z", "#2b2a33") + stroke("M18.5 20.5Q32 24 45.5 20.5", "#8b8794", 3)
@icon
def james():
    s = "#f4c9a2"; return p("M12 30L6 52L20 46L46 46L56 50L50 30Z", "#8a5130") + collar("#6a35b8") + face(s, 13) + p("M18 32L46 32L45 41Q38 43 32 38Q26 43 19 41Z", "#1b1822", 2) + dot(26, 36.5, 2.4, "#ffffff") + dot(38, 36.5, 2.4, "#ffffff") + p("M27.5 50L36.5 50L32 59Z", "#6b3d22", 2) + stroke("M28 47Q32 49 36 47") + p("M3 25C14 34 50 34 61 21C58 31 48 36 32 36C16 36 6 33 3 25Z", "#f4cf3a", 2.6) + p("M15 27C14 14 18 4 24 6C30 10 40 2 47 4C50 10 50 20 49 27C40 31 24 31 15 27Z", "#2d3a96") + dot(32, 25, 4, "#f4cf3a", 2)
@icon
def hannah():
    s = "#f6cdb0"; return p("M14 60C8 40 8 8 32 6C56 8 56 40 50 60L40 58L24 58Z", "#e8c05c") + collar("#2a2444") + face(s, 13.5, 55, 8) + eyes(37) + brows("#9c7430") + dot(22, 43, 2.6, "#f0978c") + dot(42, 43, 2.6, "#f0978c") + p("M27 46L37 46Q36 52 32 52Q28 52 27 46Z", "#b53440", 2) + p("M15 40C14 22 22 10 36 12C46 14 50 26 49 40C46 32 42 26 34 15C30 26 20 30 15 40Z", "#f3d276", 2.8)
@icon
def zogggy():
    s = "#f8d4bc"; return stroke("M52 30L61 8", INK, 8) + stroke("M52 30L61 8", "#8a5a30", 4) + stroke("M59 13L61 8", "#f08a2c", 4.5) + p("M12 62C6 42 9 9 32 8C55 9 58 42 52 62L42 56L22 56Z", "#f5ecd2") + collar("#2b48b0") + face(s, 13.5, 55, 8) + eyes(37, 7, 2.5, "#2d5fa8") + brows("#c9b483") + dot(22, 43, 2.6, "#f4a59a") + dot(42, 43, 2.6, "#f4a59a") + smile(46, 5) + p("M14 44C12 24 20 11 32 13C44 11 52 24 50 44C47 30 42 24 32 16C22 24 17 30 14 44Z", "#fffaea", 2.8)
@icon
def amelia():
    s = "#f5cbb0"; return p("M13 60C8 42 8 16 32 14C56 16 56 42 51 60L41 57L23 57Z", "#7d4b30") + collar("#b02f4c") + face(s, 13.5, 55, 8, 18) + eyes(38) + brows("#4f2d1c", 32) + smile(47, 5) + p("M15 42C14 28 22 19 32 21C42 19 50 28 49 42C46 34 40 30 32 24C24 30 18 34 15 42Z", "#93603f", 2.8) + p("M13 23L10 6L20 13L25 3L32 12L39 3L44 13L54 6L51 23Q32 17 13 23Z", "#e5333f")
@icon
def gog():
    s = "#f0c09c"; return collar("#2fa79b") + stroke("M22 60L42 60", "#f0973a", 3.5) + ears(s) + face(s, 15) + eyes(38, 7.5, 2.1) + "".join(f'<rect x="{x}" y="32.5" width="13" height="10.5" rx="4" fill="#ffffff" fill-opacity=".4" stroke="#8a9098" stroke-width="2.6"/>' for x in (17.5, 33.5)) + smile(48, 5) + shag([(13,28),(11,18),(16,10),(24,9),(30,5),(38,9),(46,8),(53,17),(51,28)], "#9a6a3e") + p("M12 23Q32 15 52 23L51 30Q32 22 13 30Z", "#e04a86", 2.6) + dot(44, 12, 8, "#62b6e8", 3) + dot(42, 10, 2.4, "#d4efff")
@icon
def bonk():
    return p("M15 12C15 5 49 5 49 12L50 54C50 62 14 62 14 54Z", "#a8703e") + p("M15 12C15 6 49 6 49 12C49 18 15 18 15 12Z", "#dcb27c", 2.6) + stroke("M26 11.5Q32 9 38 12", "#a8703e", 2) + dot(24, 31, 5.6, "#ffffff", 2.6, 6.4) + dot(40, 31, 5.6, "#ffffff", 2.6, 6.4) + dot(25.5, 32, 2.7, INK) + dot(38.5, 32, 2.7, INK) + stroke("M17 22L28 21M47 22L36 21", "#4c2c16", 3.6) + stroke("M32 34L32 42L29.5 43", "#6f4522", 2.6) + stroke("M21 48Q32 56 43 48")
@icon
def glug():
    return p("M13 14L16 56C16 61 48 61 48 56L51 14Z", "#ee4aa6") + flat("M15 46L49 46L48.2 57C46 60 18 60 15.8 57Z", "#a4abb8") + stroke("M15.4 46L48.6 46", INK, 2.4) + p("M10 12C10 6 54 6 54 12C54 18 10 18 10 12Z", "#d5dae2") + p("M15 12C15 9 49 9 49 12C49 15 15 15 15 12Z", "#ff7ac4", 2) + p("M17 16L17 22Q20 26 23 21L23 18L30 18L30 27Q33 31 36 27L36 18L42 17L42 21Q45 25 47 20L47 15Z", "#ff9ad2", 2) + dot(25, 35, 5, "#ffffff", 2.6, 5.8) + dot(40, 35, 5, "#ffffff", 2.6, 5.8) + dot(26.5, 36, 2.4, INK) + dot(38.8, 36, 2.4, INK) + stroke("M29 43Q32.5 45.5 36 43")
@icon
def foxy():
    return p("M12 30L9 4L26 16Z", "#4a3c3a") + p("M52 30L55 4L38 16Z", "#4a3c3a") + flat("M15 22L13 11L21 17Z", "#e8a8a0") + flat("M49 22L51 11L43 17Z", "#e8a8a0") + p("M10 32C10 16 54 16 54 32C54 42 44 48 38 56Q32 61 26 56C20 48 10 42 10 32Z", "#c98a4e") + flat("M22 20Q32 15 42 20L36 34L28 34Z", "#5a4844") + flat("M13 38C20 40 27 38 29 34L35 34C37 38 44 40 51 38C48 45 42 48 37 55Q32 59 27 55C22 48 16 45 13 38Z", "#fbf3e6") + eyes(33, 10.5, 2.9) + p("M27 47Q32 44 37 47Q36 52 32 53Q28 52 27 47Z", INK, 1)
@icon
def mr_pog():
    return p("M11 32L9 5L27 17Z", "#26252d") + p("M53 32L55 5L37 17Z", "#26252d") + stroke("M9 7L6 1M55 7L58 1", INK, 3.4) + flat("M14 24L13 13L21 18Z", "#8a6a78") + flat("M50 24L51 13L43 18Z", "#8a6a78") + shag([(8,36),(11,24),(20,16),(32,14),(44,16),(53,24),(56,36),(52,39),(54,46),(47,47),(46,54),(39,53),(32,60),(25,53),(18,54),(17,47),(10,46),(12,39)], "#26252d") + dot(22, 34, 6.6, "#ffd83a", 2, 6) + dot(42, 34, 6.6, "#ffd83a", 2, 6) + dot(23, 34, 2, INK, 0, 4.4) + dot(41, 34, 2, INK, 0, 4.4) + flat("M28.5 42L35.5 42L32 46Z", "#f08aa0") + stroke("M32 46L32 48Q28 52 25 48M32 48Q36 52 39 48", "#b9b6c6", 1.8) + stroke("M14 42L2 40M14 45L3 48M50 42L62 40M50 45L61 48", "#e9e7f2", 1.8)

if __name__ == "__main__":
    os.makedirs(os.path.join(ROOT, "icons"), exist_ok=True)
    for k, body in ICONS.items(): open(os.path.join(ROOT, "icons", k + ".svg"), "w", newline="\n").write(f'<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="-4 -3 72 72">{halo(body)}{body}</svg>\n')
    print(len(ICONS), "icons")
