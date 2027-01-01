# moves.sh <person>: every move from two sides in m_<person>.png
python moves.py $1; timeout 90 powershell -ExecutionPolicy Bypass -File film.ps1 $1 moves 2>&1 | grep -i "SCRIPT ERR\|ERROR load"
venv/Scripts/python -c "
from PIL import Image,ImageDraw
import json,sys;S=json.load(open('show/moves.json'))['shots'];n=len(S);c=9;W=Image.new('RGB',(c*240,-(-n//c)*240));d=ImageDraw.Draw(W)
for i,s in enumerate(S): W.paste(Image.open(f'film_moves/{i:05d}.jpg').resize((240,240)),(240*(i%c),240*(i//c))); d.text((240*(i%c)+5,240*(i//c)+5),s['clip']+' %.2f'%s['at'],fill='yellow')
W.save('m_$1.png')"
