from PIL import Image,ImageDraw,ImageFont
import imageio_ffmpeg,subprocess,os
F=lambda s: ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",s); I=lambda p:Image.open(p).convert("RGB")
W=Image.new("RGB",(1900,1060),(24,26,32)); d=ImageDraw.Draw(W)
for i,(t,n) in enumerate((("overhead","Arm raised"),("twist","Hand turned over"),("elbow","Elbow bent"),("squat","Squat"))):
    d.text((110+445*i+215,28),n,font=F(28),fill="white",anchor="mm")
    for j,q in enumerate(("old","new")): W.paste(I(f"t_out/{t}_{q}.png").resize((435,495)) if 0 else I(f"t_out/{t}_{q}.png").resize((495,495)).crop((30,0,465,495)),(110+445*i,55+503*j))
for j,n in enumerate(("Our body now","Scan-trained body")):
    L=Image.new("RGB",(495,100),(24,26,32)); ImageDraw.Draw(L).text((247,50),n,font=F(32),fill="white",anchor="mm"); W.paste(L.rotate(90,expand=True),(4,55+503*j))
W.save("t_out/body_test.jpg",quality=92)
L=Image.new("RGB",(1620,860),(24,26,32)); d=ImageDraw.Draw(L)
for j,n in enumerate(("Our test lighting","Brighter lighting, same model")): d.text((400+810*j+5,28),n,font=F(30),fill="white",anchor="mm"); L.paste(I(f"film_lit{j}/00000.jpg"),(5+810*j,55)); L.paste(I(f"film_lit{j}/00001.jpg").resize((330,330)),(5+810*j,55))
L.save("t_out/light_test.jpg",quality=92)
os.makedirs("t_out/mv",exist_ok=True); n=0
for sp in (1,1,3):
    for t in range(78):
        M=Image.new("RGB",(1920,720),(24,26,32)); d=ImageDraw.Draw(M)
        for i,(q,c) in enumerate((("a","Our body, stock punch"),("b","New body, same stock punch"),("c","New body, punch built from key poses"))): M.paste(I(f"t_out/{q}{t:04d}.png").resize((636,636)),(2+640*i,70)); d.text((320+640*i,36),c,font=F(28),fill="white",anchor="mm")
        if sp>1: d.text((1900,700),"slow motion",font=F(22),fill="white",anchor="rs")
        for _ in range(sp): M.save(f"t_out/mv/{n:05d}.jpg",quality=92); n+=1
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),"-y","-loglevel","error","-framerate","60","-i","t_out/mv/%05d.jpg","-c:v","libx264","-crf","18","-pix_fmt","yuv420p","-movflags","+faststart","t_out/punch_test.mp4"],check=True); print(n)
I("t_out/mv/00022.jpg").save("t_out/p1.jpg")
