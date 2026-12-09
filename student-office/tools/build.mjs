import {readFileSync,writeFileSync,mkdirSync,readdirSync} from 'node:fs';
import {resolve,join,extname} from 'node:path';
const root=resolve(import.meta.dirname,'..'),assets={};
const types={'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.css':'text/css; charset=utf-8','.svg':'image/svg+xml','.webmanifest':'application/manifest+json'};
function walk(dir,prefix=''){for(const f of readdirSync(dir,{withFileTypes:true})){const name=join(dir,f.name),url=prefix+'/'+f.name;if(f.isDirectory())walk(name,url);else assets[url]={body:readFileSync(name,'utf8'),type:types[extname(name)]||'text/plain; charset=utf-8'};}}
walk(join(root,'web'));mkdirSync(join(root,'dist/server'),{recursive:true});mkdirSync(join(root,'dist/.openai'),{recursive:true});
writeFileSync(join(root,'dist/server/index.js'),'const ASSETS='+JSON.stringify(assets)+';\n'+readFileSync(join(root,'worker.mjs'),'utf8'));
writeFileSync(join(root,'dist/.openai/hosting.json'),readFileSync(join(root,'.openai/hosting.json')));
console.log('Built Qadam worker with '+Object.keys(assets).length+' web assets.');
