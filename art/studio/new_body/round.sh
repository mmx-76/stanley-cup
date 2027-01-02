# round.sh: film the looks and the key poses, one check sheet each
python plans.py; bash new.sh ajay look; bash new.sh ajay keys; venv/Scripts/python see_n.py; venv/Scripts/python - <<'P'
import glob; from PIL import Image
f=sorted(glob.glob("film_keys/*.jpg")); W=Image.new("RGB",(6*400,1200)); [W.paste(Image.open(p).crop((60,60,560,560)).resize((400,400)),(400*(i%6),400*(i//6))) for i,p in enumerate(f)]; W.save("see2.png")
P
