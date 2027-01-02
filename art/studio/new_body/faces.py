# what makes each friend's head theirs: changes to the shared head (head.py), eyes, brows and colours
import numpy as np
def ajay_layer(a,up,x,h,n):
    """Round curls that stay close: a dark layer underneath, then two layers of short sheets that roll up."""
    off=(.0050,.0120,.0200)[n]; low=1-min(1,max(0,h/.05)); top=max(0,up-.35)/.65
    if n==0: return dict(gap=.0125,long=.036,wide=.040,off=off,lift=.06,heavy=.2,mess=.4,fall=.3,shade=.60)
    if n==2 and h<.012: return None
    return dict(gap=(0,.0175,.0205)[n],long=(0,.064,.066)[n]*(1-.30*low)*(1-.12*top),wide=(0,.034,.038)[n],off=off*(1-.45*low),lift=(0,.8,.85)[n]*(1-.5*low)*(1-.45*top),curl=(0,5.0,5.9)[n],hug=.009,mess=.8,sweep=(2.5*x,-.25,-.2),cup=.30,shade=(0,.86,1.10)[n])
def lin(h): c=np.array([int(h[i:i+2],16)/255 for i in(0,2,4)]); return tuple(np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4))
LOOK=dict(ajay=dict(hair=dict(layer=ajay_layer),size=.268,z=1.712,head=dict(neck=.180,tip=((0,.384,-.205),.024),jaw=((.172,-.06,-.20),.110),chin=((0,.222,-.430),.070)),
    eyes=dict(w=.066,h=.058,iris=.045,tall=1.42,lash=.015,browthick=1.45),
    skin=lin("a06c49"),lip=lin("8a4a3c"),blush=lin("a85a40"),iris=lin("3a2013"),brow=lin("17100e"),lash=lin("120c0a")))
