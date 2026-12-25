# shapes.py: crisp made things (fences, houses, bicycles...) next to the clay ones in clay.py.
from clay import *
def fixw(V,N,F):
    a,b,c=V[F[:,0]],V[F[:,1]],V[F[:,2]]; cr=np.cross(b-a,c-a); fl=(cr*N[F].mean(1)).sum(-1)<0; F=F.copy(); F[fl]=F[fl][:,::-1]; return F[L(cr)>1e-12]
def tone(c,seed=1,amt=.16,foot=0.,scale=2.3):   # hand-painted: a little lighter on top, darker underneath and here and there
    c=H(c) if isinstance(c,str) else np.array(c)
    def f(v,N):
        k=1+amt*(noise(v,scale,seed)-.5)*1.3+.10*N[:,1]; x=np.clip(np.tile(c,(len(v),1))*k[:,None],0,1)
        x=x+(np.array((1,.93,.78))-x)*(np.clip(N[:,1],0,1)*.10)[:,None]+(np.array((.22,.18,.38))-x)*(np.clip(-N[:,1],0,1)*.22)[:,None]
        return mix(x,x*.62,smooth(foot,0,v[:,1])) if foot>0 else x
    return f
def aspaint(col,seed=1): return tone(col,seed) if isinstance(col,(str,np.ndarray,tuple)) else col
def rot(ax,deg):
    a=np.radians(deg); c,s=np.cos(a),np.sin(a); return np.array({'x':((1,0,0),(0,c,-s),(0,s,c)),'y':((c,0,s),(0,1,0),(-s,0,c)),'z':((c,-s,0),(s,c,0),(0,0,1))}[ax],float)
def xf(m,R=None,t=(0,0,0),s=1.):
    v,N,c,f=m; s=np.ones(3)*np.array(s); v=v*s; N=N/s; N/=np.maximum(L(N)[:,None],1e-9)
    if R is not None: v=v@R.T; N=N@R.T
    return v+np.array(t),N,c,fixw(v,N,f)
