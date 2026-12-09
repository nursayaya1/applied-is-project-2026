"""Editable, dependency-light report diagram source. Run with Python + Pillow.
All PNG/SVG/Mermaid files describe Qadam's online continuation; no test data.
"""
from pathlib import Path
from html import escape
from math import atan2, cos, sin, pi
from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent
S = 2
NAVY, BLUE, TEAL = '#173E68', '#3979AC', '#2F968E'
TEXT, MUTED, LINE = '#263E59', '#60788F', '#B8CCDF'
PALE, GREEN, AMBER, RED = '#EDF4FB', '#EAF7F2', '#FFF4DF', '#FDEDEF'
FONT = 'C:/Windows/Fonts/segoeui.ttf'
BOLD = 'C:/Windows/Fonts/segoeuib.ttf'

class Canvas:
    def __init__(self, name, title, subtitle, w=1600, h=1050):
        self.name, self.w, self.h = name, w, h
        self.im = Image.new('RGB', (w*S,h*S), '#FFFFFF')
        self.d = ImageDraw.Draw(self.im)
        self.svg = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}"><rect width="100%" height="100%" fill="white"/>']
        self.text(60,35,title,42,NAVY,True)
        self.text(60,97,subtitle,25,MUTED)
        self.line([(60,143),(w-60,143)],'#DDE8F2',2)
    def text(self,x,y,value,size=28,color=TEXT,bold=False,anchor='left',lineheight=1.35):
        font=ImageFont.truetype(BOLD if bold else FONT,int(size*S))
        for i,t in enumerate(str(value).split('\n')):
            yy=y+i*size*lineheight
            box=self.d.textbbox((0,0),t,font=font)
            xx=x-(box[2]-box[0])/S/2 if anchor=='middle' else x
            self.d.text((xx*S,(yy-3)*S),t,font=font,fill=color)
            self.svg.append(f'<text x="{x}" y="{yy+size*.82}" fill="{color}" font-family="Segoe UI,Arial,sans-serif" font-size="{size}" font-weight="{700 if bold else 400}" text-anchor="{"middle" if anchor=="middle" else "start"}">{escape(t)}</text>')
    def rect(self,x,y,w,h,fill=PALE,stroke=LINE,r=18,width=2):
        self.d.rounded_rectangle((x*S,y*S,(x+w)*S,(y+h)*S),radius=r*S,fill=fill,outline=stroke,width=width*S)
        self.svg.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="{stroke}" stroke-width="{width}"/>')
    def line(self,pts,color=LINE,width=3,dash=False):
        if dash:
            for p,q in zip(pts,pts[1:]):
                dist=((q[0]-p[0])**2+(q[1]-p[1])**2)**.5
                for k in range(0,int(dist),16):
                    a=k/dist;b=min(k+9,dist)/dist
                    self.d.line([(int((p[0]+(q[0]-p[0])*a)*S),int((p[1]+(q[1]-p[1])*a)*S)),(int((p[0]+(q[0]-p[0])*b)*S),int((p[1]+(q[1]-p[1])*b)*S))],fill=color,width=width*S)
        else:self.d.line([(x*S,y*S) for x,y in pts],fill=color,width=width*S,joint='curve')
        self.svg.append('<polyline points="'+' '.join(f'{x},{y}' for x,y in pts)+f'" fill="none" stroke="{color}" stroke-width="{width}"'+(' stroke-dasharray="9 7"' if dash else '')+'/>')
    def arrow(self,pts,color=BLUE,width=3,dash=False):
        self.line(pts,color,width,dash)
        x,y=pts[-1];a=atan2(y-pts[-2][1],x-pts[-2][0]);length=13
        ps=[(x,y),(x-length*cos(a-pi/6),y-length*sin(a-pi/6)),(x-length*cos(a+pi/6),y-length*sin(a+pi/6))]
        self.d.polygon([(int(xx*S),int(yy*S)) for xx,yy in ps],fill=color)
        self.svg.append('<polygon points="'+' '.join(f'{xx},{yy}' for xx,yy in ps)+f'" fill="{color}"/>')
    def label(self,x,y,t,size=23,color=MUTED):
        font=ImageFont.truetype(FONT,size*S)
        bbox=self.d.textbbox((0,0),t,font=font)
        w=(bbox[2]-bbox[0])/S+18
        self.rect(x-w/2,y-3,w,size+15,'#FFFFFF','#FFFFFF',5,1)
        self.text(x,y,t,size,color,anchor='middle')
    def box(self,x,y,w,h,title,body='',fill=PALE,accent=BLUE,ts=30,bs=26):
        self.rect(x,y,w,h,fill,LINE)
        self.rect(x+1,y+1,7,h-2,accent,accent,3,1)
        self.text(x+24,y+18,title,ts,NAVY,True)
        if body:self.text(x+24,y+64,body,bs,TEXT,lineheight=1.4)
    def diamond(self,x,y,w,h,label,fill=AMBER):
        ps=[(x+w/2,y),(x+w,y+h/2),(x+w/2,y+h),(x,y+h/2)]
        self.d.polygon([(int(xx*S),int(yy*S)) for xx,yy in ps],fill=fill,outline=LINE,width=2*S)
        self.svg.append('<polygon points="'+' '.join(f'{xx},{yy}' for xx,yy in ps)+f'" fill="{fill}" stroke="{LINE}" stroke-width="2"/>')
        lines=label.split('\n');self.text(x+w/2,y+h/2-len(lines)*18,label,27,NAVY,True,'middle')
    def entity(self,x,y,w,title,fields):
        h=70+len(fields)*38+16
        self.rect(x,y,w,h,'#FFFFFF',LINE)
        self.rect(x+1,y+1,w-2,59,PALE,PALE,17,1)
        self.text(x+20,y+12,title,30,NAVY,True)
        for i,t in enumerate(fields):self.text(x+20,y+75+i*38,t,25,TEXT)
        return h
    def finish(self,mermaid):
        self.text(60,self.h-48,'Qadam · Студенттерді ауыстыру және қайта қабылдау АЖО',21,MUTED)
        self.svg.append('</svg>')
        self.im.save(OUT/(self.name+'.png'),optimize=True)
        (OUT/(self.name+'.svg')).write_text('\n'.join(self.svg),encoding='utf-8')
        (OUT/(self.name+'.mmd')).write_text(mermaid.strip()+'\n',encoding='utf-8')

