# Símbolos do Relab: formas cheias, cantos levemente redondos e um vão sempre igual, como a antena. Quadro 100 x 100, y para baixo.
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
S=16; G=5; OUT=sys.argv[1]
class I:
    def __init__(s): s.m=Image.new('L',(100*S,100*S)); s.d=ImageDraw.Draw(s.m)
    def line(s,p,w,c):
        q=[(x*S,y*S) for x,y in p]; s.d.line(q,fill=c,width=round(w*S)); r=w*S/2
        for x,y in q: s.d.ellipse([x-r,y-r,x+r,y+r],fill=c)
    def add(s,p,g=0):                       # forma cheia; "g" abre o vão em volta dela
        if g: s.line(p+[p[0]],2*g,0)
        s.d.polygon([(x*S,y*S) for x,y in p],fill=255); return s
    def cut(s,p): s.d.polygon([(x*S,y*S) for x,y in p],fill=0); return s
    def pen(s,p,w,g=0):
        if g: s.line(p,w+2*g,0)
        s.line(p,w,255); return s
    def rub(s,p,w): s.line(p,w,0); return s
    def end(s,soft=1.3): return s.m.filter(ImageFilter.GaussianBlur(soft*S)).point(lambda v:255 if v>=128 else 0)
def el(x,y,rx,ry=None,a=0,b=360,t=0):
    ry=ry or rx; n=160; c,s=math.cos(math.radians(t)),math.sin(math.radians(t)); r=[]
    for k in range(n+1):
        g=math.radians(a+(b-a)*k/n); u,v=math.cos(g)*rx,math.sin(g)*ry; r.append((x+u*c-v*s,y+u*s+v*c))
    return r
def box(x0,y0,x1,y1): return [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]
def bar(p,q,w,w2=None):
    w2=w2 or w; dx,dy=q[0]-p[0],q[1]-p[1]; l=math.hypot(dx,dy); nx,ny=-dy/l/2,dx/l/2
    return [(p[0]+nx*w,p[1]+ny*w),(q[0]+nx*w2,q[1]+ny*w2),(q[0]-nx*w2,q[1]-ny*w2),(p[0]-nx*w,p[1]-ny*w)]
def dish(i,x,y,k,t,g=0):                    # a antena aprovada, em miniatura
    c,s=math.cos(math.radians(t)),math.sin(math.radians(t)); T=lambda p:[(x+(u*c-v*s)*k,y+(u*s+v*c)*k) for u,v in p]
    i.add(T(el(0,0,27,37)),g); i.rub(T(el(-11,0,27,39,-80,80)),G); i.add(T(bar((26+G/k,0),(44,0),7/k**.5))); i.add(T(el(45,0,8/k**.5)))
# Kerbal em pé, medido na imagem de referência: distância do eixo e altura, em pixels da imagem
def curve(p,k=8):
    o=[]
    for i in range(len(p)-1):
        a,b,c,d=p[max(0,i-1)],p[i],p[i+1],p[min(len(p)-1,i+2)]
        for q in range(k):
            t=q/k; o.append(tuple(.5*(2*b[n]+(c[n]-a[n])*t+(2*a[n]-5*b[n]+4*c[n]-d[n])*t*t+(3*b[n]-a[n]-3*c[n]+d[n])*t**3) for n in(0,1)))
    return o+[p[-1]]
