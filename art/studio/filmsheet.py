import sys
from PIL import Image
n=int(sys.argv[1]);c=8;r=5;W=Image.new('RGB',(c*330,r*330))
for i in range(c*r): W.paste(Image.open(f'film_clip/{int((i+.5)*n/(c*r)):05d}.jpg').resize((330,330)),(330*(i%c),330*(i//c)))
W.save('cmp.png')
