# body.sh <person>: eight whole-body looks in cmp.png
python body.py; timeout 90 powershell -ExecutionPolicy Bypass -File film.ps1 $1 body 2>&1 | grep -i "error:\|SCRIPT"
venv/Scripts/python -c "
from PIL import Image
W=Image.new('RGB',(2880,1800)); [W.paste(Image.open(f'film_body/{i:05d}.jpg'),(720*(i%4),900*(i//4))) for i in range(8)]; W.resize((2400,1500)).save('cmp.png')"