def architecture():
    c=Canvas('01-architecture','Жүйенің жалпы архитектурасы','Онлайн нұсқа және бұрынғы жергілікті жоба бөлек көрсетілген',h=1120)
    c.box(90,185,470,150,'Android телефоны','Студенттің жеке кабинеті\nӨтініш беру, мәртебесін көру')
    c.box(1030,185,470,150,'Ноутбук браузері','Маманның жеке кабинеті\nТексеру, шешім, бұйрық жобасы')
    c.arrow([(325,335),(325,390),(800,390),(800,440)])
    c.arrow([(1265,335),(1265,390),(800,390)])
    c.label(800,365,'HTTPS арқылы байланыс')
    c.box(460,440,680,130,'Sites және ChatGPT арқылы кіру','Тұлғаны анықтау; қорғалған пайдаланушы ID-і',GREEN,TEAL,bs=25)
    c.arrow([(800,570),(800,625)])
    c.box(460,625,680,145,'Cloudflare Worker API','Рөл мен иелік тексерісі; академиялық айырма\nНұсқа қақтығысы; транзакция; аудит',ts=30,bs=25)
    c.arrow([(800,770),(800,820)])
    c.box(460,820,680,120,'Ортақ D1 деректер қоры','Өтініштер, тексерулер, бұйрықтар және тарих',GREEN,TEAL,bs=25)
    c.box(75,625,310,315,'Жергілікті мұра','legacy/ қалтасы\nC# Windows Forms\nNode.js HTTP\nSQL Server\n\nОнлайн базаға\nқосылмайды',fill='#F7F9FC',accent=MUTED,ts=27,bs=24)
    c.text(800,985,'Екі құрылғы бір сервердегі сақталған деректерді оқиды.',27,NAVY,False,'middle')
    c.finish('''flowchart TB
      A["Android: студент кабинеті"] -->|HTTPS| AUTH["Sites + ChatGPT identity"]
      B["Ноутбук: маман кабинеті"] -->|HTTPS| AUTH
      AUTH --> API["Cloudflare Worker API: рөл, иелік, тексеру"]
      API --> DB[("Ортақ D1 деректер қоры")]
      subgraph LEGACY["Бөлек сақталған жергілікті нұсқа — legacy/"]
        WF["C# Windows Forms"] --> SQL[("SQL Server")]
        WEB["Браузер + Node.js HTTP"] --> CORE["C# Core"] --> SQL
      end''')

