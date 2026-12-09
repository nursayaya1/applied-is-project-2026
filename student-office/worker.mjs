// Online continuation of the original C#/SQL Server project in legacy/.
export const STATUSES={new:'Жаңа',review:'Тексерілуде',approved:'Мақұлданды',rejected:'Қабылданбады',completed:'Рәсімделді'};
export const PROGRAMS={'Ақпараттық жүйелер':[['IS101','Бағдарламалау негіздері',5],['IS102','Деректер қоры',5],['MAT101','Жоғары математика',5],['ENG101','Шетел тілі',5]],'Есеп және аудит':[['ECO101','Экономика негіздері',5],['ACC101','Бухгалтерлік есеп',5],['MAT101','Жоғары математика',5],['ENG101','Шетел тілі',5]],'Педагогика':[['PED101','Педагогика',5],['PSY101','Психология',5],['HIS101','Қазақстан тарихы',5],['ENG101','Шетел тілі',5]]};
export const DOCUMENTS=['Өтініш','Транскрипт','Жеке басын куәландыратын құжат','Бұрынғы оқу орнының анықтамасы'];
const today=()=>new Intl.DateTimeFormat('sv-SE',{timeZone:'Asia/Qyzylorda'}).format(new Date()),now=()=>new Date().toISOString(),uid=()=>crypto.randomUUID();
class ApiError extends Error{constructor(message,status=400){super(message);this.status=status;}}
const fail=(message,status)=>{throw new ApiError(message,status);};
const text=(v,max=200)=>{if(typeof v!=='string'||v.trim().length>max)fail('Мәтін форматы немесе ұзындығы қате.');return v.trim();};
function required(v,max=200){const s=text(v,max);if(!s)fail('Міндетті өрістерді толтырыңыз.');return s;}
export function calculateDifference(courses){
 if(!Array.isArray(courses)||!courses.length||courses.length>40)fail('Пәндер тізімін толтырыңыз.');const codes=new Set();
 return courses.reduce((sum,c)=>{required(c.code,20);required(c.name,120);if(codes.has(c.code))fail('Пән коды қайталанған.');codes.add(c.code);if(!Number.isInteger(c.required)||c.required<1||c.required>30||!Number.isInteger(c.earned)||c.earned<0||c.earned>c.required)fail('Кредит бүтін сан болуы керек. Танылған кредит пән кредитінен аспайды.');return sum+c.required-c.earned;},0);
}
export function validateApplication(d){
 const data={name:required(d.name,100),studentCode:required(d.studentCode,30),type:required(d.type,30),program:required(d.program,80),source:required(d.source,200),target:required(d.target,200),year:Number(d.year),group:text(d.group||'',30),date:required(d.date,10),phone:required(d.phone,30),reason:required(d.reason,1000),transcript:text(d.transcript||'',2000),expulsionNumber:text(d.expulsionNumber||'',50),expulsionDate:text(d.expulsionDate||'',10)};
 if(data.name.length<3||!/^[-\p{L}\p{N} ]{3,30}$/u.test(data.studentCode))fail('Аты-жөнін және студент кодын дұрыс енгізіңіз.');
 if(!['Ауыстыру','Қайта қабылдау'].includes(data.type)||!PROGRAMS[data.program])fail('Түрі мен бағдарламасын тізімнен таңдаңыз.');
 if(!Number.isInteger(data.year)||data.year<1||data.year>6)fail('Курс 1–6 аралығында болуы керек.');
 if(!/^\+?[0-9 ()-]{7,24}$/.test(data.phone))fail('Телефон нөмірін дұрыс енгізіңіз.');
 const dateValid=v=>/^\d{4}-\d{2}-\d{2}$/.test(v)&&!Number.isNaN(Date.parse(v))&&new Date(v).toISOString().slice(0,10)===v&&v>='2000-01-01'&&v<=today();
 if(!dateValid(data.date))fail('Өтініш күнін дұрыс таңдаңыз; болашақ күнге жол берілмейді.');
 if(data.type==='Қайта қабылдау'&&(!data.expulsionNumber||!dateValid(data.expulsionDate)||data.expulsionDate>data.date))fail('Қайта қабылдау үшін оқудан шығару бұйрығының нөмірі мен дұрыс күні қажет.');return data;
}
const stmt=(db,sql,...args)=>db.prepare(sql).bind(...args),rows=async(db,sql,...args)=>(await stmt(db,sql,...args).all()).results,get=async(db,sql,...args)=>stmt(db,sql,...args).first();
function unpack(a,r){return {...JSON.parse(a.payload),id:a.id,ownerId:a.owner_id,number:a.number,status:a.status,version:a.version,createdAt:a.created_at,updatedAt:a.updated_at,review:r?JSON.parse(r.payload):null};}
function isStaff(user){if(user.role!=='staff')fail('Бұл әрекет тек маманға қолжетімді.',403);}
async function userFor(request,db){
 const id=request.headers.get('oai-authenticated-user-id');if(!id)fail('Жалғастыру үшін аккаунтыңызға кіріңіз.',401);
 const email=request.headers.get('oai-authenticated-user-email')||'';let name=request.headers.get('oai-authenticated-user-full-name')||email.split('@')[0]||'Пайдаланушы';
 if(request.headers.get('oai-authenticated-user-full-name-encoding')==='percent-encoded-utf-8'){try{name=decodeURIComponent(name);}catch{}}
 await stmt(db,'INSERT INTO users(id,email,name,created_at) VALUES(?,?,?,?) ON CONFLICT(id) DO UPDATE SET email=excluded.email',id,email,name,now()).run();
 const user=await get(db,'SELECT * FROM users WHERE id=?',id);user.profile=JSON.parse(user.profile);return user;
}
async function loadApp(db,user,id){const a=await get(db,'SELECT * FROM applications WHERE id=?',required(id,80));if(!a)fail('Өтініш табылмады.',404);if(user.role!=='staff'&&a.owner_id!==user.id)fail('Бұл өтініш сізге тиесілі емес.',403);return a;}
function versionCheck(a,d){if(a.version!==d.version)fail('Жазба басқа құрылғыда өзгерді. Жаңартып, қайта ашыңыз.',409);}
async function mutate(db,a,user,{status=a.status,payload=JSON.parse(a.payload),action,review,order,checkDuplicate=false}){
 const event=uid(),time=now();
 const guard=checkDuplicate?" AND NOT EXISTS(SELECT 1 FROM applications other WHERE other.id<>? AND other.owner_id=? AND json_extract(other.payload,'$.studentCode')=? AND json_extract(other.payload,'$.type')=? AND other.status IN ('new','review','approved'))":'';
 const batch=[stmt(db,'UPDATE applications SET status=?,payload=?,version=version+1,last_event=?,updated_at=? WHERE id=? AND version=?'+guard,status,JSON.stringify(payload),event,time,a.id,a.version,...(checkDuplicate?[a.id,a.owner_id,payload.studentCode,payload.type]:[])),stmt(db,'INSERT INTO audit_events(id,application_id,user_id,action,created_at) SELECT ?,?,?,?,? WHERE EXISTS(SELECT 1 FROM applications WHERE id=? AND last_event=?)',event,a.id,user.id,action,time,a.id,event)];
 if(review)batch.push(stmt(db,'INSERT INTO reviews(application_id,reviewer_id,payload,updated_at) SELECT ?,?,?,? WHERE EXISTS(SELECT 1 FROM applications WHERE id=? AND last_event=?) ON CONFLICT(application_id) DO UPDATE SET reviewer_id=excluded.reviewer_id,payload=excluded.payload,updated_at=excluded.updated_at',a.id,user.id,JSON.stringify(review),time,a.id,event));
 if(order)batch.push(stmt(db,'INSERT INTO orders(id,application_id,number,payload,issued_by,created_at) SELECT ?,?,?,?,?,? WHERE EXISTS(SELECT 1 FROM applications WHERE id=? AND last_event=?)',order.id,a.id,order.number,JSON.stringify(order),user.id,time,a.id,event));
 const results=await db.batch(batch);if(results[0].meta.changes!==1)fail(checkDuplicate?'Өтініш басқа құрылғыда өзгерген немесе осы түрдегі белсенді өтініш бар. Бетті жаңартыңыз.':'Басқа құрылғыдағы өзгеріс анықталды. Өтінішті қайта ашыңыз.',409);return {id:a.id,version:a.version+1};
}
export async function action(request,env,body){
 const db=env.DB.withSession?env.DB.withSession('first-primary'):env.DB,user=await userFor(request,db),d=body.data||{};
 switch(body.action){
 case 'snapshot':{
  const filter=user.role==='staff'?'':' WHERE owner_id=?',args=user.role==='staff'?[]:[user.id];
  const applications=await rows(db,'SELECT * FROM applications'+filter+' ORDER BY created_at DESC',...args),reviews=await rows(db,'SELECT r.* FROM reviews r JOIN applications a ON r.application_id=a.id'+(user.role==='staff'?'':' WHERE a.owner_id=?'),...args);
  const orders=await rows(db,'SELECT o.payload FROM orders o JOIN applications a ON o.application_id=a.id'+(user.role==='staff'?'':' WHERE a.owner_id=?')+' ORDER BY o.created_at DESC',...args);
  const activity=await rows(db,'SELECT e.id,e.application_id AS applicationId,e.action AS text,e.created_at AS time,u.name AS actor FROM audit_events e JOIN users u ON u.id=e.user_id LEFT JOIN applications a ON a.id=e.application_id'+(user.role==='staff'?'':' WHERE a.owner_id=?')+' ORDER BY e.created_at DESC LIMIT 30',...args);
  return {user,applications:applications.map(a=>unpack(a,reviews.find(r=>r.application_id===a.id))),orders:orders.map(o=>JSON.parse(o.payload)),activity,people:user.role==='staff'?await rows(db,'SELECT id,name,role,created_at FROM users ORDER BY name'):[],programs:PROGRAMS,statuses:STATUSES,documents:DOCUMENTS,today:today(),setupAvailable:!(await get(db,'SELECT id FROM owner_setup WHERE id=1'))};
 }
 case 'profile.save':{
  const name=required(d.name,100),profile={studentCode:text(d.studentCode||'',30),phone:text(d.phone||'',30),group:text(d.group||'',30)};if(name.length<3)fail('Толық аты-жөніңізді енгізіңіз.');await stmt(db,'UPDATE users SET name=?,profile=? WHERE id=?',name,JSON.stringify(profile),user.id).run();return {saved:true};
 }
 case 'owner.claim':{
  if(!env.SETUP_KEY||d.key!==env.SETUP_KEY)fail('Маманның белсендіру коды қате.',403);if(await get(db,'SELECT id FROM owner_setup WHERE id=1'))fail('Маман кабинеті бұрын белсендірілген.',409);
  await db.batch([stmt(db,'INSERT INTO owner_setup(id,user_id,claimed_at) VALUES(1,?,?)',user.id,now()),stmt(db,"UPDATE users SET role='staff' WHERE id=? AND EXISTS(SELECT 1 FROM owner_setup WHERE id=1 AND user_id=?)",user.id,user.id)]);return {role:'staff'};
 }
 case 'application.create':{
  const payload=validateApplication(d),owner=user.role==='staff'&&d.ownerId?required(d.ownerId,200):user.id;if(!await get(db,'SELECT id FROM users WHERE id=?',owner))fail('Пайдаланушы табылмады.');
  const id=uid(),time=now(),number='ӨТ-'+today().replaceAll('-','').slice(2)+'-'+id.slice(0,6).toUpperCase(),event=uid();
  const out=await db.batch([stmt(db,"INSERT INTO applications(id,owner_id,number,status,payload,last_event,created_at,updated_at) SELECT ?,?,?,'new',?,?,?,? WHERE NOT EXISTS(SELECT 1 FROM applications WHERE owner_id=? AND json_extract(payload,'$.studentCode')=? AND json_extract(payload,'$.type')=? AND status IN ('new','review','approved'))",id,owner,number,JSON.stringify(payload),event,time,time,owner,payload.studentCode,payload.type),stmt(db,'INSERT INTO audit_events(id,application_id,user_id,action,created_at) SELECT ?,?,?,?,? WHERE EXISTS(SELECT 1 FROM applications WHERE id=?)',event,id,user.id,number+': жаңа өтініш тіркелді',time,id)]);if(out[0].meta.changes!==1)fail('Бұл студенттің осы түрдегі аяқталмаған өтініші бар.',409);return {id};
 }
 case 'application.update':{
  const a=await loadApp(db,user,d.id);versionCheck(a,d);if(a.status!=='new')fail('Тек жаңа өтінішті өңдеуге болады.',409);return mutate(db,a,user,{payload:validateApplication(d),checkDuplicate:true,action:a.number+': мәліметтер жаңартылды'});
 }
 case 'review.save':{
  isStaff(user);const a=await loadApp(db,user,d.id);versionCheck(a,d);if(!['new','review'].includes(a.status))fail('Тексеру аяқталған өтініш өзгертілмейді.',409);
  if(!Array.isArray(d.documents)||d.documents.length!==DOCUMENTS.length||!d.documents.every(v=>typeof v==='boolean')||!Array.isArray(d.courses))fail('Тексеру мәліметтері дұрыс емес.');
  const courses=d.courses.map(c=>({code:required(c.code,20),name:required(c.name,120),required:Number(c.required),earned:Number(c.earned)})),difference=calculateDifference(courses);
  const review={documents:d.documents,courses,difference,planAgreed:!!d.planAgreed,note:text(d.note||'',1000),reviewedBy:user.name,reviewedAt:now()};return mutate(db,a,user,{status:'review',review,action:a.number+': академиялық айырма тексерілді ('+difference+' кредит)'});
 }
 case 'application.decide':{
  isStaff(user);const a=await loadApp(db,user,d.id);versionCheck(a,d);if(!['new','review'].includes(a.status))fail('Өтініш бойынша шешім қабылданған.',409);if(!['approved','rejected'].includes(d.decision))fail('Шешім түрі қате.');const note=text(d.note||'',1000);
  if(d.decision==='approved'){const row=await get(db,'SELECT payload FROM reviews WHERE application_id=?',a.id);if(!row)fail('Алдымен академиялық айырманы тексеріңіз.');const r=JSON.parse(row.payload);if(!r.documents.every(Boolean))fail('Барлық қажетті құжатты тексеріңіз.');if(calculateDifference(r.courses)>0&&!r.planAgreed)fail('Академиялық айырманы өтеу жоспарын келісіңіз.');}else if(note.length<5)fail('Қабылдамау себебін кемінде 5 таңбамен жазыңыз.');
  const payload=JSON.parse(a.payload);payload.decisionNote=note;payload.decidedBy=user.name;return mutate(db,a,user,{status:d.decision,payload,action:a.number+': '+STATUSES[d.decision]+(note?' — '+note:'')});
 }
 case 'order.issue':{
  isStaff(user);const a=await loadApp(db,user,d.id);versionCheck(a,d);if(a.status!=='approved')fail('Бұйрық тек мақұлданған өтінішке жасалады.',409);
  const p=JSON.parse(a.payload),r=JSON.parse((await get(db,'SELECT payload FROM reviews WHERE application_id=?',a.id)).payload),id=uid(),order={id,applicationId:a.id,applicationNumber:a.number,number:'Б-'+today().slice(0,4)+'-'+id.slice(0,6).toUpperCase(),date:today(),name:p.name,studentCode:p.studentCode,type:p.type,program:p.program,target:p.target,year:p.year,group:p.group,difference:calculateDifference(r.courses),signedBy:user.name};await mutate(db,a,user,{status:'completed',order,action:order.number+': бұйрық жобасы жасалды'});return order;
 }
 default:fail('Белгісіз әрекет.',404);
 }
}
const headers={'X-Content-Type-Options':'nosniff','Referrer-Policy':'same-origin','Cache-Control':'no-store','Content-Security-Policy':"default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'"};
export async function handle(request,env,assets={}){
 const url=new URL(request.url);try{
  if(url.pathname==='/health')return Response.json({service:'qadam-student-office',version:'1.0.0'},{headers});
  if(url.pathname==='/api'){
   if(request.method!=='POST')fail('POST әдісін пайдаланыңыз.',405);if(request.headers.get('origin')&&request.headers.get('origin')!==url.origin)fail('Сұрау көзі сәйкес емес.',403);if(!request.headers.get('content-type')?.startsWith('application/json'))fail('JSON форматы қажет.',415);
   const reader=request.body?.getReader();let chunks=[],size=0;if(reader){for(;;){const {value,done}=await reader.read();if(done)break;size+=value.length;if(size>65536){await reader.cancel();fail('Сұрау тым үлкен.',413);}chunks.push(value);}}
   let body;try{const bytes=new Uint8Array(size);let pos=0;for(const c of chunks){bytes.set(c,pos);pos+=c.length;}body=JSON.parse(new TextDecoder().decode(bytes));}catch{fail('JSON деректері қате.');}
   if(!body||typeof body.action!=='string'||!body.data||typeof body.data!=='object'||Array.isArray(body.data))fail('Сұрау құрылымы қате.');return Response.json({ok:true,data:await action(request,env,body)},{headers});
  }
  if(!['GET','HEAD'].includes(request.method))fail('Әдіске рұқсат жоқ.',405);const asset=assets[url.pathname==='/'?'/index.html':url.pathname];if(!asset)fail('Бет табылмады.',404);return new Response(request.method==='HEAD'?null:asset.body,{headers:{...headers,'Content-Type':asset.type,'Cache-Control':'no-cache'}});
 }catch(error){const status=error.status||(/UNIQUE constraint/.test(error.message)?409:500);if(status===500)console.error('Qadam API failure:',error.message);return Response.json({ok:false,error:status===500?'Сервер қатесі. Кейінірек қайталап көріңіз.':status===409&&!error.status?'Жазба бұрын сақталған. Бетті жаңартыңыз.':error.message},{status,headers});}
}
export default {fetch(request,env){return handle(request,env,ASSETS);}};
