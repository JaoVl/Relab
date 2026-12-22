import re,subprocess,math
from PIL import Image,ImageDraw,ImageFont
s=subprocess.run(['git','-C','LabWarp','show','b2269d9:src/Icons.cs'],capture_output=True).stdout.decode('utf-8')
D=dict(re.findall(r'\{ "(\w*)", "([^"]+)" \}',s[:s.index('Planets =')])); 
for n,p in (('warning','Warning'),('cross','Cross'),('antenna','Dish'),('beacon','Beacon'),('clock','Clock'),('bolt','Bolt'),('box','Box')):
    D[n]=re.search(r'Texture2D '+p+r'\(\) \{ return Get\("[^"]*", \(\) => "([^"]+)"',s).group(1)
m=re.search(r'nave lab", \(\) => "([^"]+)".*?nave", \(\) => "([^"]+)"',s,re.S); D['shipLab'],D['shipProbe']=m.groups(); D['science']=D.pop('')
def paths(a):
    o=[]
    for p in a.split(';'):
        w=p.split(); v=list(map(float,w[1:]))
        if w[0]=='L': o.append([(v[i],100-v[i+1]) for i in range(0,len(v),2)]); continue
        rx=v[2]; ry=v[3] if w[0]=='E' else rx; f,t=(v[3],v[4]) if w[0]=='A' else (0,360); r=math.radians(v[4] if w[0]=='E' else 0)
        q=[]
        for k in range(81):
            g=math.radians(f+(t-f)*k/80); x,y=math.cos(g)*rx,math.sin(g)*ry; q.append((v[0]+x*math.cos(r)-y*math.sin(r),100-(v[1]+x*math.sin(r)+y*math.cos(r))))
        o.append(q)
    return o
if __name__=='__main__':
    W=Image.new('RGB',(1500,1000),(40,38,45)); d=ImageDraw.Draw(W)
    for k,n in enumerate(('crewReport','eva','goo')):
        for p in paths(D[n]): d.line([(k*500+x*5,y*5) for x,y in p],fill=(235,235,238),width=20 if 0 else 14,joint='curve')
    F=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',15)
    for k,n in enumerate(x for x in D if x not in('crewReport','eva','goo')):
        x0,y0=k%8*185+10,510+k//8*165
        for p in paths(D[n]): d.line([(x0+x*1.3,y0+y*1.3) for x,y in p],fill=(235,235,238),width=5,joint='curve')
        d.text((x0+30,y0+135),n,fill=(150,150,155),font=F)
    W.save('../antigos.png'); print({n:len(paths(D[n])) for n in D}); [print(n,[len(p) for p in paths(D[n])]) for n in('crewReport','eva')]