def er():
    c=Canvas('02-er-model','Деректер қорының ER-моделі','Негізгі кестелер, кілттер және жазбалар арасындағы байланыстар',w=1800,h=1400)
    # Lines are drawn first, with labels outside entity boxes.
    c.arrow([(480,360),(660,360)]);c.label(570,320,'1 : N')
    c.arrow([(1060,534),(1060,750),(1510,750),(1510,835)]);c.label(1280,715,'0..1 бұйрық')
    c.arrow([(1110,390),(1300,390)]);c.label(1205,350,'0..1 тексеру')
    c.arrow([(885,534),(885,835)]);c.label(885,670,'1 : N')
    c.arrow([(265,496),(265,835)]);c.label(265,650,'0..1 баптау')
    c.arrow([(460,220),(460,170),(1720,170),(1720,230)],TEAL,2);c.label(1115,150,'reviewer_id → users.id',22,TEAL)
    c.arrow([(480,465),(570,465),(570,1300),(1510,1300),(1510,1149)],TEAL,2)
    c.label(1020,1268,'issued_by → users.id',22,TEAL)
    c.arrow([(570,1030),(660,1030)],TEAL,2);c.label(570,1170,'user_id',22,TEAL)
    c.entity(50,220,430,'users — пайдаланушылар',['id  PK','email, name','role: student / staff','profile  JSON','created_at'])
    c.entity(660,220,450,'applications — өтініштер',['id  PK','owner_id  FK → users','number  UNIQUE','status, payload JSON','version, last_event','created_at, updated_at'])
    c.entity(1300,230,450,'reviews — тексерулер',['application_id  PK, FK','reviewer_id  FK → users','payload  JSON','updated_at'])
    c.entity(50,835,430,'owner_setup — баптау',['id  PK, тек 1 мәні','user_id  FK → users','claimed_at'])
    c.entity(660,835,450,'audit_events — тарих',['id  PK','application_id  FK','user_id  FK → users','action','created_at'])
    c.entity(1300,835,450,'orders — бұйрықтар',['id  PK','application_id  FK, UNIQUE','number  UNIQUE','payload  JSON','issued_by  FK → users','created_at'])
    c.text(65,1215,'PK — бастапқы кілт\nFK — сыртқы кілт\nUNIQUE — қайталанбайды',24,MUTED)
    c.finish('''erDiagram
      users ||--o{ applications : owner_id
      users ||--o{ reviews : reviewer_id
      users ||--o{ orders : issued_by
      users ||--o{ audit_events : user_id
      users ||--o| owner_setup : user_id
      applications ||--o| reviews : application_id
      applications ||--o| orders : application_id
      applications ||--o{ audit_events : application_id
      users {
        string id PK
        string email
        string name
        string role
        string profile_JSON
        string created_at
      }
      applications {
        string id PK
        string owner_id FK
        string number UK
        string status
        string payload_JSON
        int version
        string last_event
        string created_at
        string updated_at
      }
      reviews {
        string application_id PK,FK
        string reviewer_id FK
        string payload_JSON
        string updated_at
      }
      orders {
        string id PK
        string application_id FK,UK
        string number UK
        string payload_JSON
        string issued_by FK
        string created_at
      }
      audit_events {
        string id PK
        string application_id FK
        string user_id FK
        string action
        string created_at
      }
      owner_setup {
        int id PK
        string user_id FK
        string claimed_at
      }''')