def rbox(c,h,r,col,R=None,sub=0):   # a box with soft edges
    h=np.array(h,float); r=min(r,h.min()*.98); V=[];N=[];F=[];n=0
    for ax in range(3):
        u,w=(ax+1)%3,(ax+2)%3
        gu=np.unique(np.concatenate([[-h[u],-(h[u]-r)],np.linspace(-(h[u]-r),h[u]-r,sub+2),[h[u]-r,h[u]]])); gw=np.unique(np.concatenate([[-h[w],-(h[w]-r)],np.linspace(-(h[w]-r),h[w]-r,sub+2),[h[w]-r,h[w]]]))
        for s in(-1,1):
            q=np.zeros((len(gu),len(gw),3)); q[...,ax]=s*h[ax]; q[...,u]=gu[:,None]; q[...,w]=gw[None]; q=q.reshape(-1,3); i=np.clip(q,-(h-r),h-r); d=q-i; d/=np.maximum(L(d)[:,None],1e-9); V.append(i+d*r); N.append(d)
            a=np.arange(len(gu)*len(gw)).reshape(len(gu),len(gw))+n; F+=[np.stack([a[:-1,:-1],a[1:,:-1],a[:-1,1:]],-1).reshape(-1,3),np.stack([a[1:,:-1],a[1:,1:],a[:-1,1:]],-1).reshape(-1,3)]; n+=len(q)
    V,N,F=np.concatenate(V),np.concatenate(N),np.concatenate(F)
    if R is not None: V=V@R.T; N=N@R.T
    V=V+np.array(c,float); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def slab(c,h,col,R=None,soft=.35):   # the plainest box (24 corners), for roof tiles and slats
    h=np.array(h,float); V=[];N=[];F=[]
    for ax in range(3):
        u,w=(ax+1)%3,(ax+2)%3
        for s in(-1,1):
            n=len(V)
            for a,b in((-1,-1),(1,-1),(1,1),(-1,1)):
                q=np.zeros(3); q[ax]=s; q[u]=a; q[w]=b; m=q*soft; m[ax]=s; V.append(q*h); N.append(m/np.linalg.norm(m))
            F+=[(n,n+1,n+2),(n,n+2,n+3)]
    V,N,F=np.array(V),np.array(N),np.array(F)
    if R is not None: V=V@R.T; N=N@R.T
    V=V+np.array(c,float); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def lathe(prof,col,sides=16,R=None,t=(0,0,0),wob=None):   # spin a profile of (radius, height); repeat a point for a sharp edge
    P=np.array(prof,float); groups=[[0]]; turn=-1. if ((P[1:,0]+P[:-1,0])*(P[1:,1]-P[:-1,1])).sum()<-1e-6 else 1.   # (written from the top down? then turn it right side out)
    for i in range(1,len(P)):
        if np.allclose(P[i],P[i-1]): groups.append([i])
        else: groups[-1].append(i)
    V=[];N=[];F=[];n=0; A=2*np.pi*np.arange(sides)/sides
    for g in groups:
        if len(g)<2: continue
        q=P[g]; seg=q[1:]-q[:-1]; sn=np.stack([seg[:,1],-seg[:,0]],-1); sn/=np.maximum(np.linalg.norm(sn,axis=1)[:,None],1e-9); pn=np.concatenate([sn[:1],(sn[1:]+sn[:-1]),sn[-1:]]); pn/=np.maximum(np.linalg.norm(pn,axis=1)[:,None],1e-9)
        pn=pn*turn
        for (r,y),(nr,ny) in zip(q,pn): V.append(np.stack([np.cos(A)*r,np.full(sides,y),np.sin(A)*r],-1)); N.append(np.stack([np.cos(A)*nr,np.full(sides,ny),np.sin(A)*nr],-1))
        k=len(g); a=np.arange(k*sides).reshape(k,sides)+n; b=np.roll(a,-1,1); F+=[np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]; n+=k*sides
    V,N,F=np.concatenate(V),np.concatenate(N),np.concatenate(F)
    if wob is not None: V=wob(V)
    if R is not None: V=V@R.T; N=N@R.T
    V=V+np.array(t,float); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def soft(prof,n=4):   # a lathe profile with its bends rounded (a repeated point stays sharp)
    P=[np.array(p,float) for p in prof]; runs=[[P[0]]]
    for p in P[1:]:
        if np.allclose(p,runs[-1][-1]): runs.append([p])
        else: runs[-1].append(p)
    o=[]
    for g in runs:
        E=[2*g[0]-g[1]]+g+[2*g[-1]-g[-2]] if len(g)>1 else g
        for i in range(len(g)-1):
            a,b,c,d=E[i:i+4]
            for t in np.arange(n)/n: o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
        o.append(g[-1])
    return [(max(x,0.),y) for x,y in o]
def disc(prof_r,y,col,sides=16,up=1,R=None,t=(0,0,0)): return lathe([(0,y),(prof_r,y)] if up<0 else [(prof_r,y),(0,y)],col,sides,R,t)
def ring(R0,r,col,sides=32,k=8,R=None,t=(0,0,0)):   # a doughnut lying flat
    a=np.linspace(0,2*np.pi,k+1); return lathe([(R0+r*np.cos(x),r*np.sin(x)) for x in a],col,sides,R,t)
