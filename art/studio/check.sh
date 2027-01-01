# check.sh <person> : stills and the clip at the same time, then sheets
(timeout 60 powershell -ExecutionPolicy Bypass -File film.ps1 $1 stills 2>&1 | grep -i "error\|triang") & (timeout 100 powershell -ExecutionPolicy Bypass -File film.ps1 $1 clip 2>&1 | grep -i "error\|blade\| s$\|frames") & wait
venv/Scripts/python filmsheet.py $(ls film_clip | wc -l); venv/Scripts/python -c "
from PIL import Image
W=Image.new('RGB',(2700,1100)); [W.paste(Image.open(f'film_stills/{i:05d}.jpg'),(900*k,0)) for k,i in enumerate((3,4,5))]; W.save('cmp2.png')"