def roles():
    c=Canvas('03-roles-use-cases','Рөлдер және қолдану сценарийлері','Рұқсаттар әр сұрауда сервер жағында тексеріледі',h=1120)
    c.box(95,190,620,140,'Студент','Өз деректері мен өз өтініштері',GREEN,TEAL,ts=34,bs=28)
    c.box(885,190,620,140,'Маман','Жұмыс кеңсесінің барлық өтініштері',PALE,BLUE,ts=34,bs=28)
    student=[('Жеке мәліметтерді толтыру','Аты-жөні, студент коды, байланыс'),('Өтінішті тіркеу және өңдеу','Тексеру басталғанға дейін түзету'),('Мәртебе мен нәтижені көру','Өз өтініші, шешімі, бұйрық жобасы')]
    staff=[('Өтініштерді қарау','Іздеу, сүзу және дашборд'),('Құжаттар мен кредиттерді тексеру','Академиялық айырманы есептеу'),('Шешім және бұйрық жобасы','Мақұлдау, қабылдамау, рәсімдеу')]
    for i,((t,b),(t2,b2)) in enumerate(zip(student,staff)):
        y=390+i*165
        c.box(95,y,620,125,t,b,fill='#FFFFFF',accent=TEAL,ts=27,bs=25)
        c.box(885,y,620,125,t2,b2,fill='#FFFFFF',accent=BLUE,ts=27,bs=25)
        if i==0:c.arrow([(405,330),(405,390)],TEAL);c.arrow([(1195,330),(1195,390)])
        else:c.arrow([(405,y-40),(405,y)],TEAL);c.arrow([(1195,y-40),(1195,y)])
    c.box(95,930,1410,100,'Рөлді тағайындау','Жаңа пайдаланушы — студент. Маман кабинеті бір реттік серверлік кодпен белсендіріледі.',AMBER,'#B78D37',ts=27,bs=25)
    c.finish('''flowchart LR
      S["Студент"] --> P["Өз профилін өңдеу"]
      S --> A["Өз жаңа өтінішін тіркеу/өңдеу"]
      S --> V["Өз мәртебесі мен бұйрығын көру"]
      M["Маман"] --> D["Дашборд және барлық өтініштер"]
      M --> R["Құжаттар + академиялық айырма"]
      M --> DEC["Мақұлдау / қабылдамау"]
      M --> O["Бұйрық жобасын рәсімдеу"]
      AUTH["ChatGPT арқылы кіру"] --> DEFAULT["Әдепкі рөл: студент"]
      KEY["Бір реттік серверлік код"] --> M''')

def workflow():
    c=Canvas('04-application-workflow','Өтініштің өмірлік циклі','Әр мәртебе өзгерісі авторымен және уақытымен тарихқа жазылады',h=1080)
    xs=[60,450,840,1230]; titles=['Жаңа','Тексерілуде','Мақұлданды','Рәсімделді']; sub=['new','review','approved','completed']
    for x,t,s in zip(xs,titles,sub):c.box(x,245,310,140,t,s,fill=GREEN if t=='Рәсімделді' else PALE,ts=30,bs=24)
    for x in xs[:-1]:c.arrow([(x+310,315),(x+390,315)])
    c.label(410,205,'Тексеру',22);c.label(800,205,'Шешім',22);c.label(1190,205,'Бұйрық',22)
    c.arrow([(215,385),(215,600),(800,600),(800,675)],'#B8646B')
    c.arrow([(605,385),(605,600)],'#B8646B')
    c.label(1015,570,'Негізделген қабылдамау',25,'#AA515A')
    c.box(570,675,460,120,'Қабылданбады','rejected — себеп міндетті',RED,'#B8646B',ts=30,bs=25)
    c.box(75,850,695,130,'Мақұлдау алдындағы шарттар','Құжаттар толық және тексеру сақталған.\nАйырма болса, оны өтеу жоспары келісілген.',GREEN,TEAL,ts=28,bs=25)
    c.box(830,850,695,130,'Рәсімдеу шарты','Бұйрық тек мақұлданған өтінішке жасалады.\nБір өтінішке бір ғана бұйрық жобасы беріледі.',PALE,BLUE,ts=28,bs=25)
    c.label(800,440,'Студент тек «Жаңа» күйіндегі өтінішін өңдей алады.',27,MUTED)
    c.finish('''stateDiagram-v2
      [*] --> new: Өтінішті тіркеу
      new --> review: Құжат пен академиялық айырманы тексеру
      review --> approved: Құжат толық; айырма болса жоспар келісілген
      approved --> completed: Бұйрық жобасын рәсімдеу
      new --> rejected: Қабылдамау себебі
      review --> rejected: Қабылдамау себебі
      state "Жаңа" as new
      state "Тексерілуде" as review
      state "Мақұлданды" as approved
      state "Рәсімделді" as completed
      state "Қабылданбады" as rejected''')

