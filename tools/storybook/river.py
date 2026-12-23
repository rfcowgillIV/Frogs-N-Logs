# Chapter 2, River Run: a lighter log to ride on, and drifting ice.
from clay import *
def ang(p,ax=(1,2)): return np.arctan2(p[...,ax[1]],p[...,ax[0]])
def rlog(p):
    a=ang(p); r=np.hypot(p[...,1],p[...,2]); g=np.sin(a*9+1.6*noise(p*np.array((.5,1,1)),1.4,3)); R=.46+.030*g+.045*(noise(p*np.array((.7,1,1)),1.1,5)-.5)
    d=np.maximum(r-R,np.abs(p[...,0])-2.35+.05*noise(p,3,2)); d=su(d,cap(p,(.95,.2,.1),(1.22,.78,.22),.13,.10),.08); return su(d,cap(p,(-1.3,.1,-.2),(-1.5,.42,-.62),.12,.08),.08)
def rlogc(v,N):
    a=ang(v); r=np.hypot(v[:,1],v[:,2]); g=np.sin(a*9+1.6*noise(v*np.array((.5,1,1)),1.4,3)); c=mix(base(v,'9a6a3e'),H('5f3b20'),smooth(.1,-.7,g)*.85); c=mix(c,H('c79a63'),smooth(.55,1,g)*.55)
    end=smooth(2.22,2.30,np.abs(v[:,0]))*(np.abs(N[:,0])>.6); ring=.5+.5*np.sin(r*34+1.5*noise(v,3,1)); c=mix(c,mix(base(v,'e8c48c'),H('b98850'),ring*.7),end)
    m=smooth(.50,.62,noise(v,1.7,8)*.7+noise(v,4.3,2)*.3)*smooth(-.1,.5,N[:,1])*(1-end); return mix(c,mix(base(v,'6f9c34'),H('a9cc55'),noise(v,7,4)),m)
save('RiverLog',[('Log',(0,0,0),mesh(rlog,(-2.5,-.62,-.80),(2.5,.92,.62),(.115,.068,.068),rlogc))])
def floe(p):
    a=np.arctan2(p[...,2],p[...,0]); r=np.hypot(p[...,0],p[...,2]); R=1.22+.10*np.sin(a*3+.6)+.07*np.sin(a*5+2)+.05*np.sin(a*8); y=p[...,1]; d=np.maximum((r-R-.12*smooth(.1,-.2,y))*.8,np.abs(y+.02)-.17+.05*smooth(R-.35,R,r)); return d-.03*(noise(p,3.2,4)-.5)
def floec(v,N):
    c=mix(base(v,'8fc8e4'),H('d6ecf6'),smooth(.35,.9,N[:,1]+.25*noise(v,3,6))); c=mix(c,H('5fa8d2'),smooth(.25,-.5,N[:,1])*.8); cr=np.abs(noise(v*np.array((1,.2,1)),1.9,9)-.5); return mix(c,H('6db8dc'),smooth(.035,.0,cr)*(N[:,1]>.5)*.8)
save('IceFloe',[('Ice',(0,0,0),mesh(floe,(-1.5,-.26,-1.5),(1.5,.24,1.5),(.075,.05,.075),floec))])
def heap(p): return np.maximum(su(su(ell(p,(0,-.04,0),(.86,.30,.80)),ell(p,(.35,.02,.30),(.45,.22,.42)),.12),ell(p,(-.42,.0,-.22),(.44,.26,.42)),.12)-.05*(noise(p,2.6,5)-.5),-p[...,1]-.06)
def heapc(v,N): c=mix(base(v,'a9c4e2'),H('e4eef8'),smooth(.15,.9,N[:,1]+.2*noise(v,4,2))); return mix(c,H('c9d2c4'),smooth(.10,.0,v[:,1])*.6)
save('SnowHeap',[('Snow',(0,0,0),mesh(heap,(-1.05,-.08,-.95),(1.05,.36,.95),(.085,.055,.085),heapc))])