def tubes(pts,rad,sides=6):   # a pipe that doesn't twist
    pts=np.array(pts,float); n=len(pts); rad=np.ones(n)*np.array(rad); T=np.gradient(pts,axis=0); T/=np.maximum(L(T)[:,None],1e-9); X=np.cross(T[0],(0,1,0)) if abs(T[0][1])<.9 else np.cross(T[0],(1,0,0)); X/=np.linalg.norm(X); V=[];N=[]; A=2*np.pi*np.arange(sides)/sides
    for i in range(n):
        X=X-T[i]*(X@T[i]); X/=np.linalg.norm(X); Y=np.cross(T[i],X); d=np.cos(A)[:,None]*X+np.sin(A)[:,None]*Y; V.append(pts[i]+d*rad[i]); N.append(d)
    a=np.arange(n*sides).reshape(n,sides); b=np.roll(a,-1,1); F=[np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]; k=n*sides
    for e,q in((0,-1),(n-1,1)): V.append(pts[e][None]+T[e]*q*rad[e]*.3); N.append((T[e]*q)[None]); F.append(np.stack([a[e],b[e],np.full(sides,k)],-1)); k+=1
    V,N,F=np.concatenate(V),np.concatenate(N),np.concatenate(F); return V,N,fixw(V,N,F)
def pipe(pts,r,col,sides=6): V,N,F=tubes(pts,r,sides); return V,N,np.clip(aspaint(col)(V,N),0,1),F
def bend(pts,r,col,sides=8,n=5):   # a pipe that goes round its corners instead of being snapped at them
    P=np.array(pts,float); m=len(P); r=np.ones(m)*np.array(r,float); E=np.concatenate([[2*P[0]-P[1]],P,[2*P[-1]-P[-2]]]); o=[]; R=[]
    for i in range(m-1):
        a,b,c,d=E[i:i+4]
        for t in np.arange(n)/n: o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)); R.append(r[i]*(1-t)+r[i+1]*t)
    return pipe(o+[P[-1]],R+[r[-1]],col,sides)
def rod(a,b,r,col,sides=6,r2=None): return pipe([a,b],[r,r if r2 is None else r2],col,sides)
def poly(quads,col):   # flat faces: lists of corner points
    V=[];N=[];F=[]
    for q in quads:
        q=np.array(q,float); nn=np.cross(q[1]-q[0],q[2]-q[0]); nn/=np.linalg.norm(nn); n=len(V); V+=list(q); N+=[nn]*len(q); F+=[(n,n+i,n+i+1) for i in range(1,len(q)-1)]
    V,N,F=np.array(V),np.array(N),np.array(F); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def weld(V,F,col,flip=None):   # smooth directions from the faces themselves, and everything facing outward
    a,b,c=V[F[:,0]],V[F[:,1]],V[F[:,2]]; n=np.cross(b-a,c-a)
    if (a*np.cross(b,c)).sum()<0: F=F[:,::-1]; n=-n
    N=np.zeros_like(V)
    for i in range(3): np.add.at(N,F[:,i],n)
    N/=np.maximum(L(N)[:,None],1e-12); return V,N,np.clip(aspaint(col)(V,N),0,1),F[L(n)>1e-12]
def rounded(P,r,k=5,m=2):   # a closed outline with its corners rounded off
    P=np.array(P,float); n=len(P); r=np.ones(n)*np.array(r,float); o=[]
    for i in range(n):
        a,b,c=P[i-1],P[i],P[(i+1)%n]; la,lc=np.linalg.norm(a-b),np.linalg.norm(c-b); d=min(r[i],la*.45,lc*.45); p,q=b+(a-b)/la*d,b+(c-b)/lc*d
        for t in np.linspace(0,1,k): o.append(p*(1-t)**2+2*b*t*(1-t)+q*t*t)
        e=min(r[(i+1)%n],lc*.45,np.linalg.norm(P[(i+2)%n]-c)*.45); z=c+(b-c)/lc*e
        for t in np.arange(1,m+1)/(m+1): o.append(q*(1-t)+z*t)
    return np.array(o)
def starline(R,inner,tip=.1,notch=.35,k=5,m=2):   # (wide notches: a pinched one would let the ink line through)
    a=np.pi*np.arange(10)/5; e=np.arange(10)%2==0; q=np.where(e,R,R*inner); return rounded(np.stack([np.sin(a)*q,np.cos(a)*q],-1),np.where(e,tip*R,notch*R),k,m)
