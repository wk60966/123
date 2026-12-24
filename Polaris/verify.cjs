const fs=require('fs'),vm=require('vm'),assert=require('node:assert/strict');
const {createCanvas,loadImage,GlobalFonts}=require('@napi-rs/canvas');
const html=fs.readFileSync('Polaris-100.html','utf8');
const lib=JSON.parse(html.split('id="data" type="application/json">')[1].split('</script>')[0]);
const script=html.split('<script>\n')[1].split('</script>')[0];
new vm.Script(script);
const code=script.slice('(()=>{\n'.length,-'\n})();\n'.length);
class Element{
 constructor(tagName){this.tagName=tagName;this.children=[];this.style={setProperty(){}};this.classList={toggle(){},add(){},remove(){},contains(){return false}}}
 append(n){n.parentElement=this;this.children.push(n)}
 replaceChildren(){this.children=[]}
 click(){if(!this.disabled)this.onclick?.()}
}
(async()=>{
 const nodes=Object.fromEntries(Array.from(html.matchAll(/<(\w+)[^>]* id="(\w+)"/g),m=>[m[2],new Element(m[1])]));
 nodes.data.textContent=JSON.stringify(lib);nodes.seed.textContent='null';nodes.screen=createCanvas(1600,900);
 nodes.screen.style={};nodes.screen.setPointerCapture=()=>{};nodes.screen.getBoundingClientRect=()=>({left:0,top:0,width:1280,height:720});
 const document={createElement:t=>t==='canvas'?createCanvas(128,72):new Element(t),getElementById:id=>nodes[id],documentElement:new Element(),body:new Element(),addEventListener(){}};
 const box={TextEncoder,Blob,document,window:{addEventListener(){}},matchMedia:()=>({matches:false}),requestAnimationFrame(){},clearTimeout(){},setTimeout(){},console,assert};
 const env=vm.createContext(box);
 const run=js=>vm.runInContext(js,env);
 run(code);
 for(const item of Object.values(lib))for(const src of [item.img,item.plate].filter(Boolean)){
  const im=await loadImage(src);
  run('pool').set(src,im);
 }
 const dir=process.argv[2]||'.polaris-check';
 fs.mkdirSync(dir,{recursive:true});
 const draw=()=>run('paint(ctx,s,{u:.27,t:4.32,still:false,now:new Date(2026,11,24,18,30,10),demo:-1,compare:-1,mx:0,my:0})');
 run('runClock(100);assert.equal(ids.length,8);assert.ok(ok(asset(art.winter.img)));assert.equal(sample(s.keys,.5).X,-4);assert.equal(sample(s.keys,.25).X,-2);assert.equal(parseDoc(s).paths.length,s.paths.length);assert.equal(panelValue({Mode:"world",Value:"180"},new Date("2026-03-01T22:22:05Z")),"01:22:05")');
 draw();fs.writeFileSync(dir+'/preview.jpg',nodes.screen.toBuffer('image/jpeg',96));
 for(let name of Object.keys(lib)){
  run('pickScene("'+name+'");refresh();runClock(500);analyze()');
  for(let f=0;f<5;f++){run('s.face='+f);draw()}
 }
 run('for(let i=0;i<5;i++){tab=i;refresh()}seek(0);drawToggle();stage.onpointerdown({clientX:440,clientY:120});stage.onpointermove({clientX:502,clientY:216});stage.onpointerup();assert.equal(s.paths.length,11);$("undo").click();assert.equal(s.paths.length,10);$("redo").click();assert.equal(s.paths.length,11);tab=2;refresh()');
 for(let i=0;i<12;i++)run('side.children[2].children['+i+'].click()');
 run('assert.equal(s.tiles.length,12);for(let i=0;i<12;i++){sel=i;refresh();assert.equal(typeof panelValue(s.tiles[i],new Date()),"string")}');
 draw();
 run('s=preset();s.tiles=[{Mode:"event",Title:"До 2027 года",Value:"2026-12-31T21:00:00Z",X:1020,Y:600,Size:28,Color:"#fff2d6"}];s.seconds=true;');
 const blob=run('zip([["scene.json",new TextEncoder().encode(JSON.stringify(windows(s,false)))]])');
 fs.writeFileSync(dir+'/Polaris.nrst',Buffer.from(await blob.arrayBuffer()));
 fs.writeFileSync(dir+'/North.polaris',run('JSON.stringify(s)'));
 run('s.tree=true;s.settle=true;s.rotate=true;touches.push({x:35,y:55,age:.14});for(let i=0;i<4;i++){s.fire=true;s.aurora=78;paint(ctx,s,{u:.33,t:3,still:false,now:new Date(),demo:i*2,compare:i===0?.3:-1,mx:0,my:0})}');
 fs.writeFileSync(dir+'/finale.jpg',nodes.screen.toBuffer('image/jpeg',96));
 console.log('Canvas tests OK: 8 backgrounds x 5 clocks, 12 panels, 5 tabs, path, undo, redo, analysis, fireworks and NRST.');
})().catch(err=>{console.error(String(err.stack).slice(-1200));process.exitCode=1});
