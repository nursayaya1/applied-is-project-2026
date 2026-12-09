'use strict';
const http=require('node:http');
const fs=require('node:fs');
const path=require('node:path');
const {spawn}=require('node:child_process');
const ROOT=__dirname,PORT=Number(process.env.PORT||4173),HOST='127.0.0.1';
const allowed=new Set(['auth.register','auth.login','auth.logout','snapshot','student.create','student.update','student.delete','student.restore','application.create','application.update','application.document','application.status']);
const mime={'.html':'text/html; charset=utf-8','.css':'text/css; charset=utf-8','.js':'text/javascript; charset=utf-8'};
const attempts=new Map();
function send(res,status,value){res.writeHead(status,{'Content-Type':'application/json; charset=utf-8','Cache-Control':'no-store'});res.end(JSON.stringify(value));}
function session(req){const entry=(req.headers.cookie||'').split(';').map(s=>s.trim()).find(s=>s.startsWith('office_session='));return entry?entry.slice(15):'';}
const server=http.createServer((req,res)=>{
 res.setHeader('X-Content-Type-Options','nosniff');res.setHeader('X-Frame-Options','DENY');res.setHeader('Referrer-Policy','same-origin');
 res.setHeader('Content-Security-Policy',"default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'");
 const hosts=[`${HOST}:${PORT}`,`localhost:${PORT}`];if(!hosts.includes(req.headers.host))return send(res,403,{error:'Forbidden host'});
 if(req.url==='/health'&&req.method==='GET')return send(res,200,{service:'student-office',version:'0.8.0'});
 if(req.url==='/api'&&req.method==='POST'){
  if(req.headers.origin&&!hosts.map(h=>'http://'+h).includes(req.headers.origin))return send(res,403,{error:'Forbidden origin'});
  if(!(req.headers['content-type']||'').startsWith('application/json'))return send(res,415,{error:'JSON required'});
  req.setEncoding('utf8');let raw='',size=0,ended=false;
  req.on('data',chunk=>{size+=Buffer.byteLength(chunk);if(size>32768){if(!ended)send(res,413,{error:'Request too large'});ended=true;}else raw+=chunk;});
  req.on('end',()=>{
   if(ended)return;let body;try{body=JSON.parse(raw);}catch{return send(res,400,{error:'Invalid JSON'});}
   if(!body||!allowed.has(body.action)||!body.data||typeof body.data!=='object'||Array.isArray(body.data))return send(res,400,{error:'Invalid request'});
   if(body.action==='auth.login'||body.action==='auth.register'){
    const key=req.socket.remoteAddress;const now=Date.now();let a=attempts.get(key);
    if(!a||now>a.until){a={count:0,until:now+300000};attempts.set(key,a);}if(++a.count>40)return send(res,429,{error:'Кіру әрекеті тым көп. Бірнеше минуттан кейін қайталаңыз.'});
   }
   const child=spawn(path.join(process.env.STUDENT_OFFICE_BIN||path.join(ROOT,'bin'),'StudentOffice.Api.exe'),[],{cwd:ROOT,windowsHide:true,stdio:['pipe','pipe','pipe']});
   child.stdout.setEncoding('utf8');child.stderr.setEncoding('utf8');let output='',finished=false;
   const finish=(status,value)=>{if(finished)return;finished=true;clearTimeout(timer);
    if(value.ok&&['auth.login','auth.register'].includes(body.action)){
     res.setHeader('Set-Cookie',`office_session=${value.data.token}; HttpOnly; SameSite=Strict; Path=/; Max-Age=28800`);delete value.data.token;
    }
    if(body.action==='auth.logout'||status===401&&!body.action.startsWith('auth.'))res.setHeader('Set-Cookie','office_session=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0');
    send(res,status,value);
   };
   const timer=setTimeout(()=>{child.kill();finish(504,{error:'Сервер жауабы кешікті. Қайта көріңіз.'});},30000);
   child.stdout.on('data',chunk=>output+=chunk);child.stderr.on('data',chunk=>console.error(chunk.trim()));child.stdin.on('error',()=>{});
   child.on('error',()=>finish(500,{error:'Қосымша жиналмаған. FIRST-SETUP.cmd файлын іске қосыңыз.'}));
   child.on('close',()=>{try{const value=JSON.parse(output.replace(/^\uFEFF/,''));finish(value.ok?200:value.status||500,value);}catch{finish(500,{error:'Деректерді оқу қатесі.'});}});
   child.stdin.end(JSON.stringify({action:body.action,data:body.data,session:session(req)}),'utf8');
  });return;
 }
 if(!['GET','HEAD'].includes(req.method))return send(res,405,{error:'Method not allowed'});
 const name=({'/':'index.html','/index.html':'index.html','/app.js':'app.js','/applications.js':'applications.js','/styles.css':'styles.css','/applications.css':'applications.css'})[req.url.split('?')[0]];
 if(!name)return send(res,404,{error:'Not found'});
 fs.readFile(path.join(ROOT,'web',name),(err,body)=>{if(err)return send(res,500,{error:'File unavailable'});res.writeHead(200,{'Content-Type':mime[path.extname(name)],'Cache-Control':'no-cache'});res.end(req.method==='HEAD'?undefined:body);});
});
server.requestTimeout=35000;server.headersTimeout=10000;
server.on('error',e=>{console.error(e.message);process.exitCode=1;});
server.listen(PORT,HOST,()=>console.log(`Student Office 0.8: http://${HOST}:${PORT}`));