HELM=curve([(0,65),(26,66),(48,78),(63,92),(74,113)])+curve([(76,119),(85,130),(88,151),(85,170),(76,180)])+curve([(74,186),(66,201),(54,211),(38,218)])
VISOR=curve([(0,78),(26,80),(46,90),(60,107),(68,128),(71,150),(68,173),(60,190),(44,202),(22,206),(0,206)])
FACE=sys.argv[2] if len(sys.argv)>2 else ''
def head(i,T):
    both=lambda p:T(p)+T([(-x,y) for x,y in p])[::-1]; k=T([(1,0)])[0][0]-T([(0,0)])[0][0]
    i.add(both(HELM))
    for m in (-1,1): i.pen(T([(m*31,67),(m*44,74)]),11*k)              # lanternas
    i.cut(both(VISOR))
    if FACE=='sem-rosto': i.pen(T(curve([(38,96),(50,110),(57,128)])),9*k); return
    # cabeça comprida, franja, olhos afastados e boca aberta
    i.add(both([(0,114),(12,102),(30,100)]+curve([(30,100),(37,105),(38.5,118),(37,160),(35,188),(29,199),(16,201),(0,201)])))
    for m in (-1,1): i.cut(T(el(m*22,151,10.5,13))); i.add(T(el(m*23,153,4.2)))
    if FACE!='sem-boca': i.cut(T(curve([(-25,178),(0,179.5),(25,178)])+curve([(25,178),(19,190),(0,194.5),(-19,190),(-25,178)])))
A={}
def icon(f): A[f.__name__]=f; return f
@icon
def crewReport(i):                          # prancheta e caneta, como o símbolo original do jogo (Squad/Contracts/Icons/report)
    c,q=math.cos(math.radians(-35)),math.sin(math.radians(-35)); T=lambda p:[(46+(u*c-v*q)*.95,49.5+(u*q+v*c)*.95) for u,v in p]
    b=T([(-27,-31),(27,-31),(27,35),(-27,35)]); i.pen(b+[b[0]],6.5); i.add(T(box(-14,-41,14,-25)),3.4)
    for v,w in ((-12,15),(0,15),(12,3),(24,-3)): i.pen(T([(-15,v),(w,v)]),5)
    c,q=math.cos(math.radians(27)),math.sin(math.radians(27)); P=lambda p:[(56.5+u*c-v*q,68.5+u*q+v*c) for u,v in p]   # ponta no zero, corpo para cima
    r=P([(0,1),(5.6,-12),(5.6,-62),(-5.6,-62),(-5.6,-12)]); i.add(r,3.8)
@icon
def eva(i):
    k=.37; T=lambda p:[(50+x*k,3+(y-62)*k) for x,y in p]; head(i,T); i.add(T([(-41,223.5),(41,223.5),(36,232),(-36,232)]))
    i.add(T([(-20,238),(20,238),(26,262),(29,279),(-29,279),(-26,262)])); i.rub(T([(-13,240),(-13,253),(13,253),(13,240)]),5.6*k)     # tronco, alças e cinto
    for m in (-1,1):
        X=lambda p:T([(m*x,y) for x,y in p])
        i.pen(X(curve([(35,243),(43.5,255),(47,269),(45.5,282)])),18*k); i.rub(X([(32,267),(62,263)]),5.4*k)     # braço e punho da luva
        i.add(X([(4,285.5),(30.5,285.5),(32.5,301),(39.5,317),(4,317)]),2.3)                                    # perna solta do tronco e da mão
    i.cut(T([(-4,325),(-4,284),(0,272),(4,284),(4,325)]))
@icon
def goo(i):
    i.add(el(50,27,24,22,180,360)); i.cut(box(39,0,42.2,28)); i.cut(box(57.8,0,61,28)); i.add(box(26,30.5,74,69)); i.cut(box(48.2,30,51.8,70)); i.cut(box(40.5,42,44.3,56)); i.cut(box(55.7,42,59.5,56))
    i.add([(26,72.5),(74,72.5),(74,77),(67,93),(33,93),(26,77)]); i.add(box(13,36,26,40)); i.add(box(13,60,26,64)); i.add(box(13,36,21,64)); i.add(box(74,36,87,40)); i.add(box(74,60,87,64)); i.add(box(79,36,87,64))
