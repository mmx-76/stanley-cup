# look.sh <people>: film heads and bodies of finished fighters, one check sheet each (c_<person>.png)
for w in "$@"; do bash head.sh $w film >/dev/null; bash body.sh $w >/dev/null
venv/Scripts/python - $w <<'P'
import sys
from PIL import Image
w=sys.argv[1]; W=Image.new('RGB',(2000,1900))
for i in range(8): a=Image.open(f'film_head/{i:05d}.jpg').crop((130,190,670,834)); W.paste(a.resize((500,596)),(500*(i%4),596*(i//4)))
for i in range(8): W.paste(Image.open(f'film_body/{i:05d}.jpg').crop((135,30,585,870)).resize((250,467)),(250*i,1300))
W.save(f'c_{w}.png')
P
done