def dense(O,d): O=np.array(O); return np.concatenate([p+(q-p)*np.arange(n)[:,None]/n for p,q in zip(O,np.roll(O,-1,0)) for n in[max(1,int(np.ceil(np.linalg.norm(q-p)/d)))]])   # no long gaps in an outline
def bent(V,N,warp):   # push a flat shape to the height warp(x,y), and turn its directions along
    if warp is None: return V,N
    x,y=V[:,0],V[:,1]; h=1e-4; gx,gy=(warp(x+h,y)-warp(x-h,y))/(2*h),(warp(x,y+h)-warp(x,y-h))/(2*h); V=V.copy(); V[:,2]+=warp(x,y); N=np.stack([N[:,0]-gx*N[:,2],N[:,1]-gy*N[:,2],N[:,2]],-1); return V,N/np.maximum(L(N)[:,None],1e-9)
def cushion(O,prof,col,warp=None):   # an outline filled in like a cushion. prof: (how far out, height, how far the surface has turned toward the edge: 0 to 90; None = work it out)
    n=len(O); T=np.roll(O,-1,0)-np.roll(O,1,0); nr=np.stack([T[:,1],-T[:,0]],-1); nr/=np.maximum(np.linalg.norm(nr,axis=1)[:,None],1e-9); nr*=np.sign((O*nr).sum()); ap=np.maximum((O*nr).sum(1),1e-3)
    s=np.array([p[0] for p in prof]); z=np.array([p[1] for p in prof]); g=-np.gradient(z,s); V=[(0,0,z[0])]; N=[(0,0,1.)]; rows=[]
    for i in range(1,len(prof)):
        t=np.arctan(g[i]/ap) if prof[i][2] is None else np.full(n,np.radians(prof[i][2])); rows.append((np.c_[O*s[i],np.full(n,z[i])],np.c_[nr*np.sin(t)[:,None],np.cos(t)]))
    f=np.array((1,1,-1)); rows+=[(a*f,b*f) for a,b in rows[-2::-1]]; V=np.concatenate([[(0,0,z[0])]]+[r[0] for r in rows]+[[(0,0,-z[0])]]); N=np.concatenate([[(0,0,1.)]]+[r[1] for r in rows]+[[(0,0,-1.)]])
    k=len(rows); a=1+np.arange(k*n).reshape(k,n); b=np.roll(a,-1,1); F=np.concatenate([np.stack([np.zeros(n,int),a[0],b[0]],-1),np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3),np.stack([np.full(n,len(V)-1),b[-1],a[-1]],-1)])
    if weld(V,F,'ffffff')[3][0].tolist()!=F[0].tolist(): F=F[:,::-1]
    V,N=bent(V,N,warp); return V,N,np.clip(aspaint(col)(V,N),0,1),F
def stripe(P,w,z,col,warp=None,closed=False,side=1):   # a painted line lying on a cushion (no thickness, so no ink of its own)
    P=np.array(P,float); w=np.ones(len(P))*np.array(w,float); T=np.roll(P,-1,0)-np.roll(P,1,0) if closed else np.gradient(P,axis=0); T/=np.maximum(np.linalg.norm(T,axis=1)[:,None],1e-9); q=np.stack([-T[:,1],T[:,0]],-1)*w[:,None]; n=len(P)
    V=np.c_[np.concatenate([P+q,P-q]),np.full(2*n,z*side)]; N=np.tile((0.,0,side),(2*n,1)); i=np.arange(n if closed else n-1); k=(i+1)%n; F=np.concatenate([np.stack([i,k,i+n],-1),np.stack([k,k+n,i+n],-1)]); V,N=bent(V,N,warp); return V,N,base(V,col),fixw(V,N,F)
def patch(O,z,col,warp=None,side=1,rings=3):   # a painted shape lying on a cushion
    n=len(O); V=np.concatenate([[(0,0,z*side)]]+[np.c_[O*(i+1)/rings,np.full(n,z*side)] for i in range(rings)]); N=np.tile((0.,0,side),(len(V),1)); a=1+np.arange(rings*n).reshape(rings,n); b=np.roll(a,-1,1)
    F=np.concatenate([np.stack([np.zeros(n,int),a[0],b[0]],-1),np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]); V,N=bent(V,N,warp); return V,N,base(V,col),fixw(V,N,F)