@icon
def temperature(i):                       # termômetro do jogo, com as marcas à direita
    i.pen([(40,18),(40,70)],25); i.add(el(40,76,20)); i.rub([(40,18),(40,36)],13.5); i.cut(box(33.2,30,46.8,44))
    for y in (13,28,43,58): i.pen([(65,y),(81,y)],6.5)
@icon
def seismic(i):                           # linha do tremor saindo da agulha
    i.pen([(8,54),(20,54),(28,36),(38,74),(50,14),(61,86),(70,42),(76,54),(83,54)],6.5); i.add(el(88,54,7.5))
@icon
def barometer(i):
    i.add(el(50,50,43)); i.rub([(50,50),(66,31)],5.5); i.cut(el(50,50,8.5)); i.add(el(50,50,4))
    for n in range(13):                     # marcas em toda a volta, como no mostrador do jogo
        a=math.radians(135+22.5*n); c,q=math.cos(a),math.sin(a); l=27 if n%3==0 else 31; i.rub([(50+37*c,50+37*q),(50+l*c,50+l*q)],3.4)
@icon
def gravity(i):                           # seta caindo no planeta, com crateras
    i.add([(43.5,7),(56.5,7),(56.5,36),(70,36),(50,60),(30,36),(43.5,36)]); i.pen([(20,14),(20,34)],7); i.pen([(80,14),(80,34)],7)
    i.add([p for p in el(50,118,54,52,180,360) if p[1]<=93]); i.cut(el(37,82,5.5,3.8)); i.cut(el(57,77,3.8,2.6)); i.cut(el(66,86,4.6,3.2))
@icon
def materials(i):                         # frasco do jogo (RDicon advsciencetech)
    p=curve([(37,12),(37,34),(33,44),(24,56),(20,70),(24,83),(33,91)]); b=p+[(100-x,y) for x,y in p][::-1]; i.pen(b,6); i.pen([(33,91),(67,91)],6); i.pen([(31,9),(69,9)],7)
    l=curve([(31,60),(28,69),(30,78),(37,83.5)]); i.add(curve([(31,60),(40,55.5),(50,58),(60,55.5),(69,60)])+[(100-x,y) for x,y in l]+l[::-1])
    for x,y,z in ((41,65,3.6),(53,66.5,3.2),(62,68,3),(46,76,3.2),(58,77,3.6)): i.cut(el(x,y,z))
@icon
def atmosphere(i):
    i.pen([(9,34),(58,34)]+el(58,22,12,12,90,-140),8); i.pen([(9,51),(77,51)]+el(77,63,12,12,-90,140),8); i.pen([(9,68),(46,68)]+el(46,80,12,12,-90,140),8)
@icon
def weather(i):
    i.add(el(29,46,19)); i.add(el(53,34,25)); i.add(el(76,49,16)); i.add(box(29,44,76,65))
    for x in (32,53,74): i.pen([(x,76),(x-5,90)],8)
@icon
def telescope(i):                         # telescópio do jogo, virado para a direita
    c,q=math.cos(math.radians(-22)),math.sin(math.radians(-22)); T=lambda p:[(50+(u*c-v*q)*1,31+(u*q+v*c)*1) for u,v in p]
    i.add(T(box(20,-11.5,46,11.5))); i.add(T([(-17,-7.5),(16.5,-9),(16.5,9),(-17,7.5)])); i.add(T(box(-32,-6,-20.5,6))); i.add(T([(-46,-9),(-35.5,-6),(-35.5,6),(-46,9)]))
    i.add(el(50,48,8.5),3.4); i.cut(el(50,48,3.4)); i.pen([(50,62),(50,95)],6); i.pen([(45,64),(29,93)],6); i.pen([(55,64),(71,93)],6)
@icon
def magnetometer(i):
    i.pen([(26,24),(26,56)]+el(50,56,24,24,180,0)+[(74,56),(74,24)],22); i.add(box(15,9,37,30)); i.add(box(63,9,85,30)); i.cut(box(10,29,90,34))
