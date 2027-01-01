python waist.py; timeout 90 powershell -ExecutionPolicy Bypass -File film.ps1 $1 waist 2>&1 | grep -i "error\|frames"
venv/Scripts/python -c "
from PIL import Image,ImageDraw
import json;S=json.load(open('show/waist.json'))['shots'];n=len(S);c=9;W=Image.new('RGB',(c*300,-(-n//c)*300));d=ImageDraw.Draw(W)
for i,s in enumerate(S): W.paste(Image.open(f'film_waist/{i:05d}.jpg').resize((300,300)),(300*(i%c),300*(i//c))); d.text((300*(i%c)+5,300*(i//c)+5),s['clip']+' %.2f'%s['at'],fill='yellow')
W.save('cmp.png')"
