# trio.sh <people>: build each, film heads and bodies, one check sheet each (c_<person>.png)
for w in "$@"; do bash head.sh $w | grep -i "File\|script failed\|showing\|trouser"; bash body.sh $w >/dev/null
venv/Scripts/python - $w <<'P'
import sys
from PIL import Image
w=sys.argv[1]; a=Image.open('cmp.png');b=Image.open('cmp2.png');W=Image.new('RGB',(2000,1700));W.paste(a.resize((2000,1250)),(0,0))
for i,(c,r) in enumerate(((0,0),(1,0),(2,0),(0,1),(3,1))): W.paste(b.crop((600*c+90,675*r+150,600*c+530,675*r+675)).resize((377,450)),(400*i,1250))
W.save(f'c_{w}.png')
P
done