@icon
def sample(i):                            # frasco do jogo (Squad/Contracts/Icons/sample) com pedrinhas soltas
    c,q=math.cos(math.radians(30)),math.sin(math.radians(30)); T=lambda p:[(48+(u*c-v*q)*0.93,53.5+(u*q+v*c)*0.93) for u,v in p]
    b=T([(-24,-24),(24,-24),(24,37),(-24,37)]); i.pen(b+[b[0]],5.5); i.add(T(box(-33,-45,33,-28)),3.6)
    for p in ([(-19.5,32.5),(-19.5,24),(-13,21),(-7.5,25),(-9,32.5)],[(-6,32.5),(-4.5,25.5),(2,22),(6.5,26.5),(5,32.5)],[(8,32.5),(9.5,26),(15,22.5),(19.5,26),(19.5,32.5)],[(-19.5,20.5),(-19,12),(-12,9.5),(-8,14),(-11,18)],[(-8,21.5),(-5,13),(1,11.5),(4,16),(0,19.5)],[(6.5,22.5),(5.5,14.5),(12,10.5),(16,14),(13,19.5)],[(19.5,22),(16.5,19),(19.5,11)],[(-14,6.5),(-10,-1),(-4,1),(-4.5,7.5),(-8.5,9.5)],[(-1,8),(1.5,1),(8,2),(8.5,8),(3.5,9)],[(12,7),(13.5,1.5),(18,4),(17.5,9)]): i.add(T(p))
@icon
def science(i):
    for t in (0,60,120): i.pen(el(50,50,43,16,t=t),6)
    i.add(el(50,50,9),4)
@icon
def warning(i): i.add([(50,8),(95,88),(5,88)]); i.add(bar((50,36),(50,60),0.01)); i.cut(bar((50,34),(50,62),11,8)); i.cut(el(50,74,5.5))
@icon
def cross(i): i.add(bar((17,17),(83,83),15)); i.add(bar((83,17),(17,83),15))
@icon
def antenna(i):                           # antena do jogo (Squad/Contracts/Icons/dish)
    c,q=math.cos(math.radians(-34)),math.sin(math.radians(-34)); T=lambda p:[(48+u*c-v*q,37+u*q+v*c) for u,v in p]
    i.add(T(el(0,0,51,20,180,360)+el(0,0,51,31,0,180))); i.cut(T(el(0,-1.5,43.5,12.5)))
    i.add([(18.5,8.5),(25.5,4.5),(66,37),(45,51)]); i.add(el(22,7,4.2)); i.add(curve([(44,98),(52,80),(62,69),(72,66),(82,70),(90,81),(97,98)]),4)
@icon
def beacon(i): i.add([(38,50),(52,50),(60,84),(30,84)]); i.add(box(18,86,72,94)); dish(i,42,40,.78,-30,4)
@icon
def clock(i): i.add(el(50,50,42)); i.rub([(50,50),(50,24)],8); i.rub([(50,50),(67,61)],8)
@icon
def bolt(i):
    i.add([(48,4),(80,4),(63,33),(77,34),(55,62),(68,64),(23,98),(38,68),(25,66),(43,42),(30,40)])
@icon
def box_(i):
    i.add([(50,7),(89,27),(50,47),(11,27)]); i.add([(8.5,33),(47.5,53),(47.5,94),(8.5,74)]); i.add([(91.5,33),(52.5,53),(52.5,94),(91.5,74)])
@icon
def shipLab(i):
    for x in (4,71): i.add(box(x,37,x+25,65)); i.cut(box(x+11,30,x+14,70))
    i.add(box(20,47.5,80,54.5)); i.add(box(34,28,66,74)); i.add([(42,12),(58,12),(62,24),(38,24)]); i.add([(38,78),(62,78),(58,90),(42,90)]); i.cut(el(50,51,8)); i.add(el(50,51,3.5))