def credits():
    c=Canvas('05-credit-algorithm','Академиялық айырманы есептеу','Оқу жоспарының пәндері маман тексеруінен кейін сақталады',h=1300)
    c.box(380,180,840,125,'Пәндер тізімін енгізу','Пән коды, атауы, талап етілетін және танылған кредит',ts=31,bs=25)
    c.arrow([(800,305),(800,360)])
    c.diamond(530,360,540,190,'Енгізу шарттары\nорындалған ба?')
    c.box(60,350,370,225,'Тексеру ережелері','Пән кодтары қайталанбайды.\nКредиттер — бүтін сан.\n0 ≤ танылған ≤ талап.\n1 ≤ талап ≤ 30.',fill='#FFFFFF',ts=27,bs=24)
    c.box(1170,375,360,160,'Қате туралы хабар','Қате жолды түзету\nСақтау орындалмайды',RED,'#B8646B',ts=26,bs=24)
    c.arrow([(1070,455),(1170,455)],'#B8646B');c.label(1120,410,'Жоқ',23,'#B8646B')
    c.arrow([(800,550),(800,615)],TEAL);c.label(835,567,'Иә',23,TEAL)
    c.box(380,615,840,140,'Әр пәннің өтелмеген кредитін есептеу','Айырмаᵢ = max(талап етілетінᵢ − танылғанᵢ, 0)',GREEN,TEAL,ts=29,bs=29)
    c.arrow([(800,755),(800,805)])
    c.box(380,805,840,120,'Жиынтық академиялық айырма','D = Σ Айырмаᵢ',GREEN,TEAL,ts=29,bs=29)
    c.arrow([(800,925),(800,975)])
    c.diamond(570,975,460,160,'D > 0 ма?')
    c.arrow([(570,1055),(345,1055),(345,1170)],TEAL);c.label(440,1015,'Жоқ',23,TEAL)
    c.arrow([(1030,1055),(1260,1055),(1260,1170)]);c.label(1135,1015,'Иә',23,BLUE)
    c.rect(90,1170,600,62,GREEN,LINE);c.text(390,1184,'Академиялық айырма жоқ',27,NAVY,True,'middle')
    c.rect(930,1170,600,62,AMBER,LINE);c.text(1230,1184,'Айырманы өтеу жоспарын келісу',27,NAVY,True,'middle')
    c.finish('''flowchart TD
      A["Пән коды, атауы, талап және танылған кредит"] --> B{"Код бірегей; бүтін кредит; 0 ≤ earned ≤ required ≤ 30?"}
      B -->|Жоқ| E["Қате: жолды түзету, сақтау жоқ"]
      B -->|Иә| C["Әр пән: max(required − earned, 0)"]
      C --> D["D = барлық пән айырмаларының қосындысы"]
      D --> Q{"D > 0?"}
      Q -->|Иә| P["Айырманы өтеу жоспарын келісу"]
      Q -->|Жоқ| Z["Академиялық айырма жоқ"]''')

