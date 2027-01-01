# versus.sh <person>: photo beside model, same camera
bash run.sh versus.py $1 "$(cygpath -m $PWD)/vs_$1.png" | grep "Error\|differs\|Line\|line"
venv/Scripts/python -c "
import sys
from PIL import Image
a=Image.open('photos/$1.jpg').convert('RGB').crop((420,700,1220,1500)).resize((1200,1200));b=Image.open('vs_$1.png').convert('RGB').resize((1200,1200));W=Image.new('RGB',(2400,1200));W.paste(a,(0,0));W.paste(b,(1200,0));W.save('cmp.png')"
