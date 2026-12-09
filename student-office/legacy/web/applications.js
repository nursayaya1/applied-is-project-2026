'use strict';
function applicationKind(name=''){
 if(name.toLowerCase().includes('қалпына'))return 'restoration';
 if(name.toLowerCase().includes('мамандық'))return 'internal';
 return name.toLowerCase().includes('университеттен')?'incoming':'outgoing';
}
function applicationDetails(id){return db.applicationDetails.find(d=>d.ApplicationID===id);}
function normalizedSchool(value=''){return value.trim().replace(/\s+/g,' ').toLocaleLowerCase();}
function isAiu(university){return normalizedSchool(university)===normalizedSchool(db.applicationDefaults.University);}
function recipientOfficeFor(university,faculty){
 if(!isAiu(university))return null;
 // Recognize the shorter department names already used in student records.
 const aliases={'ақпараттық технологиялар':'it','инженерия':'it','бизнес және экономика':'economics','экономика':'economics','педагогика':'pedagogy','гуманитарлық ғылымдар':'arts','өнер және гуманитарлық ғылымдар':'arts','жаратылыстану ғылымдары':'science','құқық':'law'};
 const name=normalizedSchool(faculty);
 return db.recipientOffices.find(o=>normalizedSchool(o.School)===name||o.Id===aliases[name])||null;
}
function syncFacultyInput(prefix,studentChanged){
 const input=$('#'+prefix+'Faculty'),choice=$('#'+prefix+'FacultyChoice'),university=$('#'+prefix+'University').value;
 const own=isAiu(university),universityChanged=input.dataset.university!==normalizedSchool(university);
 if(own&&(universityChanged||(studentChanged&&prefix==='Source')||choice.value!=='manual')){
  const office=recipientOfficeFor(university,input.value);
  choice.value=office?office.School:input.value?'manual':'';
 }
 choice.hidden=!own;choice.disabled=!own;choice.required=own;
 input.hidden=own&&choice.value!=='manual';input.required=!input.hidden;
 input.closest('.field').querySelector('label').htmlFor=own?choice.id:input.id;
 input.dataset.university=normalizedSchool(university);
}
function chooseApplicationFaculty(prefix){
 const input=$('#'+prefix+'Faculty'),choice=$('#'+prefix+'FacultyChoice');
 input.value=choice.value==='manual'?'':choice.value;
 syncApplicationForm();
 if(choice.value==='manual')input.focus();
}
function recipientCard(d){
 return `<section class="card" id="recipient-card"><h3 class="section-title">Өтінішті қарайтын басшы</h3>
 <p id="recipient-hint" class="form-hint"></p>
 <input type="hidden" id="RecipientUniversity" name="RecipientUniversity" value="${esc(d.RecipientUniversity)}">
 <input type="hidden" id="RecipientOfficeID" name="RecipientOfficeID">
 <div id="recipient-summary" class="recipient-summary" aria-live="polite"></div>
 <label class="recipient-toggle" id="recipient-manual-label" for="RecipientManual"><input type="checkbox" id="RecipientManual" aria-controls="recipient-manual-fields">Басшыны қолмен өзгерту</label>
 <div class="field-grid" id="recipient-manual-fields">${['RecipientPosition','RecipientName'].map(name=>{
  const f=db.applicationFields.find(f=>f.Name===name);
  return field(f.Label+' *',name,applicationInput(f,d[name]),true);
 }).join('')}</div><p id="recipient-manual-hint" class="form-hint"></p></section>`;
}
function syncRecipientOffice(){
 const form=$('.application-form'),kind=form.dataset.kind,prefix=kind==='outgoing'?'Source':'Target';
 const university=$('#'+prefix+'University').value,faculty=$('#'+prefix+'Faculty').value;
 $('#RecipientUniversity').value=university;
 const office=recipientOfficeFor(university,faculty),toggle=$('#RecipientManual');
 const context=JSON.stringify([kind,normalizedSchool(university),normalizedSchool(faculty)]);
 const first=form.dataset.recipientContext===undefined;
 const changed=!first&&form.dataset.recipientContext!==context;
 // Opening an existing request must preserve its saved addressee, even if the directory changed.
 if(first){
  const hasSavedRecipient=Boolean($('#RecipientName').value||$('#RecipientPosition').value);
  toggle.checked=hasSavedRecipient&&(!office||$('#RecipientName').value!==office.Name||$('#RecipientPosition').value!==office.Position);
 }else if(changed){
  toggle.checked=false;$('#RecipientName').value='';$('#RecipientPosition').value='';
 }
 const automatic=Boolean(office)&&!toggle.checked;
 $('#RecipientOfficeID').value=automatic?office.Id:'manual';
 if(automatic){$('#RecipientName').value=office.Name;$('#RecipientPosition').value=office.Position;}
 $('#recipient-manual-label').hidden=!office;
 $('#recipient-manual-fields').hidden=automatic;
 for(const name of ['RecipientName','RecipientPosition']){
  const input=$('#'+name);input.readOnly=false;input.required=!automatic;
 }
 $('#recipient-summary').innerHTML=`<span class="recipient-university">${esc(university||'Университет әлі көрсетілмеген')}</span>`+
  (automatic?`<strong>${esc(office.Name)}</strong><span>${esc(office.Position)}</span>`:'');
 $('#recipient-hint').textContent=kind==='outgoing'?'Қазіргі оқу орнындағы бөлім бойынша анықталады. Бұл басшының аты баспа өтінішінде көрсетіледі.':'Қабылдайтын бөлім бойынша анықталады. Бұл басшының аты баспа өтінішінде көрсетіледі.';
 $('#recipient-manual-hint').textContent=automatic?'':office?'Лауазымы мен аты-жөнін өзгертіп жазыңыз.':isAiu(university)?'Жоғарыдағы оқу мәліметтерінен AIU бөлімін таңдаңыз немесе басшыны осында қолмен жазыңыз.':'Осы университеттегі басшының лауазымы мен аты-жөнін жазыңыз.';
 form.dataset.recipientContext=context;
}
function applicationInput(f,value){
 const attr=`id="${f.Name}" name="${f.Name}" ${f.Required?'required':''}`;
 if(f.Name.endsWith('Faculty'))return `<select class="faculty-choice" id="${f.Name}Choice" hidden><option value="">Бөлімді таңдаңыз</option>${db.recipientOffices.map(o=>`<option value="${esc(o.School)}">${esc(o.School)}</option>`).join('')}<option value="manual">Тізімде жоқ — қолмен жазу</option></select><input class="faculty-custom" ${attr} maxlength="${f.Max}" value="${esc(value)}" aria-label="Бөлімнің толық атауы" placeholder="Бөлімнің толық атауын жазыңыз">`;
 const choices=f.Kind==='course'?['1','2','3','4','5','6']:f.Kind==='language'?['Қазақша','Орысша','Ағылшынша']:f.Kind==='funding'?['Ақылы','Мемлекеттік грант','Басқа грант']:null;
 if(choices)return `<select ${attr}><option value="">Таңдаңыз</option>${choices.map(v=>`<option value="${v}" ${v===String(value??'')?'selected':''}>${esc(v)}${f.Kind==='course'?'-курс':''}</option>`).join('')}</select>`;
 if(f.Kind==='textarea')return `<textarea ${attr} maxlength="${f.Max}">${esc(value)}</textarea>`;
 return `<input ${attr} type="${f.Kind==='date'?'date':f.Kind==='email'?'email':'text'}" maxlength="${f.Max}" value="${esc(value)}" ${f.Kind==='university'?'list="university-names"':''} ${f.Kind==='date'?`min="1900-01-01" max="${db.meta.today}"`:''} ${f.Name==='StudentPhone'?'autocomplete="tel" placeholder="+7 7XX XXX XX XX"':''}>`;
}
function applicationSection(section,initial){
 const source=section==='Қазіргі / бұрынғы оқу орны',target=section==='Ауысатын / қайта қабылданатын оқу орны';
 const id=source?'source-education':target?'target-education':section==='Қайта қабылдау деректері'?'restoration-fields':'';
 return `<section class="card" ${id?`id="${id}"`:''} ${id==='restoration-fields'?'hidden':''}><h3 class="section-title">${section}</h3>
 ${source||target?'<p class="education-hint form-hint"></p>':''}
 ${target?'<p id="internal-university" class="form-hint" hidden></p>':''}
 <div class="field-grid">${db.applicationFields.filter(f=>f.Section===section).map(f=>field(
  f.Kind==='university'?'Университет *':f.Name.endsWith('Faculty')?'Жоғары мектеп / институт / факультет *':f.Label+(f.Required?' *':''),
  f.Name,applicationInput(f,initial[f.Name]),f.Kind==='textarea'||f.Kind==='university'||f.Name==='StudentAddress'||f.Name.endsWith('Specialty')||f.Name.endsWith('Faculty')
 )).join('')}</div></section>`;
}
function applicationForm(id){
 const a=db.applications.find(a=>a.ApplicationID===id)||{},d=applicationDetails(id)||{},editing=Boolean(id);
 const sections=['Қазіргі / бұрынғы оқу орны','Ауысатын / қайта қабылданатын оқу орны','Қайта қабылдау деректері','Байланыс деректері','Қосымшалар'];
 return `<form data-form="application" class="application-form"><section class="card"><h3 class="section-title">Өтініш және студент</h3><div class="field-grid">
 ${field('Студент *','StudentID',`<select id="StudentID" name="StudentID" required ${editing?'disabled':''}><option value="">Студентті таңдаңыз</option>${options(db.students.filter(s=>!s.IsDeleted),'StudentID','FullName',a.StudentID)}</select>`,true)}
 ${field('Өтініш түрі *','TypeID',`<select id="TypeID" name="TypeID" required ${editing?'disabled':''}><option value="">Өтініш түрін таңдаңыз</option>${options(db.types,'TypeID','TypeName',a.TypeID)}</select>`,true)}
 ${field('Өтініш күні *','ApplicationDate',`<input type="date" id="ApplicationDate" name="ApplicationDate" required min="1900-01-01" max="${db.meta.today}" value="${esc(a.ApplicationDate||db.meta.today)}">`)}
 </div><div id="app-student-summary" class="student-summary"></div><p class="form-hint">* Міндетті өрістер. Университет пен бөлімді тізімнен таңдауға немесе қолмен жазуға болады.</p></section>
 <datalist id="university-names">${db.universities.map(u=>`<option value="${esc(u.UniversityName)}">${esc(u.City)}</option>`).join('')}</datalist>
 ${sections.map(section=>applicationSection(section,d)+(section==='Ауысатын / қайта қабылданатын оқу орны'?recipientCard(d):'')).join('')}
 <section class="card"><h3 class="section-title">Өтініш себебі</h3>${field('Себебін толық жазыңыз *','Reason',`<textarea id="Reason" name="Reason" required minlength="5" maxlength="500" placeholder="Неліктен ауысқыңыз немесе оқуға қайта қабылданғыңыз келеді?">${esc(a.Reason)}</textarea>`)}<p class="form-hint">Қоса берілетін құжаттардың атауын жоғарыда жазыңыз. Басып шығарылған өтінішке студент қол қояды.</p></section>
 <div class="form-error"></div><div class="form-actions">${button('close','Бас тарту',false)}<button type="submit" class="btn btn-primary">${editing?'Мәліметтерді сақтау':'Өтінішті тіркеу'}</button></div></form>`;
}
function syncApplicationForm(studentChanged=false){
 const form=$('.application-form');if(!form)return;
 const saved=applicationDetails(drawer.id);
 const student=db.students.find(s=>s.StudentID===Number($('#StudentID').value));
 const type=db.types.find(t=>t.TypeID===Number($('#TypeID').value));
 const kind=applicationKind(type?.TypeName);
 if(type&&!saved&&form.dataset.defaultKind!==kind){
  const university=$(kind==='incoming'||kind==='restoration'?'#TargetUniversity':'#SourceUniversity');
  if(!university.value)university.value=db.applicationDefaults.University;
 }
 if(type)form.dataset.defaultKind=kind;
 form.dataset.kind=kind;
 const internal=Boolean(type)&&kind==='internal';
 const targetUniversity=$('#TargetUniversity');targetUniversity.closest('.field').hidden=internal;
 if(internal)targetUniversity.value=$('#SourceUniversity').value;
 $('#internal-university').hidden=!internal;
 $('#internal-university').textContent='Университет: '+$('#SourceUniversity').value;
 if(studentChanged||(!saved&&!form.dataset.initialized)){
  const fill={StudentPhone:student?.Phone,StudentEmail:student?.Email,SourceFaculty:student?.FacultyName,SourceSpecialty:student?.SpecialtyName,SourceCourse:student?.Course,SourceGroup:student?.GroupName};
  for(const [key,value] of Object.entries(fill))$('#'+key).value=value??'';
 }
 const identity=saved?{FullName:saved.StudentName,IIN:saved.StudentIIN,BirthDate:saved.StudentBirthDate}:student;
 $('#app-student-summary').innerHTML=identity?detail([['Студент',identity.FullName],['ЖСН',identity.IIN],['Туған күні',date(identity.BirthDate)]])+(!identity.IIN||!identity.BirthDate?'<p class="warning">ЖСН мен туған күнін алдымен «Студенттер» бөлімінде толтырыңыз.</p>':''):'Студентті таңдағаннан кейін жеке деректері көрсетіледі.';
 const restore=Boolean(type)&&kind==='restoration';$('#restoration-fields').hidden=!restore;
 $('#source-education .section-title').textContent=restore?'Бұрын оқыған жері':'Қазір оқитын жері';
 $('#source-education .education-hint').textContent=restore?'Оқудан шыққанға дейінгі университет, бөлім және оқу мәліметтері.':'Студенттің қазіргі университеті, бөлімі және оқу мәліметтері.';
 $('#target-education .section-title').textContent=restore?'Қайта қабылданатын жері':internal?'Ауысатын бөлімі мен мамандығы':'Ауысатын оқу орны';
 $('#target-education .education-hint').textContent=restore?'Оқуды жалғастырғыңыз келетін университет пен бөлім.':internal?'Осы университетте ауысқыңыз келетін бөлім мен жаңа мамандық.':'Ауысқыңыз келетін университет пен ондағы бөлім.';
 for(const prefix of ['Source','Target'])syncFacultyInput(prefix,studentChanged);
 $('#restoration-fields').querySelectorAll('input,textarea').forEach(el=>{el.required=restore;el.disabled=!restore;});
 $('#PreviousOrderDate').max=$('#ApplicationDate').value||db.meta.today;
 syncRecipientOffice();
 $('#recipient-card').hidden=!type;
 form.dataset.initialized='true';
}
function applicationDetailContent(a){
 const d=applicationDetails(a.ApplicationID),editable=!a.StudentDeleted&&!['Мақұлданды','Қабылданбады'].includes(a.Status);
 const kind=applicationKind(a.TypeName);
 const sectionTitle=s=>s==='Қазіргі / бұрынғы оқу орны'?(kind==='restoration'?'Бұрын оқыған жері':'Қазір оқитын жері'):s==='Ауысатын / қайта қабылданатын оқу орны'?(kind==='restoration'?'Қайта қабылданатын жері':kind==='internal'?'Ауысатын бөлімі мен мамандығы':'Ауысатын оқу орны'):s==='Өтініш кімге арналған'?'Өтінішті қарайтын басшы':s;
 const controls=`<div class="application-tools">${editable?button('edit-application',d?'Мәліметтерді өңдеу':'Мәліметтерді толықтыру',false,`data-id="${a.ApplicationID}"`):''}${d?button('preview-application','Басып шығару',false,`data-id="${a.ApplicationID}"`):''}</div>`;
 const explanation=!d?'<div class="warning">Бұл өтініште толық мәліметтер жоқ. Басып шығару үшін университет пен оқу деректерін толтырыңыз.</div>':'';
 const locked=!editable&&!a.StudentDeleted?'<p class="form-hint">Деректерді өңдеу үшін мәртебесін «Жаңа» етіп өзгертіңіз.</p>':'';
 if(!d)return controls+explanation+locked;
 const sections=[...new Set(db.applicationFields.filter(f=>f.Name!=='Attachments').map(f=>f.Section))];
 return controls+locked+`<section class="card"><h3 class="section-title">Өтініштегі студент деректері</h3>${detail([['Аты-жөні',d.StudentName],['ЖСН',d.StudentIIN],['Туған күні',date(d.StudentBirthDate)]])}</section>`+
 sections.filter(s=>s!=='Қайта қабылдау деректері'||kind==='restoration').map(s=>`<section class="card"><h3 class="section-title">${sectionTitle(s)}</h3>${detail(db.applicationFields.filter(f=>f.Section===s).map(f=>[f.Kind==='university'?'Университет':f.Name.endsWith('Faculty')?'Жоғары мектеп / институт / факультет':f.Label,f.Kind==='date'?date(d[f.Name]):d[f.Name]]))}</section>`).join('')+
 `<section class="card"><h3 class="section-title">Қоса берілетін құжаттар</h3><p class="attachment-list">${esc(d.Attachments||'Көрсетілмеген')}</p></section>`;
}
async function previewApplication(id,trigger){
 trigger.disabled=true;
 try{
  const doc=await api('application.document',{ApplicationID:id});
  if(!db)return;
  close();drawer={kind:'print-application',id};
  let header=true;
  const html=doc.text.split(/\r?\n/).map(line=>{
   if(!line.trim()){header=false;return '';}
   return line.startsWith('ӨТІНІШ №')?`<h1>${esc(line)}</h1>`:`<p class="${header?'document-addressee':''}">${esc(line)}</p>`;
  }).join('');
  $('#print-root').innerHTML=`<article class="application-paper">${html}</article>`;
  $('#overlay-root').innerHTML=`<div class="overlay"><section class="drawer print-preview" role="dialog" aria-modal="true" aria-labelledby="drawer-title"><div class="drawer-header"><div><small>А4 · ӨТІНІШ</small><h2 id="drawer-title">Басып шығаруды алдын ала қарау</h2></div><button class="icon-button" data-action="close" aria-label="Жабу">×</button></div><div class="drawer-body"><div class="print-toolbar"><button class="btn btn-secondary" data-action="application" data-id="${id}">Өтінішке оралу</button><button class="btn btn-primary" data-action="print-document">Басып шығару / PDF</button></div><p class="form-hint">Келесі терезеде принтерді немесе «PDF ретінде сақтау» таңдаңыз.</p><article class="application-paper">${html}</article></div></section></div>`;
  document.body.style.overflow='hidden';$('.drawer button').focus();
 }catch(e){if(e.status===401)showAuth(e.message);else toast(e.message,true);}finally{trigger.disabled=false;}
}
