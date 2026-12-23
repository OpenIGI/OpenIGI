// Offline checks for controls and all local image, map and scene links.
process.chdir(__dirname);
const vm=require('vm'), fs=require('fs'), assert=require('assert');
for (const [file, count] of [['conditions.html',225],['cells.html',60],['exceptions.html',256]]) {
 const gallery=fs.readFileSync(file,'utf8');
 assert.equal((gallery.match(/<figure>/g)||[]).length,count);
 for (const [,path] of gallery.matchAll(/(?:href|src)="([^"]+)"/g)) assert.ok(fs.existsSync(path),path);
 console.log(file,count,'figures OK');
}
class E{
 constructor(text='',value=''){this.value=value;this.children=[];this.style={setProperty:(k,v)=>this.style[k]=v}}
 insertBefore(x){this.children.push(x)}
 setAttribute(k,v){this[k]=v}
 append(...arr){this.children.push(...arr)}
 add(x){if(!this.children.length)this.value=x.value;this.append(x)}
 replaceChildren(...arr){this.children=arr}
}
function check(file,tests){
 const dom={},get=id=>dom[id]??=new E()
 const sets=[100,50,0].map(set=>({dataset:{set}}));
 const document={getElementById:get,createElement:()=>new E(),querySelectorAll:s=>s==='[data-set]'?sets:get(s==='button'?'controls':'modes').children}
 const html=fs.readFileSync(file,'utf8');
 const seen=new Set(); function exists(path){if(!seen.has(path)){assert.ok(path&&fs.existsSync(path),path);seen.add(path)}}
 for(const [,p] of html.matchAll(/href="([^"]+)"/g)) exists(p);
 vm.runInNewContext(html.match(/<script>([\s\S]+?)<\/script>/)[1]+tests,{document,Image:E,Option:E,console,assert,exists,sets});
}
check('office.html',`
for(const cam of ['','desk']){
 $('view').value=cam;$('view').onchange();
 for(const button of $('modes').children){button.onclick();assert.equal(button['aria-pressed'],'true');
 for(const id of ['left','right'])exists($(id).src);
 assert.notEqual($('left').src,$('right').src);exists($('inspect').href);assert.equal($('grid').children.length,4)
 }
}
for(const button of sets){button.onclick();assert.equal($('wipe').style['--cut'],button.dataset.set+'%')}
$('reveal').oninput({target:{value:38}});assert.equal($('wipe').style['--cut'],'38%');
console.log(modes.length,'pairs per camera, split settings OK');
`);
check('report.html',`
assert.ok(el('title').textContent.includes('409_11_1'));
let n=0;
for(const m of el('mission').children){el('mission').value=m.value;changeMission();
 for(const p of el('pick').children){el('pick').value=p.value;show();
 for(const link of el('links').children)exists(link.href);
 for(const button of el('modes').children){button.onclick();n++;
 for(const f of [...el('frames').children,...el('maps').children])exists(f.children[1].href)}
 }}
console.log(n,'report pairs OK');assert.equal(n,4*data.length)
`);
check('terrain.html',`
for(const m of $('mission').children){$('mission').value=m.value;show();for(const b of $('controls').children){b.onclick();for(const f of $('views').children)exists(f.children[1].href)}}
console.log('Terrain checks OK')`);
check('campaign.html',`
assert.equal(data.length,9197);
let n=0;
for(const m of $('mission').children){$('mission').value=m.value;list();for(const k of $('key').children){
 $('key').value=k.value;show();n++;
 if(!$('source').hidden)exists($('source').href);
 for(const b of $('modes').children){b.onclick();for(const f of [...$('compare').children,...$('frame').children])exists(f.children[1].href)}
}}
assert.equal(n,9197);console.log(n,'campaign entries OK')`);
check('scenes.html',`
for(const m of $('mission').children){$('mission').value=m.value;show();exists($('blend').href);for(const b of $('modes').children){b.onclick();for(const f of $('pictures').children)exists(f.children[1].href)}}
console.log(data.length,'matched scenes OK')`);
check('focus.html',`
assert.equal(data.length,84);
assert.ok($('title').textContent.includes('208_03_1'));
let n=0,v=0,t=0;
for(const m of $('mission').children){
 $('mission').value=m.value;list();for(const k of $('key').children){
 $('key').value=k.value;camera();n++;
 for(const a of $('angle').children){
  $('angle').value=a.value;show();v++;
  for(const id of ['manifest','art','blend'])exists($(id).href);
  for(const b of $('modes').children){b.onclick();exists($('blend').href);t++;for(const f of $('figures').children)exists(f.children[1].href)}
 }
 }}
assert.equal(n,84);assert.equal(v,147);console.log(v,'close-up views and',t,'pairs OK')`);