def sequence():
    c=Canvas('06-device-sequence','Телефон мен ноутбуктің синхрондалуы','Жазу жауабы деректер серверде сақталғаннан кейін қайтарылады',w=1760,h=1250)
    xs=[240,665,1090,1515];labels=['Студент\nAndroid браузері','Worker API\nРұқсат және тексеру','D1 базасы\nОртақ деректер','Маман\nНоутбук браузері']
    for x,label in zip(xs,labels):
        c.rect(x-175,180,350,100,PALE,LINE);c.text(x,196,label,27,NAVY,True,'middle');c.line([(x,280),(x,1150)],LINE,2,True)
    def message(a,b,y,t,color=BLUE,dash=False):
        c.arrow([(xs[a],y),(xs[b],y)],color,3,dash);c.label((xs[a]+xs[b])/2,y-45,t,24,color)
    message(0,1,360,'Өтінішті жіберу')
    c.rect(530,395,270,72,GREEN,LINE);c.text(665,414,'Иелік пен өрістер',24,NAVY,True,'middle')
    message(1,2,520,'Өтініш + аудит: batch()')
    message(2,1,610,'Транзакция орындалды',TEAL,True)
    message(1,0,700,'Сәтті сақталды',TEAL,True)
    message(3,1,820,'15 секунд сайын жаңарту')
    message(1,2,915,'Рөлге сай деректерді оқу')
    message(2,1,1000,'Өтініштер мен мәртебелер',TEAL,True)
    message(1,3,1090,'Дашбордқа жаңа өтініш',TEAL,True)
    c.finish('''sequenceDiagram
      actor S as Студент (Android)
      participant API as Worker API
      participant DB as Ортақ D1
      actor M as Маман (ноутбук)
      S->>API: application.create
      API->>API: Identity + иелік + өрістерді тексеру
      API->>DB: Өтініш + аудит (batch транзакция)
      DB-->>API: Сәтті сақталды
      API-->>S: Өтініш ID-і
      loop 15 секунд сайын
        M->>API: snapshot
        API->>DB: Рөлге сәйкес деректерді оқу
        DB-->>API: Өтініштер, мәртебелер, бұйрықтар
        API-->>M: Дашбордты жаңарту
      end''')

def deployment():
    c=Canvas('07-deployment','Жобаны орналастыру сызбасы','GitHub-та код пен құжаттар, ал онлайн сервисте ортақ жұмыс деректері сақталады',h=1180)
    c.box(70,200,600,200,'GitHub репозиторийі','Веб және сервер коды, тесттер\nАрхитектура, сызбалар, Word есебі\nlegacy/ — бұрынғы C# және SQL жоба',ts=31,bs=26)
    c.box(930,200,600,200,'Тексеру және құрастыру','Автоматты тесттер\nВеб-ресурстарды Worker-ге жинау\nSQL миграциялары',ts=31,bs=26)
    c.arrow([(670,300),(930,300)]);c.label(800,255,'Бастапқы код',24)
    c.arrow([(1230,400),(1230,485),(800,485),(800,560)])
    c.label(800,455,'Нұсқаны жариялау',25)
    c.box(395,560,810,170,'Sites орналастыру ортасы','HTTPS мекенжайы + ChatGPT арқылы кіру\nCloudflare Worker: API және веб-интерфейс',GREEN,TEAL,ts=33,bs=28)
    c.box(75,865,550,155,'Android / ноутбук','Ортақ сілтемені браузерде ашу\nПайдаланушының жеке кабинеті',ts=30,bs=26)
    c.box(975,865,550,155,'D1 деректер қоры','Сайтқа бекітілген тұрақты база\nҚұрылғылар арасында ортақ',GREEN,TEAL,ts=30,bs=26)
    c.arrow([(350,865),(350,795),(600,795),(600,730)])
    c.label(350,760,'HTTPS сұрауы',24)
    c.arrow([(1000,730),(1000,795),(1250,795),(1250,865)],TEAL)
    c.label(1250,760,'DB binding',24,TEAL)
    c.text(800,1070,'GitHub Pages серверлік API мен D1 базасын орындамайды.',27,MUTED,False,'middle')
    c.finish('''flowchart TD
      G["GitHub: код, тесттер, docs, Word, legacy/"] --> B["Тесттеу және Worker құрастыру"]
      B --> H["Sites: HTTPS + ChatGPT identity + Worker"]
      C["Android / ноутбук браузері"] -->|HTTPS| H
      H -->|DB binding| DB[("Тұрақты D1 базасы")]
      G -.-> L["legacy/: C# Windows Forms + SQL Server, бөлек жергілікті нұсқа"]''')

