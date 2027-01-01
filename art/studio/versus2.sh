# also a closer look, with a grid
venv/Scripts/python - <<'P'
from PIL import Image,ImageDraw
W=Image.open('cmp.png');a=W.crop((300,380,900,980)).resize((1200,1200),3);b=W.crop((1500,380,2100,980)).resize((1200,1200),3)
O=Image.new('RGB',(2400,1200));O.paste(a,(0,0));O.paste(b,(1200,0));O.save('cmp2.png')
P
