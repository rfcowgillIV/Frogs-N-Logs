# Draws every frog skin as a little sticker for the shop.  First: coats.py preview, and a server
# for stick.html (see stickers.py).  usage: skins.py outdir
import json,os,subprocess,sys,cv2,numpy as np
from coats import COATS,PLAIN
ID={'Bumblebee':'bee','TreeFrog':'tree','CandyCane':'candy','Gingerbread':'ginger','Watermelon':'melon','Patchwork':'patch'}
names=list(PLAIN)+list(COATS); jobs={'skin_'+n:{'items':[{'m':'Coat_'+n,'ry':3.14159}],'cam':{'p':[0,0,1],'t':[0,0,0],'fov':30,'d':[.50,.42,1.1]}} for n in names}
json.dump(jobs,open('jobs_k.json','w')); subprocess.run(['node',os.path.join(os.path.dirname(os.path.abspath(__file__)),'stick.js'),'jobs_k.json'])
out=sys.argv[1]; os.makedirs(out,exist_ok=True); SIZE=160; M=SIZE*4; sheet=[]
for n in names:
    im=cv2.imread(f'crit/s_skin_{n}.png',cv2.IMREAD_UNCHANGED); a=im[...,3]; y,x=np.where(a>8); im=im[y.min():y.max()+1,x.min():x.max()+1]; h,w=im.shape[:2]; k=(M-104)/max(h,w); im=cv2.resize(im,None,fx=k,fy=k,interpolation=cv2.INTER_AREA if k<1 else cv2.INTER_CUBIC)
    c=np.zeros((M,M,4),np.float32); h,w=im.shape[:2]; oy,ox=(M-h)//2,(M-w)//2; c[oy:oy+h,ox:ox+w]=im/255.; a=c[...,3:4].clip(0,1); rgb=c[...,:3]
    e=cv2.dilate((a[...,0]>.4).astype(np.uint8),cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(45,45))); e=cv2.morphologyEx(e,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(41,41))); e=np.clip((cv2.GaussianBlur(e.astype(np.float32),(0,0),3)[...,None]-.35)/.3,0,1)
    o=np.concatenate([np.where(a>0,rgb,0)*a+np.array((.93,.98,1.))*(1-a),np.maximum(e,a)],-1); o=(np.clip(cv2.resize(o.astype(np.float32),(SIZE,SIZE),interpolation=cv2.INTER_AREA),0,1)*255+.5).astype(np.uint8)
    cv2.imwrite(f'{out}/{ID.get(n,n.lower())}.png',o); q=o[...,3:]/255.; sheet.append((o[...,:3]*q+np.array((38,58,96))*(1-q)).astype(np.uint8))
while len(sheet)%8: sheet.append(np.full((SIZE,SIZE,3),(38,58,96),np.uint8))
cv2.imwrite('crit/skins.jpg',np.vstack([np.hstack(sheet[k:k+8]) for k in range(0,len(sheet),8)]),[1,90])