def brim(A,r0,r1,y,th,col,closed=False,k=5):   # the peak or brim of a hat: r0 to r1 around the angles A (0 = front), as high as y(x,z)
    rows=[]
    for a in A:
        i,o=r0,max(r1(a),r0+th*1.2); s=np.linspace(0,1,k); u=[i+(o-th-i)*t for t in s]; e=np.linspace(np.pi/2,-np.pi/2,7)[1:-1]; q=[(x,th) for x in u]+[(o-th+th*np.cos(t),th*np.sin(t)) for t in e]+[(x,-th) for x in u[::-1]]
        rows.append([(np.sin(a)*x,y(np.sin(a)*x,np.cos(a)*x)+h,np.cos(a)*x) for x,h in q])
    V=np.array(rows); m,n=V.shape[:2]; g=np.arange(m*n).reshape(m,n); g2=np.roll(g,-1,0) if closed else g[1:]; g=g if closed else g[:-1]; b,b2=np.roll(g,-1,1),np.roll(g2,-1,1)
    return weld(V.reshape(-1,3),np.concatenate([np.stack([g,g2,b],-1).reshape(-1,3),np.stack([g2,b2,b],-1).reshape(-1,3)]),col)
def circle(r,n=16,ry=None): a=2*np.pi*np.arange(n)/n; return np.stack([np.sin(a)*r,np.cos(a)*(ry or r)],-1)
def decal(c,r,D,O,col,lift=.0015,rings=3):   # a crisp painted shape (pupil, spot, highlight) laid on a ball or egg: c, r = the egg, D = where on it
    r=np.array(r)*np.ones(3); D=np.array(D,float); D/=np.linalg.norm(D); up=(0,1,0) if abs(D[1])<.95 else (0,0,1); X=np.cross(up,D); X/=np.linalg.norm(X); Y=np.cross(D,X); n=len(O); P=np.concatenate([[(0,0)]]+[O*(i+1)/rings for i in range(rings)])
    q=D+P[:,:1]*X+P[:,1:]*Y; q/=L(q)[:,None]; N=q/r; N/=L(N)[:,None]; V=np.array(c,float)+q*r+N*lift; a=1+np.arange(rings*n).reshape(rings,n); b=np.roll(a,-1,1)
    F=np.concatenate([np.stack([np.zeros(n,int),a[0],b[0]],-1),np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]); return V,N,np.clip(aspaint(col)(V,N) if not isinstance(col,str) else base(V,col),0,1),fixw(V,N,F)
def eyeball(pos,r,D,white,marks):   # an eye with everything painted on it, back to front. marks: (outline or angle, colour, (sideways, up))
    r=np.array(r)*np.ones(3); D=np.array(D,float); D/=np.linalg.norm(D); X=np.cross((0,1,0),D); X/=np.linalg.norm(X); Y=np.cross(D,X); o=[orb(pos,r,(lambda v,N:base(v,white)),28,18)]
    for i,(O,c,(x,y)) in enumerate(marks):
        O=circle(np.tan(O),14 if O<.25 else 24) if np.isscalar(O) else O; o.append(decal(pos,r,(D+X*x+Y*y)*r,O,c,r.min()*.022*(i+1),max(2,int(np.ceil(np.abs(O).max()*4)))))
    return merge(o)
class Masker:   # remembers which bits can be recoloured (colour is stored with a marker)
    def __init__(s): s.keys=[]
    def __call__(s,m): s.keys.append(np.round(m[0],5)); return m
    def fn(s):
        K=set(map(tuple,np.concatenate(s.keys))); return lambda v,c: np.array([tuple(q) in K for q in np.round(v,5)])*1.
