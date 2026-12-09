'use strict';
const assert=require('node:assert/strict');
const {spawn}=require('node:child_process');
const path=require('node:path');
const root=path.resolve(__dirname,'..'),base='http://127.0.0.1:4174';
const child=spawn(process.execPath,[path.join(root,'server.js')],{cwd:root,env:{...process.env,PORT:'4174',STUDENT_OFFICE_CONFIG:path.join(root,'.test','config.json')},windowsHide:true,stdio:['ignore','pipe','pipe']});
child.stderr.on('data',b=>process.stderr.write(b));
const ready=new Promise((resolve,reject)=>{child.stdout.once('data',resolve);child.once('error',reject);child.once('exit',code=>reject(Error('Server exit '+code)));});
let checks=0,cookie='',lastCookie='';
function check(value,message){assert.ok(value,message);checks++;console.log('PASS '+message);}
async function call(action,data={},status=200){const r=await fetch(base+'/api',{method:'POST',headers:{'Content-Type':'application/json',Cookie:cookie},body:JSON.stringify({action,data})});const j=await r.json();lastCookie=r.headers.get('set-cookie')||'';if(lastCookie)cookie=lastCookie.split(';')[0];assert.equal(r.status,status,JSON.stringify(j));return j.data;}
const snap=()=>call('snapshot');
(async()=>{try{
 await ready;
 await call('snapshot',{},401);check(true,'authentication required');
 const credentials={Username:'test_'+Date.now(),Password:'Test-password-2026',ConfirmPassword:'Test-password-2026',FullName:'Тест маманы'};
 await call('auth.register',{...credentials,Password:'short',ConfirmPassword:'short'},400);
 const auth=await call('auth.register',credentials);check(auth.user.UserID>0&&!auth.token&&lastCookie.includes('HttpOnly')&&lastCookie.includes('SameSite=Strict'),'registration and protected session cookie');
 await call('auth.register',credentials,409);check(true,'duplicate account rejected');
 const loggedCookie=cookie;
 await call('auth.logout');cookie=loggedCookie;await call('snapshot',{},401);check(true,'logout revokes session');
 await call('auth.login',{...credentials,Password:'wrong'},401);await call('auth.login',credentials);check(true,'password checked and valid login works');
 let db=await snap();check(db.meta.database==='StudentTransferTest_7Week','isolated SQL database');
 function stats(d){assert.equal(d.stats.Students,d.students.filter(s=>!s.IsDeleted).length);assert.equal(d.stats.Reviewing,d.applications.filter(a=>a.Status==='Қарастырылуда').length);assert.equal(d.stats.Approved,d.applications.filter(a=>a.Status==='Мақұлданды').length);assert.equal(d.stats.Transfers,d.applications.filter(a=>!a.TypeName.includes('қалпына')).length);assert.equal(d.stats.Restorations,d.applications.filter(a=>a.TypeName.includes('қалпына')).length);}
 stats(db);check(true,'five SQL counters agree with stored records');
 const group=db.groups[0],type=db.types[0].TypeID;
 const values={FirstName:'Тексеру',LastName:'Оқу мысалы',IIN:'000'+Date.now().toString().slice(-9),BirthDate:'2005-05-12',SpecialtyID:group.SpecialtyID,GroupID:group.GroupID,Course:3,StudyStatus:'Оқиды',Email:'test@example.com',Phone:''};
 await call('student.create',{...values,IIN:'bad'},400);await call('student.create',{...values,Course:7},400);await call('student.create',{...values,BirthDate:'2099-01-01'},400);check(true,'student field validation');
 const otherGroup=db.groups.find(g=>g.SpecialtyID!==group.SpecialtyID);if(otherGroup){await call('student.create',{...values,GroupID:otherGroup.GroupID},400);check(true,'group must match specialty');}
 const id=(await call('student.create',values)).id;await call('student.create',values,409);db=await snap();let student=db.students.find(s=>s.StudentID===id);check(student.IIN===values.IIN&&student.GroupName===group.GroupName&&student.Course===3,'student fields persist in SQL');
 await call('student.update',{...values,StudentID:id,Version:student.Version,Course:4});await call('student.update',{...values,StudentID:id,Version:student.Version},409);db=await snap();student=db.students.find(s=>s.StudentID===id);check(student.Course===4,'editing and stale edit protection');
 const appValues={StudentID:id,TypeID:type,ApplicationDate:db.meta.today,Reason:'Оқу жобасын тексеру себебі',EmployeeID:999999,
 RecipientUniversity:'Тест университеті',RecipientPosition:'Мектеп деканы',RecipientName:'Тест басшысы',StudentPhone:'+7 700 000 00 01',StudentEmail:'test@example.com',StudentAddress:'Тест қаласы, Үлгі көшесі, 1',
 SourceUniversity:'Тест университеті',SourceFaculty:student.FacultyName,SourceSpecialty:student.SpecialtyName,SourceCourse:4,SourceGroup:student.GroupName,
 TargetUniversity:'Тест университеті',TargetFaculty:'Тест факультеті',TargetSpecialty:'Басқа оқу бағдарламасы',TargetCourse:4,TargetGroup:'ТЕСТ-26',StudyLanguage:'Қазақша',FundingType:'Ақылы',Attachments:'Транскрипт көшірмесі\nЖеке куәлік көшірмесі'};
 await call('application.create',{...appValues,RecipientName:''},400);
 await call('application.create',{...appValues,StudentPhone:'123'},400);
 await call('application.create',{...appValues,TargetCourse:9},400);
 await call('application.create',{...appValues,TargetSpecialty:student.SpecialtyName},400);
 await call('application.create',{...appValues,TargetUniversity:'Басқа университет'},400);
 await call('application.create',{...appValues,RecipientUniversity:'Қате университет'},400);
 await call('application.create',{...appValues,FundingType:'Қате'},400);
 check(true,'application identity, study, contact and university validation');
 const legacy=db.applications.find(a=>!db.applicationDetails.some(d=>d.ApplicationID===a.ApplicationID));
 if(legacy){await call('application.document',{ApplicationID:legacy.ApplicationID},400);await call('application.status',{ApplicationID:legacy.ApplicationID,Version:legacy.Version,Status:'Мақұлданды'},400);check(true,'incomplete legacy requests cannot print or be approved');}
 await call('application.create',{...appValues,Reason:''},400);const appId=(await call('application.create',appValues)).id;await call('application.create',appValues,409);db=await snap();let application=db.applications.find(a=>a.ApplicationID===appId);check(application.Status==='Жаңа'&&application.Reason===appValues.Reason&&application.EmployeeID===auth.user.EmployeeID,'application fields and signed-in specialist stored');
 const details=db.applicationDetails.find(a=>a.ApplicationID===appId);check(details.StudentIIN===values.IIN&&details.TargetUniversity===appValues.TargetUniversity&&details.Attachments===appValues.Attachments,'full details and identity persisted');
 const doc=await call('application.document',{ApplicationID:appId});check(doc.text.includes(appValues.RecipientName)&&doc.text.includes(appValues.Attachments)&&doc.text.includes(values.IIN)&&doc.text.includes('Студенттің қолы'),'print document contains saved identity, recipient, attachments and signature');
 await call('application.update',{...appValues,ApplicationID:appId,Version:application.Version,Reason:'Толықтырылған өтініш себебі'});
 await call('application.update',{...appValues,ApplicationID:appId,Version:application.Version},409);
 db=await snap();application=db.applications.find(a=>a.ApplicationID===appId);check(application.Reason==='Толықтырылған өтініш себебі','application edit and stale update protection');
 const restoreType=db.types.find(t=>t.TypeName.includes('қалпына')).TypeID;
 const restore={...appValues,TypeID:restoreType,PreviousOrderNumber:'ТЕСТ-01',PreviousOrderDate:'2025-06-01',ExpulsionReason:'Өз өтініші бойынша'};
 await call('application.create',{...restore,PreviousOrderNumber:''},400);await call('application.create',{...restore,PreviousOrderDate:'2099-01-01'},400);
 const restoreId=(await call('application.create',restore)).id;
 const restoreDoc=await call('application.document',{ApplicationID:restoreId});check(restoreDoc.text.includes('оқуға қайта қабылдауыңызды')&&restoreDoc.text.includes('ТЕСТ-01'),'restoration has required order and correct printed wording');
 for(const t of db.types.filter(t=>t.TypeName.includes('университет'))){
  await call('application.create',{...appValues,TypeID:t.TypeID},400);
  const incoming=t.TypeName.includes('университеттен');
  const transfer={...appValues,TypeID:t.TypeID,SourceUniversity:'Тест бастапқы университеті',TargetUniversity:'Тест қабылдайтын университеті',RecipientUniversity:incoming?'Тест қабылдайтын университеті':'Тест бастапқы университеті'};
  const transferId=(await call('application.create',transfer)).id;const transferDoc=await call('application.document',{ApplicationID:transferId});check(transferDoc.details.RecipientUniversity===transfer.RecipientUniversity,'external transfer direction and recipient: '+t.TypeName);
 }
 check(db.recipientOffices.length===6&&new Set(db.recipientOffices.map(o=>o.Id)).size===6,'AIU directory has five schools and the pedagogical institute');
 const aiuValues={...appValues,ApplicationID:appId,RecipientUniversity:db.applicationDefaults.University,SourceUniversity:db.applicationDefaults.University,TargetUniversity:db.applicationDefaults.University};
 await call('application.update',{...aiuValues,Version:application.Version,RecipientOfficeID:'missing'},400);
 await call('application.update',{...appValues,ApplicationID:appId,Version:application.Version,RecipientOfficeID:'economics'},400);
 check(true,'unknown office and AIU dean for another university rejected');
 for(const office of db.recipientOffices){
  await call('application.update',{...aiuValues,Version:application.Version,RecipientOfficeID:office.Id,RecipientName:'Қате жіберілген аты',RecipientPosition:'Қате лауазым'});
  db=await snap();application=db.applications.find(a=>a.ApplicationID===appId);
  const selected=await call('application.document',{ApplicationID:appId});
  check(selected.details.RecipientName===office.Name&&selected.details.RecipientPosition===office.Position&&selected.text.includes(office.Name)&&selected.text.includes(office.Position),'selected office is canonical, saved and printed: '+office.Id);
 }
 const oldVersion=application.Version;
 await call('application.status',{ApplicationID:appId,Version:application.Version,Status:'Қарастырылуда'});await call('application.status',{ApplicationID:appId,Version:oldVersion,Status:'Мақұлданды'},409);db=await snap();stats(db);application=db.applications.find(a=>a.ApplicationID===appId);check(application.Status==='Қарастырылуда','review status and counter update');
 await call('application.status',{ApplicationID:appId,Version:application.Version,Status:'Қабылданбады',Comment:''},400);
 await call('application.status',{ApplicationID:appId,Version:application.Version,Status:'Қабылданбады',Comment:'Құжаттар толық емес'});db=await snap();application=db.applications.find(a=>a.ApplicationID===appId);check(application.Status==='Қабылданбады','rejection requires a reason');
 await call('application.status',{ApplicationID:appId,Version:application.Version,Status:'Мақұлданды',Comment:'Мәліметтер тексерілді'});db=await snap();stats(db);check(db.decisions.filter(d=>d.ApplicationID===appId).length===3&&db.decisions.filter(d=>d.ApplicationID===appId).every(d=>d.EmployeeID===auth.user.EmployeeID),'decision history records signed-in specialist');
 application=db.applications.find(a=>a.ApplicationID===appId);
 await call('application.update',{...appValues,ApplicationID:appId,Version:application.Version},409);check(true,'completed applications protected against edits');
 const identityDocument=(await call('application.document',{ApplicationID:appId})).text;
 student=db.students.find(s=>s.StudentID===id);await call('student.update',{...values,StudentID:id,Version:student.Version,LastName:'Өзгерген аты',Course:4});
 db=await snap();student=db.students.find(s=>s.StudentID===id);check((await call('application.document',{ApplicationID:appId})).text===identityDocument,'printed identity remains stable after student changes');
 const before=db.stats.Students;await call('student.delete',{StudentID:id,Version:student.Version});db=await snap();stats(db);student=db.students.find(s=>s.StudentID===id);application=db.applications.find(a=>a.ApplicationID===appId);check(student.IsDeleted&&db.stats.Students===before-1&&application.StudentDeleted,'deletion preserves linked applications');
 await call('application.create',appValues,400);await call('application.status',{ApplicationID:appId,Version:application.Version,Status:'Жаңа'},400);
 await call('student.restore',{StudentID:id,Version:student.Version});db=await snap();stats(db);check(!db.students.find(s=>s.StudentID===id).IsDeleted&&db.stats.Students===before,'student restoration');
 const r=await fetch(base+'/api',{method:'POST',headers:{'Content-Type':'application/json',Origin:'https://example.com'},body:'{}'});check(r.status===403,'cross-origin request blocked');
 check((await fetch(base+'/config.json')).status===404,'configuration is private');
 check((await fetch(base)).status===200,'web page served');
 await call('auth.logout');await call('snapshot',{},401);check(true,'signed-out data inaccessible');
 console.log('\n'+checks+' checks passed. Original database unchanged.');
 }catch(e){console.error(e);process.exitCode=1;}finally{child.kill();}
})();
