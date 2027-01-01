# build and a quick look, no clip
bash run.sh build.py $1 | grep "Error\|line \|locks"; bash run.sh anim.py $1 | grep "Error\|line \|size\|after *[1-9]"; timeout 60 powershell -ExecutionPolicy Bypass -File film.ps1 $1 stills 2>&1 | grep -i "error\|triang"
venv/Scripts/python -c "
from PIL import Image
W=Image.new('RGB',(2700,2200)); [W.paste(Image.open(f'film_stills/{i:05d}.jpg'),(900*(i%3),1100*(i//3))) for i in range(6)]; W.save('cmp2.png')"
