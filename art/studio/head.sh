# build, and look at the head only
[ "$2" = film ] || bash run.sh build.py $1 | grep "Error\|assert\|line \|trouser\|skin pol\|anime\|locks\|gilet t"; bash run.sh anim.py $1 | grep "Error\|line "; timeout 60 powershell -ExecutionPolicy Bypass -File film.ps1 $1 head 2>&1 | grep -i "error\|triang" | cut -c1-200
venv/Scripts/python -c "
from PIL import Image
W=Image.new('RGB',(3200,1800)); [W.paste(Image.open(f'film_head/{i:05d}.jpg'),(800*(i%4),900*(i//4))) for i in range(8)]; W.resize((2400,1350)).save('cmp2.png')"
