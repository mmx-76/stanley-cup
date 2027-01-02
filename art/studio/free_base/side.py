import imageio_ffmpeg,subprocess; from PIL import Image,ImageDraw,ImageFont
F=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",30); w=Image.new("RGBA",(1600,56),(0,0,0,0)); d=ImageDraw.Draw(w)
for x,t in((400,"The free character, untouched"),(1200,"Tom, made from it")): d.text((x,30),t,font=F,fill="white",anchor="mm",stroke_width=3,stroke_fill=(20,24,32))
w.save("q/label.png")
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-y','-loglevel','error','-framerate','60','-i','film_qfilm/%05d.jpg','-framerate','60','-i','film_qfilm_t/%05d.jpg','-i','q/label.png','-filter_complex','[0][1]hstack[a];[a][2]overlay=0:4','-c:v','libx264','-crf','20','-pix_fmt','yuv420p','-movflags','+faststart','t_out/tom_free_base.mp4'],check=True,creationflags=0x08000000)
S=Image.new("RGB",(1600,1440))
for j,n in enumerate((95,200)):
    for i,q in enumerate(("film_qfilm","film_qfilm_t")): S.paste(Image.open(f"{q}/{n:05d}.jpg"),(800*i,720*j))
S.paste(w,(0,4),w); S.save("t_out/tom_free_base.jpg",quality=93)
f=[60,150,234,243,310,330,395,420,490,505,590,640,700,760,820,900,960,1010]; C=Image.new("RGB",(6*400,3*360))
for i,n in enumerate(f): C.paste(Image.open(f"film_qfilm_t/{n:05d}.jpg").resize((400,360)),(400*(i%6),360*(i//6)))
C.save("see.png")