@icon
def shipProbe(i):                         # satélite do jogo
    c,q=math.cos(math.radians(45)),math.sin(math.radians(45)); T=lambda p:[(52+(u*c-v*q)*1,46+(u*q+v*c)*1) for u,v in p]
    i.add(T(box(-58,-6.5,-13,6.5))); i.add(T(box(13,-6.5,58,6.5))); i.add(T(box(-9.5,-9.5,9.5,9.5)))
    i.pen([(52,36),(52,7)],5); i.pen([(62,46),(91,46)],5)
    i.add(T(el(0,17,19,15,0,180)));  i.pen(T([(0,30),(0,43)]),5.5); i.add(T(el(0,44,4.5)))
@icon
def footprints(i):                        # pegadas do jogo (Squad/Contracts/Icons/eva)
    for m,x,y,t in ((1,25,59,-9),(-1,75,41,9)):
        c,q=math.cos(math.radians(t)),math.sin(math.radians(t)); T=lambda p:[(x+m*u*c-v*q,y+m*u*q+v*c) for u,v in p]
        b=curve([(0,-36),(12,-31),(18.5,-17),(18.5,0),(16.5,16),(14,29),(5,36),(-7,34.5),(-14,25),(-17,8),(-18.5,-9),(-16,-25),(-9,-34),(0,-36)]); i.pen(T(b),5)
        for v,w in ((-23,7.5),(-12,9.5),(-1,9.5),(10,8.5),(21,6.5)): i.pen(T([(-w,v+2),(w,v-2)]),5)
@icon
def observatory(i):                       # observatório (Community Tech Tree), com folga em volta
    T=lambda p:[(50+(x-49)*.86,52+(y-49.5)*.86) for x,y in p]
    i.add(T(el(45,44,28,29,180,360))); i.add(T(box(12,48,78,59.5))); i.add(T(box(17,64,73,88))); i.pen(T([(3,98),(95,98)]),5)
    for x in (25,52): i.cut(T(box(x,76,x+13,92)))
    i.rub(T(curve([(38,8),(38,24),(45,33),(56,39),(66,47)])),3.4)
    c,q=math.cos(math.radians(-45)),math.sin(math.radians(-45)); Q=lambda p:T([(45+u*c-v*q,44+u*q+v*c) for u,v in p])
    i.add(Q(box(24,-7,42,7)),3); i.add(Q(box(46,-10,54,10)))
def corners(i,out):
    for a in (0,1):
        for b in (0,1):
            f=lambda x,y:(100-x if a else x,100-y if b else y); w=10
            i.add([f(*p) for p in ([(12,12),(42,12),(42,12+w),(12+w,12+w),(12+w,42),(12,42)] if out else [(42,42),(12,42),(12,42-w),(42-w,42-w),(42-w,12),(42,12)])])
@icon
def cornersOut(i): corners(i,True)
@icon
def cornersIn(i): corners(i,False)
os.makedirs(OUT,exist_ok=True); done=[]
for n,f in A.items():
    i=I(); f(i); m=i.end(.8 if n in('science','eva','sample','gravity','seismic') else 1.3).resize((512,512),Image.LANCZOS); n=n.strip('_'); o=Image.new('RGBA',(512,512),(255,255,255,0)); o.putalpha(m); o.save(OUT+'/'+n+'.png',optimize=True); done.append((n,m))
BG=(40,38,45); W=Image.new('RGB',(7*200,4*250),BG); d=ImageDraw.Draw(W); F=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16)
for k,(n,m) in enumerate(done):
    x,y=k%7*200,k//7*250; W.paste((235,235,238),(x+25,y+14),m.resize((150,150),Image.LANCZOS)); W.paste((255,150,40),(x+40,y+184),m.resize((34,34),Image.LANCZOS)); d.text((x+84,y+190),n,fill=(150,150,155),font=F)
W.save(OUT+'/folha.png')
