# Lab com bolhas de refrigerante: nascem grudadas na parede, soltam, sobem, escorregam pelo gargalo e saem em bando
import math,sys
from PIL import Image,ImageDraw,ImageFont
src=open('antena-costas.py',encoding='utf-8').read(); src=src[src.index("src=open('paineis.py'"):src.index("T=ImageFont")]
import re; exec("import math\nfrom PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageOps,ImageChops\n"+src,globals())
P0=open('paineis.py',encoding='utf-8').read(); N=ns; N['NOVO'],N['GROSSO'],N['DISH']=True,9,'dish-nova.png'
S,W,H,P,L,Fk,Fc,Ft,mix=[N[k] for k in('S','W','H','P','L','Fk','Fc','Ft','mix')]; CARD,LI,DIM=N['CARD'],N['LI'],N['DIM']; TOP=-78
fr=P0[P0.index('def frasco('):P0.index('def bolha(')]; a="pen(I,[P(*L(31,9)),P(*L(69,9))],7,c)"; assert fr.count(a)==1
exec(fr.replace(a,"pen(I,[P(*L(29.5,11)),P(*L(37,11))],6,c); pen(I,[P(*L(63,11)),P(*L(70.5,11))],6,c)").replace('k=8','k=30'),N)   # boca aberta: duas beiradas em vez da tampa
PERFIL=[(0,13),(34,13),(44,17),(56,26),(70,30),(83,26),(91,17),(100,17)]
def meia(y):                                 # meia largura do frasco na altura y
    for (a,b),(c,d) in zip(PERFIL,PERFIL[1:]):
        if y<=c: return b+(d-b)*max(0,(y-a)/(c-a))
    return 17
def inv(x,y): a,b=x-Fc[0],y-Fc[1]; return 50+(a*math.cos(Ft)-b*math.sin(Ft))/Fk,50-(a*math.sin(Ft)+b*math.cos(Ft))/Fk
fr1=lambda v:v-math.floor(v)
acaso=lambda n,k:fr1(math.sin(n*12.9898+k*78.233)*43758.5453)
suave=lambda x:(lambda x:x*x*(3-2*x))(min(1,max(0,x)))
FONTES=[(-1,80),(-1,87),(1,52),(1,67),(1,82),(.1,88),(-.45,86)]     # pontos da parede de onde sobem as fileiras, como no copo de refrigerante
def dentro(turn):                            # bolhas no líquido: (lugar, raio)
    for k,(lado,y) in enumerate(FONTES):
        for j in range(4):
            f=fr1(turn*2+j/4+acaso(k,3)); r=2.4+acaso(k*4+j,1)**1.5*4; o=L(50+lado*(meia(y)-7),y)
            if f<.4: yield o,r*suave(f/.4)*(1 if j%2==0 else .75); continue                       # cresce grudada
            t=(f-.4)/.6; py=o[1]+(TOP-o[1])*t**1.7; px=o[0]+math.sin(t*9+j*2)*3*t; x,yy=inv(px,py); m=max(0,meia(yy)-7-r/Fk*.6); d=max(-m,min(m,x-50)); q=L(50+d,yy)
            yield (q[0],min(q[1],TOP)),r*(1+.25*t)*(1-suave((t-.9)/.1))
def fora(turn):                              # bolhas no ar: (lugar, raio, força)
    G=.36; M=44
    for n in range(M):
        f=fr1(turn+n/M+acaso(n,5)*.02); r=3+acaso(n,2)**1.6*6.5; lado=(-1,1,1,-1,.25,1,-1,-.3)[n%8]; ys={-1:71,1:41}.get(lado,54)
        if f<G:
            t=f/G; e=t*t*.45+t*.55; e+=-math.sin(e*math.pi*8+n)*.028*math.sin(t*math.pi); y=ys+(5-ys)*e            # escorrega e agarra, aos trancos
            m=max(0,meia(y)-3-r/Fk-.9); g=suave(t/.22); yield L(50+lado*m+math.sin(t*14+n)*(.25 if abs(lado)==1 else 1.6),y),r*g,1; continue
        t=(f-G)/(1-G); fim=1 if n%5 in(0,2) else .16+acaso(n,7)*.6
        if t>=fim: continue
        k=t**.86; u=1-k; m=lado*(13-3-r/Fk-.9)*Fk; ax=(math.sin(Ft),math.cos(Ft)); b=L(50,5); q=[b,(b[0]+ax[0]*62,b[1]+ax[1]*62),(40,-78),(352,92)]
        p=[u**3*q[0][i]+3*u*u*k*q[1][i]+3*u*k*k*q[2][i]+k**3*q[3][i] for i in(0,1)]; leque=m*(1-suave(k/.35))+suave(k/.3)*(acaso(n,4)-.5)*(74-40*k)
        ang=Ft+suave(k/.35)*(-Ft); p[0]+=math.cos(ang)*leque*(1-suave(k/.35)); p[1]+=-math.sin(ang)*leque*(1-suave(k/.35))+leque*suave(k/.35)+math.sin(k*17+n*2.4)*6*suave(k/.2)
        if p[0]<-150 and p[1]>24: p[1]=24+20*math.tanh((p[1]-24)/20)       # não encosta nos números
        yield p,r*(1+.25*suave(k/.4))*(1+.35*suave((t-fim+.03)/.03)),(1-suave((t-fim+.05)/.05) if fim<1 else 1-suave((t-.86)/.14))
def lab(turn=0,ativo=True,num=('62%','restam 285.0','310','de 500','100x','11d','18.2/dia'),giro=None,bolhas=True):
    I=N['novo'](); c=LI if ativo else DIM; g=ImageDraw.Draw(I); N['sprite'](I,'simbolos-c/science.png',500,112,330,c,-(turn if giro is None else giro)*72); N['frasco'](I,c,TOP)
    def bola(p,r,cor):
        if r>.3: X,Y=P(*p); g.ellipse([X-r*S,Y-r*S,X+r*S,Y+r*S],fill=cor)
    for p,r in dentro(turn) if bolhas else (): bola(p,r,CARD)
    for p,r,a in fora(turn) if bolhas else (): bola(p,r,mix(CARD,c,a))
    t=N['txt']; BR=N['BR']; t(I,-610,124,'Dados processados   '+num[1],17,DIM); t(I,-610,88,num[0],42,BR,1); t(I,-310,124,'Ciência no laboratório   '+num[3],17,DIM); t(I,-310,88,num[2],42,BR,1); N['rodape'](I,num[4],num[5],num[6],'simbolos-c/science.png'); return I
def quadro(k): return N['cantos'](lab(k/130)).resize((952,222),Image.LANCZOS).quantize(48)
if __name__=='__main__':
    q=[lab(k/4+.02).crop((0,0,560*S,H*S)).resize((840,444),Image.LANCZOS) for k in range(4)]; O=Image.new('RGB',(1700,908)); [O.paste(m,(k%2*860,k//2*464)) for k,m in enumerate(q)]; O.save('ver.png'); N['cantos'](lab(.3)).save('ver2.png')
    if 'gif' in sys.argv:
        V=Image.new('RGB',(W*S,H*S)); N['frasco'](V,(255,255,255),TOP); m=V.getchannel('R').crop((0,round((148-72)*S),240*S,H*S)); o=Image.new('RGBA',m.size,(255,255,255,0)); o.putalpha(m); o.save('wip/GameData/Relab/Icons/flask.png')
        from multiprocessing import Pool; Q=Pool(4).map(quadro,range(130)); Q[0].save('previa-lab-refrigerante.gif',save_all=True,append_images=Q[1:],duration=50,loop=0)
