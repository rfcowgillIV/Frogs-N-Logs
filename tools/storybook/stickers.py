# Renders each scrapbook find as a sticker with a white edge.  usage: stickers.py outdir
import re,json,subprocess,sys,cv2,numpy as np
S=open("/home/claude/repos/fnl-extras/Documents/Coding Projects/Unity Projects/Frogs-N-Logs/Assets/Scripts/Scrapbook.cs").read()
G=dict(re.findall(r'\{ "(\w+)", ([\d.]+)f \}',S)); G={k:float(v) for k,v in G.items()}
V={'Newt':[.9,1.0,1.1],'Ladybird':[.8,.75,1.1],'Snail':[1.0,.45,.75],'Caterpillar':[1.0,.6,.8],'Crab':[.12,.7,1.2],'Bottle':[.5,.45,1.1],'Seahorse':[.95,.2,.8],'GoldBeetle':[.5,1.3,.8],'Shell':[.15,.2,1.2],'Chameleon':[1.1,.4,.75],'Parrot':[.7,.3,1.],'Moth':[.18,.25,1.2],'Ticket':[.1,.1,1.2],'Coin':[.2,.12,1.2],'Button':[.2,.1,1.2],'GoldLeaf':[.1,.1,1.2],'FallenStar':[.12,.12,1.2],'Key':[.2,.12,1.2],'Feather':[.1,.1,1.2]}
jobs={}
for t,pl,i,_,_,m,rest in re.findall(r'\n        ([CT])\((\d+), "(\w+)", "((?:[^"\\]|\\.)*)", "((?:[^"\\]|\\.)*)", "(\w+)"([^\n]*)\)',S):
    h=re.search(r'0x([0-9A-F]{6})',rest); it={'m':m,'ry':3.14159}
    if h: c=h.group(1); it['tint']=[int(c[k:k+2],16)/255 for k in(0,2,4)]; it['gain']=G.get(m,2.6)
    jobs[i]={'items':[it],'cam':{'p':[0,0,1],'t':[0,0,0],'fov':34,'d':V.get(m,[.55,.45,1.1])}}
print(len(jobs)); json.dump(jobs,open('jobs_s.json','w')); subprocess.run(['node','stick.js','jobs_s.json'])
out=sys.argv[1]; import os; os.makedirs(out,exist_ok=True); sheet=[]
for i in jobs:
    im=cv2.imread(f'crit/s_{i}.png',cv2.IMREAD_UNCHANGED); a=im[...,3]; y,x=np.where(a>8); im=im[y.min():y.max()+1,x.min():x.max()+1]; h,w=im.shape[:2]; k=(256*4-72)/max(h,w); im=cv2.resize(im,None,fx=k,fy=k,interpolation=cv2.INTER_AREA if k<1 else cv2.INTER_CUBIC)
    c=np.zeros((1024,1024,4),np.float32); h,w=im.shape[:2]; oy,ox=(1024-h)//2,(1024-w)//2; c[oy:oy+h,ox:ox+w]=im/255.; a=c[...,3:4].clip(0,1); rgb=c[...,:3]
    e=cv2.dilate((a[...,0]>.4).astype(np.uint8),cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(53,53))); e=cv2.morphologyEx(e,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(41,41))); e=cv2.GaussianBlur(e.astype(np.float32),(0,0),3)[...,None]; e=np.clip((e-.35)/.3,0,1)
    rgb=np.where(a>0,rgb,0); o=np.concatenate([rgb*a+np.array((.93,.98,1.))*(1-a),np.maximum(e,a)],-1); o=cv2.resize(o.astype(np.float32),(256,256),interpolation=cv2.INTER_AREA); o=(np.clip(o,0,1)*255+.5).astype(np.uint8); cv2.imwrite(f'{out}/{i}.png',o)
    bg=np.full((256,256,3),(150,190,205),np.float32); q=o[...,3:]/255.; sheet.append((o[...,:3]*q+bg*(1-q)).astype(np.uint8))
rows=[np.hstack(sheet[k:k+9]+[np.full((256,256,3),(150,190,205),np.uint8)]*(9-len(sheet[k:k+9]))) for k in range(0,len(sheet),9)]; cv2.imwrite('crit/stickers.jpg',cv2.resize(np.vstack(rows),None,fx=.62,fy=.62,interpolation=cv2.INTER_AREA),[1,90])
