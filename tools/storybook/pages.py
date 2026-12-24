# The pictures on the turning pages and in the scrapbook: views of the real places, given a painted look and a ragged watercolour edge.
import cv2, numpy as np, sys
src,out=sys.argv[1],sys.argv[2]
def fb(h,w,s,seed):
    r=np.random.RandomState(seed); return cv2.resize(r.rand(max(2,h//s),max(2,w//s)).astype(np.float32),(w,h),interpolation=cv2.INTER_CUBIC)
for n in ([int(a) for a in sys.argv[3:]] or range(1,16)):
    im=cv2.imread(f'{src}/P{n:02d}.png')
    if im is None: print('missing',n); continue
    x=im.astype(np.float32)/255; x=np.clip((x-.03)*1.20,0,1)**.86; g=x.mean(2,keepdims=True); x=np.clip(g+(x-g)*1.22,0,1); x=(x*255).astype(np.uint8)
    p=cv2.edgePreservingFilter(x,flags=1,sigma_s=14,sigma_r=.16); p=cv2.addWeighted(p,.80,x,.20,0)
    p=cv2.resize(p,(1024,576),interpolation=cv2.INTER_AREA); h,w=p.shape[:2]; p=p.astype(np.float32)/255
    paper=.5*fb(h,w,3,n)+.5*fb(h,w,9,n+50); p=p*(.965+.07*paper[...,None])
    X,Y=np.meshgrid((np.arange(w)+.5)/w*2-1,(np.arange(h)+.5)/h*2-1); d=np.minimum(1-np.abs(X),(1-np.abs(Y))*h/w)           # distance from the edge
    c=np.hypot(np.maximum(np.abs(X)-.86,0),np.maximum(np.abs(Y)-.75,0)*h/w); d=np.minimum(d,.14-c)
    rag=.030*fb(h,w,60,n+1)+.018*fb(h,w,22,n+2)+.008*fb(h,w,7,n+3); a=np.clip((d-.004-rag)/.010,0,1); rim=np.clip(1-np.abs(d-.022-rag)/.014,0,1)*.16; p=p*(1-rim[...,None])
    a=np.minimum(a,np.clip((d-.0)/.004,0,1)); o=np.dstack([p,a.astype(np.float32)]); cv2.imwrite(f'{out}/Page{n}.png',(np.clip(o,0,1)*255+.5).astype(np.uint8))