def guards():
    c=Canvas('08-authorization-concurrency','Сұрауды қорғау және қатар өзгерістер','Рұқсат тексерісі мен нұсқа шарты деректің бөтен не ескі сұраумен өзгеруін шектейді',h=1400)
    c.box(500,180,600,100,'API сұрауы','Пайдаланушы, әрекет, жазба нұсқасы',ts=29,bs=25)
    c.arrow([(800,280),(800,320)])
    c.diamond(570,320,460,155,'Тұлға\nанықталған ба?')
    c.box(1175,340,340,100,'401 жауабы','Жүйеге кіру қажет',RED,'#B8646B',ts=27,bs=24)
    c.arrow([(1030,397),(1175,397)],'#B8646B');c.label(1105,360,'Жоқ',22,'#B8646B')
    c.arrow([(800,475),(800,525)],TEAL);c.label(840,484,'Иә',22,TEAL)
    c.diamond(570,525,460,155,'Рөл мен иелік\nрұқсат бере ме?')
    c.box(1175,550,340,100,'403 жауабы','Қолжетімділік жоқ',RED,'#B8646B',ts=27,bs=24)
    c.arrow([(1030,602),(1175,602)],'#B8646B');c.label(1105,565,'Жоқ',22,'#B8646B')
    c.arrow([(800,680),(800,730)],TEAL);c.label(840,690,'Иә',22,TEAL)
    c.diamond(570,730,460,155,'Жазба нұсқасы\nсәйкес келе ме?')
    c.box(1175,755,340,145,'409 жауабы','Бетті жаңартып,\nжазбаны қайта ашу',AMBER,'#B78D37',ts=27,bs=24)
    c.arrow([(1030,807),(1175,807)],'#B78D37');c.label(1105,770,'Жоқ',22,'#B78D37')
    c.arrow([(800,885),(800,940)],TEAL);c.label(840,898,'Иә',22,TEAL)
    c.box(355,940,890,190,'D1.batch() — бір транзакция','UPDATE: WHERE id = ? AND version = ?\nНұсқаны арттыру; тексеру немесе бұйрықты сақтау\nСол өзгерістің аудит оқиғасын тіркеу',GREEN,TEAL,ts=29,bs=26)
    c.box(60,720,390,170,'Атомарлық шарт','Басқа сұрау озып кетсе,\nUPDATE 0 жол өзгертеді.\nОқиға да жазылмайды.',fill='#F6F9FC',accent=MUTED,ts=27,bs=24)
    c.line([(450,850),(490,850),(490,920),(420,920),(420,940)],MUTED,2,True)
    c.arrow([(800,1130),(800,1185)],TEAL)
    c.box(500,1185,600,105,'200 жауабы','Сақталған жазбаның жаңа нұсқасы',GREEN,TEAL,ts=29,bs=25)
    c.finish('''flowchart TD
      REQ["API сұрауы"] --> I{"Тұлға анықталған ба?"}
      I -->|Жоқ| E401["401: кіру қажет"]
      I -->|Иә| R{"Рөл және иелік рұқсат бере ме?"}
      R -->|Жоқ| E403["403: қолжетімділік жоқ"]
      R -->|Иә| V{"Нұсқа сәйкес пе?"}
      V -->|Жоқ| E409["409: жаңартып, қайта ашу"]
      V -->|Иә| T["D1 batch: шартты UPDATE + audit + review/order"]
      T --> CAS{"UPDATE 1 жол өзгертті ме?"}
      CAS -->|Жоқ| E409
      CAS -->|Иә| OK["200: жаңа нұсқа"]''')

if __name__=='__main__':
    for fn in [architecture,er,roles,workflow,credits,sequence,deployment,guards]:fn()
    print('Created 8 PNG, 8 SVG and 8 Mermaid sources.')
