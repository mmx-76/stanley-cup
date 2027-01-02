from PIL import Image,ImageDraw,ImageFont
F=lambda s: ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",s); I=lambda p:Image.open(p).convert("RGB"); bg=(24,26,32)
W=Image.new("RGB",(2100,1130),bg); d=ImageDraw.Draw(W)
for j,(k,n) in enumerate((("a","A: smaller eyes"),("b","B: larger eyes"))):
    L=Image.new("RGB",(520,90),bg); ImageDraw.Draw(L).text((260,45),n,font=F(34),fill="white",anchor="mm"); W.paste(L.rotate(90,expand=True),(5,40+545*j))
    for i,v in enumerate(("front","q","side","ref")): W.paste(I(f"t_out/h_{k}_{v}.png").crop((60,10,890,896)).resize((490,523)),(105+497*i,20+545*j))
W.save("t_out/plain_head_eyes.jpg",quality=93)
W=Image.new("RGB",(2000,1290),bg); d=ImageDraw.Draw(W)
for i,(e,n) in enumerate((("calm","Calm"),("smile","Smile"),("grin","Grin"),("shout","Shout"),("grit","Straining"),("hurt","Hurt"))):
    x,y=10+664*(i%3),10+640*(i//3); W.paste(I(f"t_out/h_a{e}_q.png").crop((60,120,890,860)).resize((652,581)),(x,y)); d.text((x+326,y+605),n,font=F(30),fill="white",anchor="mm")
W.save("t_out/plain_head_expressions.jpg",quality=93)
