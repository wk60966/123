const stage=$('screen'),ctx=stage.getContext('2d'),side=$('controls'),seed=JSON.parse($('seed').textContent);
let s=seed?parseDoc(seed):preset(),tab=0,pen=false,compare=-1,drag=null,sel=0,layer=0,focusKey=0,frames=[],cursor=-1;
let reduce=matchMedia('(prefers-reduced-motion: reduce)').matches,playing=!reduce,elapsed=0,previous=0,drawn=0,demo=-1,loading=false;
let pos={mx:0,my:0},target={...pos},sound=null,timer,hideExit;
const tabs=['Сцена','Звёзды','Виджеты','Свет','Студия'],prim='primary';
function node(tag,parent,text,cls){let n=document.createElement(tag);if(text!=null)n.textContent=text;if(cls)n.className=cls;parent.append(n);return n}
function box(cls='row',parent=side){return node('div',parent,null,cls)}
function btn(parent,name,fn,cls){let n=node('button',parent,name,cls);n.onclick=fn;return n}
function info(t){node('p',side,t)}
function group(t){node('h3',side,t)}
function ping(t){clearTimeout(timer);$('toast').hidden=false;$('toast').textContent=t;timer=setTimeout(()=>$('toast').hidden=true,3500)}
function saveState(name){
 let prev=frames[cursor]?.s;
 const summary=o=>JSON.stringify(o,(k,v)=>k==='src'||k==='photo'?String(v).length+String(v).slice(-180):v);
 if(prev&&prev.photo===s.photo&&s.images.every((img,i)=>prev.images[i]?.src===img.src)&&summary(prev)===summary(s))return;
 frames.splice(cursor+1);frames.push({name,s:copy(s)});if(frames.length>61)frames.shift();cursor=frames.length-1;
 frames[cursor].s.photo=s.photo;s.images.forEach((v,i)=>frames[cursor].s.images[i].src=v.src);
 $('undo').disabled=cursor<1;$('redo').disabled=true;
}
function change(name,fn){fn();saveState(name);refresh()}
function seek(i){
 if(!frames[i])return;s=copy(frames[i].s);cursor=i;elapsed=0;sel=layer=focusKey=0;
 $('undo').disabled=i===0;$('redo').disabled=i===frames.length-1;refresh()
}
function adjust(title,obj,prop,min,max,step=1,fn=null){
 let wrap=node('label',side),r=box('between',wrap);node('span',r,title);let out=node('output',r,obj[prop]);
 let n=node('input',wrap);Object.assign(n,{type:'range',min,max,step,value:obj[prop]});
 n.oninput=()=>{obj[prop]=+n.value;out.textContent=n.value;if(fn)fn();};
 n.onchange=()=>saveState(title);return n
}
function field(name,obj,k,type='text',limit=66,fn=null,parent=side){
 let l=node('label',parent,name),n=node('input',l);n.type=type;n.value=obj[k];n.maxLength=limit;
 n.oninput=()=>{obj[k]=n.value;if(fn)fn()};n.onchange=()=>saveState(name);return n
}
function toggle(name,k,obj=s,after=null){
 let r=node('label',side,null,'row');let n=node('input',r);n.type='checkbox';n.checked=!!obj[k];node('span',r,name);
 n.onchange=()=>change(name,()=>{obj[k]=n.checked;if(after)after()})
}
function select(name,options,index,fn){
 let r=node('label',side,name),n=node('select',r);options.forEach((v,i)=>node('option',n,v).value=i);
 n.selectedIndex=index;n.onchange=()=>fn(n.selectedIndex);return n;
}
function theme(){
 let st=document.documentElement.style;
 for(let [k,v] of [['a',s.accent],['bg',s.bg],['card',s.card],['r',s.radius+'px']])st.setProperty('--'+k,v);
}
function pickScene(id){
 let b=art[id],right=b.anchor.X>500;s.id=id;s.photo='';s.x=s.gx=right?989:235;s.y=193;s.gy=359;
 s.px=b.anchor.X+190;s.py=b.anchor.Y+130;s.clockColor=id==='pearl'?'#192237':'#fffaf3';s.gc=id==='pearl'?'#573922':'#ffdfa7';
 if(s.paths.length&&s.paths[0].length&&((s.paths[0][0]>640)===right))s.paths=s.paths.map(p=>p.map((v,i)=>i%2?v:1280-v));
}
function library(){
 $('library').replaceChildren();
 for(let [id,item] of Object.entries(art)){
  let b=btn($('library'),null,()=>change('Фон · '+item.title,()=>pickScene(id)));
  let img=node('img',b);img.alt='';img.src=item.thumb;node('span',b,item.title);
 }
}
function refresh(){
 theme();let idx=ids.indexOf(s.id);$('number').textContent=s.photo?'ЛИЧНАЯ КОЛЛЕКЦИЯ':'СЦЕНА   '+pad(idx+1)+'   /   08';
 $('name').textContent=s.photo?'Моя фотография':art[s.id].title;
 Array.from($('library').children).forEach((el,i)=>el.classList.toggle('on',i===idx&&!s.photo));
 $('tabs').replaceChildren();tabs.forEach((t,i)=>btn($('tabs'),t,()=>{tab=i;side.parentElement.scrollTop=0;refresh()},tab===i?'on':''));
 $('tip').textContent=compare>=0?'Сдвиньте линию на сцене. Выключите сравнение, чтобы продолжить редактирование.':pen?'Ведите по небу, чтобы соединить звёзды. Каждую линию можно отменить.':'Перетащите часы, подпись, виджет или блюдо. Пробел ставит движение на паузу. Изменения хранятся до закрытия страницы — сохраните проект.';
 $('pen').classList.toggle('on',pen);$('compare').classList.toggle('on',compare>=0);$('play').textContent=playing?'Ⅱ':'▷';
 stage.style.cursor=compare>=0?'ew-resize':pen?'crosshair':'grab';
 $('marks').replaceChildren();for(let k of s.keys)node('i',$('marks')).style.left=k.At*100+'%';
 side.replaceChildren();[sceneUI,starUI,panelUI,airUI,studioUI][tab]();
}
function sceneUI(){
 node('h2',side,'Композиция');info('Подберите оформление или доверьте расстановку анализу фотографии.');
 btn(side,'✧ Подобрать по фону',analyze,prim);
 group('Системное время');toggle('Часы','clock');toggle('Дата','date');
 if(s.clock){
  select('Циферблат',['Цифровой','Стрелочный','Минимальный','Перекидной','Неон'],s.face,i=>change('Циферблат',()=>s.face=i));
  adjust('Размер часов',s,'clockSize',48,140);toggle('Секунды','seconds');toggle('Формат 12 часов','am');
 }
 field('Цвет часов и даты ',s,'clockColor','color');
 node('hr',side);toggle('Поздравление','greet');
 if(s.greet){
  field('Надпись',s,'greeting');adjust('Кегль',s,'gs',16,70);field('Цвет ',s,'gc','color');
  select('Шрифт',['Системный','Georgia','Моноширинный','Arial'],s.font,i=>change('Шрифт',()=>s.font=i));
  toggle('Курсив','italic');toggle('Градиент','gradient');toggle('Обводка','outline');
  adjust('Поворот, °',s,'angle',-180,180);adjust('Разрядка',s,'spacing',0,14);
 }
 toggle('Селёдка под шубой','plate');if(s.plate)adjust('Размер блюда',s,'ps',80,560);
 group('Слои фотографии');btn(side,'+ Добавить PNG или JPEG',()=>importPicture(true));info('До шести слоёв. Перетащите их по сцене. Для прозрачного фона используйте PNG.');
 if(s.images.length){
  layer=clamp(layer,0,s.images.length-1);
  select('Слой',s.images.map((l,i)=>'Изображение '+(i+1)),layer,i=>{layer=i;refresh()});
  let l=s.images[layer];adjust('Ширина',l,'size',50,1280);adjust('Глубина',l,'depth',0,60);adjust('Непрозрачность',l,'opacity',0,1,.01);toggle('Закрепить', 'locked', l);
  let row=box();btn(row,'Выше',()=>change('Порядок слоёв',()=>{s.images.push(...s.images.splice(layer,1));layer=s.images.length-1}));
  btn(row,'Ниже',()=>change('Порядок слоёв',()=>{s.images.unshift(...s.images.splice(layer,1));layer=0}));
  btn(row,'Удалить',()=>change('Удаление изображения',()=>s.images.splice(layer,1)));
 }
}
function starUI(){
 node('h2',side,'Звёздная подпись');info('Нарисуйте линию на небе. Её точки станут звёздами, между которыми пробежит свет.');
 toggle('Показывать рисунок и виджеты','magic');
 let r=box();for(let [name,v] of Object.entries(patterns))btn(r,name,()=>change('Созвездие · '+name,()=>{s.paths=copy(v);s.magic=true;elapsed=0}));
 field('Цвет свечения ',s,'ink','color');adjust('Цикл, с',s,'period',4,90);
 let b=box();btn(b,pen?'Завершить':'Рисовать',drawToggle,prim);
 btn(b,'Убрать линию',()=>change('Убрать линию',()=>s.paths.pop()));
 btn(b,'Отразить',()=>change('Отражение',()=>s.paths=s.paths.map(p=>p.map((v,i)=>i%2?v:1280-v))));
 group('Движение созвездия');info('Укажите момент на шкале под сценой. Добавьте кадр или откройте один из существующих. Интерполяция плавная.');
 let row=box();s.keys.forEach((k,i)=>btn(row,(k.At*s.period).toFixed(1)+' с',()=>{focusKey=i;playing=false;elapsed=k.At*s.period;refresh()},i===focusKey?'on':''));
 btn(row,'+ Кадр',()=>{
  let t=Math.round(1000*elapsed/s.period)/1000;if(s.keys.length>=30||s.keys.some(k=>Math.abs(k.At-t)<.001))return ping('Выберите свободный момент. Предел — 30 кадров.');
  change('Добавлен кадр',()=>{playing=false;let k={...sample(s.keys,t),At:t};s.keys.push(k);s.keys.sort((a,b)=>a.At-b.At);focusKey=s.keys.indexOf(k);});
 });
 focusKey=clamp(focusKey,0,Math.max(0,s.keys.length-1));let k=s.keys[focusKey];
 if(k){
  let lock=()=>{playing=false;elapsed=k.At*s.period;$('play').textContent='▷'};
  for(let spec of [['По горизонтали','X',-640,640,1],['По вертикали','Y',-360,360,1],['Масштаб','Scale',.25,2,.01],['Поворот','Angle',-180,180,1],['Яркость','Alpha',0,1,.01]])adjust(spec[0],k,...spec.slice(1),lock);
  let group=box();btn(group,'Убрать кадр',()=>change('Убрать кадр',()=>s.keys.splice(focusKey,1)));
  btn(group,'Замкнуть цикл',()=>change('Зациклить',()=>{if(s.keys.length&&s.keys.length<30){s.keys=s.keys.filter(a=>a.At!==1).concat([{...s.keys[0],At:1}])}}));
 }
}
function panelUI(){
 node('h2',side,'Личные виджеты');info('До 16 карточек. Перетаскивайте карточки мышью или меняйте координаты ниже.');
 let group=box();
 for(let [mode,name] of Object.entries(types)){
  btn(group,'+ '+name,()=>{
   if(s.tiles.length>=16)return ping('Достигнут предел карточек');
   let now=new Date(),date=new Date(now.getFullYear()+1,0,1);
   const v={event:date.toISOString().slice(0,19)+'Z',world:'180',days:'2026-01-01T00:00:00Z',agenda:'09:00 Учёба | 16:00 Прогулка | 21:00 Чтение',tasks:'☐ Подарки   ☐ Позвонить',note:'Сделать что-то хорошее'};
   change(name,()=>{sel=s.tiles.length;s.magic=true;s.tiles.push({Mode:mode,Title:name,Value:v[mode]||'',X:1040-410*Math.floor(sel%9/3),Y:585-128*(sel%3),Size:26,Color:'#f1f8ff'})});
  });
 }
 if(!s.tiles.length)return;
 node('hr',side);sel=clamp(sel,0,s.tiles.length-1);let tile=s.tiles[sel];
 select('Выбранный виджет',s.tiles.map((p,i)=>(i+1)+' · '+p.Title),sel,i=>{sel=i;refresh()});field('Заголовок',tile,'Title','text',40);
 if(['note','tasks','agenda'].includes(tile.Mode))field(tile.Mode==='agenda'?'Пары в формате 09:00 Учёба | 12:00 Зачёт':'Текст',tile,'Value','text',96);
 if(tile.Mode==='world'){
  let zones=[-480,-300,0,60,180,240,330,420,480,540,600,720];
  select('Постоянное смещение от UTC',zones.map(n=>'UTC '+(n>=0?'+':'')+(n/60)),zones.indexOf(+tile.Value),i=>change('Часовой пояс',()=>tile.Value=String(zones[i])));
 }
 if(['event','days'].includes(tile.Mode)){
  let d=new Date(tile.Value),f={when:isFinite(d)?new Date(+d-d.getTimezoneOffset()*60000).toISOString().slice(0,16):''};
  field('Дата и время на этом устройстве',f,'when','datetime-local',40,()=>{let date=new Date(f.when);if(isFinite(date))tile.Value=date.toISOString().slice(0,19)+'Z'});
 }
 if(tile.Mode==='focus')info('Каждый час с 00-й и 30-й минуты — 25 минут работы, затем 5 минут отдыха.');
 adjust('Размер текста',tile,'Size',14,48);adjust('Координата X',tile,'X',192,1088);adjust('Координата Y',tile,'Y',60,660);field('Цвет ',tile,'Color','color');
 btn(box(),'Убрать виджет',()=>change('Убрать виджет',()=>s.tiles.splice(sel,1)));
}
function treeUI(){
 group('Ёлка и снег');toggle('Ёлка с игрушками','tree');
 if(s.tree){adjust('Положение',s,'treeX',130,1150);adjust('Размер, %',s,'treeSize',44,137);field('Цвет игрушек ',s,'bauble','color');}
 toggle('Снег на часах','settle');info('При включённом движении проведите мышью по часам или морозному узору в углу.');
 toggle('Расписание освещения','rotate');if(s.rotate)info('По местному времени. Утро с 07:00, день с 12:00, закат с 18:00, ночь с 22:00. Расписание управляет яркостью, сиянием и гирляндой только на этом холсте.');
}
function airUI(){
 node('h2',side,'Зимний свет');
 let row=box();for(let [name,d,l,a,f,n] of [['День',0,6,0,0,1],['Закат',25,78,8,7,1],['Полночь',46,17,65,58,2],['Метель',26,18,24,80,3]])btn(row,name,()=>change(name,()=>Object.assign(s,{dusk:d,light:l,aurora:a,frost:f,snow:n})));
 toggle('Яркость по местному времени','autoDay');adjust('Затемнение',s,'dusk',0,100);adjust('Золотой свет',s,'light',0,100);
 adjust('Сияние',s,'aurora',0,100);adjust('Иней',s,'frost',0,100);
 toggle('Огни гирлянды','fire');toggle('Параллакс от курсора','motion');
 select('Снегопад',['Выключен','Лёгкий','Умеренный','Сильный'],s.snow,i=>change('Снег',()=>s.snow=i));
 adjust('Ветер',s,'wind',-100,100);toggle('Музыка созвездия при премьере','audio');
 select('Предел кадров в секунду',['15','30','60'],[15,30,60].indexOf(s.fps),i=>change('Частота кадров',()=>s.fps=[15,30,60][i]));
 btn(box(),'Калибровка • 4 секунды',calibrate);treeUI();
}
function studioUI(){
 node('h2',side,'Моя студия');info('Палитра этого окна. Цвета сохраняются в проекте студии.');
 let row=box();palettes.forEach(([name,a,b,c],i)=>{let el=btn(row,name,()=>change(name,()=>Object.assign(s,{theme:i,accent:a,bg:b,card:c})));el.style.borderLeft='4px solid '+a});
 let f=box();for(let [n,k] of [['Акцент','accent'],['Фон','bg'],['Панель','card']])field(n+' ',s,k,'color',7,theme,f);
 adjust('Скругление',s,'radius',0,24,1,theme);
 btn(box(),'Сбросить цвета',()=>change('Стандарт',()=>Object.assign(s,{accent:palettes[0][1],bg:palettes[0][2],card:palettes[0][3]})));
 group('Крупный интерфейс');btn(box(),'Режим проектора',()=>document.body.classList.toggle('projector'));
 group('Быстрый старт');btn(box(),'Экскурсия по студии',tour);
 group('История • '+frames.length);info('Последние 60 действий. При новом изменении будущие шаги удаляются.');
 let col=box();frames.map((x,i)=>[i,x.name]).reverse().forEach(([i,name])=>btn(col,(i+1)+' · '+name,()=>seek(i),i===cursor?'on':''));
}
let resumeAfterPen=false;
function drawToggle(){
 compare=-1;pen=!pen;
 if(pen){resumeAfterPen=playing;tab=1;playing=false;elapsed=0;s.magic=true;}
 else playing=resumeAfterPen;
 refresh();
}
function point(e){
 let r=stage.getBoundingClientRect();return [clamp((e.clientX-r.left)*1280/r.width,0,1280),clamp((e.clientY-r.top)*720/r.height,0,720)]
}
function unproject(x,y){
 let a=sample(s.keys,0),b=-a.Angle*Math.PI/180,u=x-640-a.X,v=y-360-a.Y;
 return [clamp(Math.round(640+(u*Math.cos(b)-v*Math.sin(b))/a.Scale),0,1280),clamp(Math.round(360+(v*Math.cos(b)+u*Math.sin(b))/a.Scale),0,720)];
}
stage.onpointerdown=e=>{
 if(document.body.classList.contains('show')||drag)return;
 let [x,y]=point(e);stage.setPointerCapture(e.pointerId);
 if(compare>=0){compare=x/1280;drag={split:true};return}
 if(pen){
  if(s.paths.length===12)return ping('Сначала уберите одну из 12 линий');
  elapsed=0;playing=false;let p=unproject(x,y);s.paths.push(p);drag={p};return;
 }
 function hit(obj,a,b,w,h,minX,minY){if(Math.abs(x-obj[a])>w||Math.abs(y-obj[b])>h)return false;drag={obj,a,b,minX,minY,dx:x-obj[a],dy:y-obj[b]};return true}
 if(s.magic)for(let i=s.tiles.length-1;i>=0;i--)if(s.tiles[i].Mode==='calendar'&&hit(s.tiles[i],'X','Y',170,142,192,145)){sel=i;tab=2;return}
 if(s.plate&&hit(s,'px','py',s.ps/2,s.ps/3,s.ps/2,s.ps/3))return;
 if(s.greet&&hit(s,'gx','gy',Math.max(120,s.gs*s.greeting.length*.34),s.gs*.76,130,45))return;
 if((s.clock||s.date)&&hit(s,'x','y',s.clockSize*1.95,s.clockSize*1.32,Math.ceil(s.clockSize*1.9),s.clockSize+24))return;
 if(s.magic)for(let i=s.tiles.length-1;i>=0;i--)if(hit(s.tiles[i],'X','Y',190,55,192,60)){sel=i;tab=2;return}
 for(let i=s.images.length-1;i>=0;i--){
  let l=s.images[i],p=asset(l.src);
  if(!l.locked&&ok(p)&&hit(l,'x','y',l.size/2,l.size*p.naturalHeight/p.naturalWidth/2,0,0)){layer=i;tab=0;return}
 }
};
stage.onpointermove=e=>{
 let [x,y]=point(e);target={mx:x/640-1,my:y/360-1};
 if(s.motion&&playing&&!pen){touches.push({x,y,age:0});if(touches.length>32)touches.shift()}
 if(!drag)return;
 if(drag.split){compare=x/1280;return}
 if(drag.p){let p=drag.p,[u,v]=unproject(x,y);if(p.length<160&&Math.hypot(u-p.at(-2),v-p.at(-1))>=27)p.push(u,v);return}
 let {obj,a,b,minX,minY,dx,dy}=drag;
 let snap=(n,m)=>Math.round(!e.shiftKey&&Math.abs(n-m)<9?m:n);
 obj[a]=clamp(snap(x-dx,640),minX,1280-minX);obj[b]=clamp(snap(y-dy,360),minY,720-minY);
};
stage.onlostpointercapture=stage.onpointerup=stage.onpointercancel=()=>{
 if(!drag)return;
 if(drag.p?.length===2)s.paths.pop();
 if(!drag.split)saveState(drag.p?'Линия созвездия':'Перемещение');
 drag=null;refresh();
};
stage.onpointerleave=()=>target={mx:0,my:0};
function runClock(t){
 let delta=previous?clamp((t-previous)/1000,0,.1):0;previous=t;
 if(document.hidden){requestAnimationFrame(runClock);return}
 if(playing){elapsed=(elapsed+delta)%s.period;season+=delta;for(let m of touches)m.age+=delta;touches=touches.filter(m=>m.age<4)}
 if(demo>=0){demo+=delta;if(demo>11)demo=-1}
 for(let k of ['mx','my'])pos[k]+=(target[k]-pos[k])*(1-Math.exp(-delta*6));
 if(t-drawn>=(playing||demo>=0?1000/s.fps-1:166)||drag){
  drawn=t;let u=clamp(elapsed/s.period,0,1);
  paint(ctx,s,{...pos,now:new Date(),u,t:season,still:!playing,demo,compare});
  $('time').value=Math.round(u*1000);$('meter').textContent=elapsed.toFixed(1)+' / '+s.period+' с';
 }
 requestAnimationFrame(runClock);
}
function analyze(){
 const img=asset(s.photo||art[s.id].img);if(!ok(img))return ping('Подождите загрузку фона');
 let c=document.createElement('canvas');c.width=128;c.height=72;
 let g=c.getContext('2d');g.scale(.1,.1);raw(g,s,pos,true);
 let px=g.getImageData(0,0,128,72).data,best;
 for(let y=16;y<=29;y+=3)for(let x=24;x<=104;x+=4){
  let sum=0,sq=0,rgb=[0,0,0],n=0;
  for(let i=y-9;i<y+18;i++)for(let j=x-20;j<x+20;j++){
   let k=(128*i+j)*4,l=.213*px[k]+.715*px[k+1]+.072*px[k+2];sum+=l;sq+=l*l;n++;rgb.forEach((v,a)=>rgb[a]+=px[k+a]);
  }
  let m=sum/n,score=Math.sqrt(Math.max(0,sq/n-m*m))+.32*(128-Math.abs(128-m));
  if(!best||score<best.score)best={x,y,m,score,rgb:rgb.map(v=>v/n)};
 }
 change('Анализ фотографии',()=>{
  s.x=s.gx=best.x*10;s.y=best.y*10;s.gy=s.y+161;
  s.clockColor=best.m>145?'#0c1826':'#fffaf5';
  s.accent='#'+best.rgb.map(x=>Math.round(x*.35+165).toString(16)).join('');
  s.gc=best.m>145?'#172136':s.accent;
  if(s.plate){s.px=s.x<640?955:298;s.py=551}
 });ping('Проверено 105 областей фотографии. Результат можно отменить.');
}
async function calibrate(){
 if(loading)return;loading=true;
 let start=performance.now(),n=0,last=start,prior=playing,rate=s.fps;s.fps=60;playing=true;ping('Замер отрисовки… оставьте вкладку открытой');
 function tick(t){
  if(document.hidden||t-last>1000){s.fps=rate;playing=prior;loading=false;ping('Замер прерван');return}
  last=t;n++;if(t-start<4000){requestAnimationFrame(tick);return}
  let freq=n*1000/(t-start),cap=freq>=55?60:freq>=27?30:15;
  loading=false;s.fps=rate;playing=prior;
  menu('Калибровка браузера',[['Применить '+cap+' кадров/с','Около '+Math.round(freq)+' вызовов анимации в секунду. Этот замер относится только к студии в браузере.',()=>change('Частота кадров',()=>s.fps=cap)]]);
 }requestAnimationFrame(tick)
}
function choose(accept,fn){
 let picker=document.createElement('input');picker.type='file';picker.accept=accept;
 picker.onchange=async()=>{try{let f=picker.files[0];if(!f)return;if(f.size>32000000)throw Error('Размер файла превышает 32 МБ');await fn(f)}catch(err){ping(err.message)}};
 picker.click()
}
function importPicture(asLayer){
 if(asLayer&&s.images.length>=6)return ping('Предел — 6 слоёв');
 choose('image/jpeg,image/png',async file=>{
  let im=new Image(),url=URL.createObjectURL(file);
  try{
   im.src=url;await im.decode();
   if(im.naturalHeight*im.naturalWidth>48000000)throw Error('Выберите изображение до 48 мегапикселей');
   let f=Math.min(1,1920/Math.max(im.naturalWidth,im.naturalHeight)),c=document.createElement('canvas');
   c.width=Math.max(1,Math.round(im.naturalWidth*f));c.height=Math.max(1,Math.round(im.naturalHeight*f));c.getContext('2d').drawImage(im,0,0,c.width,c.height);
   let src=c.toDataURL(asLayer?'image/png':'image/jpeg',.92);if(src.length>=8000000)throw Error('Сожмите изображение и повторите');
   if(s.images.reduce((a,l)=>a+l.src.length,0)+src.length+(asLayer?s.photo.length:0)>25500000)throw Error('Для переноса проекта уменьшите размер фотографий');
   change(asLayer?'Новый слой':'Свой фон',()=>{if(asLayer){layer=s.images.length;s.images.push({src,size:460,x:640,y:360,depth:25,opacity:1,locked:false})}else s.photo=src;tab=0});
  }finally{URL.revokeObjectURL(url)}
 })
}
function download(name,data,type){
 const url=URL.createObjectURL(data instanceof Blob?data:new Blob([data],{type:type||'application/octet-stream'}));
 let a=node('a',document.body);a.href=url;a.download=name;a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(url),40000)
}
function renderFile(bg){
 let c=document.createElement('canvas');c.width=3840;c.height=2160;
 let g=c.getContext('2d');if(bg){g.scale(3,3);raw(g,s,pos,true)}
 else paint(g,s,{now:new Date(),mx:0,my:0,u:elapsed/s.period,t:season,still:true,demo:-1,compare:-1});
 return new Promise((ok,no)=>c.toBlob(b=>b?ok(b):no(Error('Не удалось сохранить файл')),bg?'image/jpeg':'image/png',.95))
}
async function exportScene(){
 let state=copy(s),has=!!s.photo||s.images.length>0;
 let files=[['scene.json',new TextEncoder().encode(JSON.stringify(windows(state,has)))]];
 if(has)files.push(['photo.jpg',new Uint8Array(await (await renderFile(true)).arrayBuffer())]);
 download('Polaris.nrst',zip(files));ping('В Windows откройте «Редактор → Открыть сцену»')
}
function exportCard(){
 const root=document.documentElement.cloneNode(true);
 for(let id of ['controls','tabs','library','marks','options','tip','toast'])root.querySelector('#'+id).replaceChildren();
 root.querySelector('#modal').removeAttribute('open');root.querySelector('#toast').hidden=true;
 root.querySelector('#seed').textContent=JSON.stringify(s).replace(/</g,'\\u003c');
 root.querySelector('body').className='show';root.querySelector('#intro').hidden=false;
 download('Polaris-Postcard.html','<!DOCTYPE html>'+root.outerHTML,'text/html;charset=utf-8');
}
function menu(title,items){
 let d=$('modal');$('modalTitle').textContent=title;$('options').replaceChildren();
 for(let [a,b,fn] of items){
  let el=btn($('options'),a,async()=>{d.close();try{await fn()}catch(err){ping(err.message)}},'option');node('small',el,b);
 }
 if(!d.open)d.showModal();
}
function tour(){menu('С чего начать',[
 ['01   Выбрать фон','Любая из восьми сцен или своя фотография.',()=>{tab=0;refresh()}],
 ['02   Нарисовать созвездие','Ведите по небу. Для второго штриха начните ещё раз.',()=>{if(!pen)drawToggle()}],
 ['03   Добавить дату','В виджете «До события» задайте свой день и время.',()=>{tab=2;refresh()}],
 ['04   Устроить премьеру','Короткий отсчёт и салют без изменения системного времени.',()=>premiere()],
 ['05   Перенести сцену','Выгрузите .nrst и откройте его в редакторе Windows.',()=>market()]
])}
async function readyImages(){
 await Promise.all([s.photo||art[s.id].img,art[art[s.id].dish].plate,...s.images.map(l=>l.src)].map(u=>asset(u).decode()))
}
function market(){menu('Сохранить работу',[
 ['Проект студии  ·  .polaris','Для продолжения работы. Сохраняет параметры, фотографии, слои и анимацию.',()=>download('Моя сцена.polaris',JSON.stringify(s),'application/json')],
 ['Сцена Windows  ·  .nrst','Откройте в WPF 100. Рисунок, карточки и движение переносятся. Фото и PNG объединяются в фон. Типографика, свет и часы используют оформление Windows.',async()=>{await readyImages();await exportScene()}],
 ['Живая открытка  ·  HTML','Файл содержит фото и текст проекта. После открытия достаточно нажать одну кнопку. Работает автономно.',exportCard],
 ['Премьера  ·  видео 12 с','Запись холста в WebM или MP4 при поддержке браузером. Без звука и захвата экрана.',()=>new Promise((resolve,reject)=>setTimeout(()=>movie().then(resolve,reject),80))],
 ['Постер  ·  PNG 3840 × 2160','Кадр с текущим временем. Изображения масштабируются до размера постера.',async()=>{await readyImages();download('Polaris-4K.png',await renderFile(false))}]
])}
function melody(){
 if(!s.audio)return;
 try{
  sound?.close().catch(()=>{});sound=new (window.AudioContext||window.webkitAudioContext)();sound.resume().catch(()=>{});
  let path=s.paths.slice().reverse().flat();if(!path.length)path=[0,260,350,400,480,150,700,400];
  for(let i=0;i<20;i++){
   let f=[261.63,293.66,329.63,392,440,523.25,587.33,659.25][Math.floor((720-path[2*Math.floor(i*(path.length/2-1)/19)+1])/91)];
   let start=sound.currentTime+i*.42;
   for(let ratio of [1,2.01]){
    let osc=sound.createOscillator(),gain=sound.createGain();osc.frequency.value=f*ratio;
    gain.gain.setValueAtTime(.0001,start);gain.gain.exponentialRampToValueAtTime(.055/ratio,start+.02);
    gain.gain.exponentialRampToValueAtTime(.0001,start+1.6);osc.connect(gain);gain.connect(sound.destination);osc.start(start);osc.stop(start+1.65)
   }
  }
 }catch{ping('Звук недоступен. Показ продолжается.')}
}
function present(){
 compare=-1;pen=false;document.body.classList.add('show');$('exit').classList.add('lit');clearTimeout(hideExit);
 hideExit=setTimeout(()=>$('exit').classList.remove('lit'),3000);
}
function premiere(){present();$('intro').hidden=true;elapsed=0;playing=true;demo=0;melody()}
function leave(){
 demo=-1;$('intro').hidden=true;document.body.classList.remove('show');sound?.close().catch(()=>{});sound=null;refresh();
}
$('pen').onclick=drawToggle;$('play').onclick=()=>{playing=!playing;pen=false;refresh()};
$('time').oninput=()=>{elapsed=s.period*(+$('time').value/1000);playing=false;pen=false;$('play').textContent='▷';$('pen').classList.remove('on')};
$('open').onclick=()=>choose('.polaris,.json',async f=>{let next=parseDoc(JSON.parse(await f.text()));change('Открыт проект',()=>{s=next;elapsed=0;tab=0})});
$('save').onclick=market;$('close').onclick=()=>$('modal').close();
$('undo').onclick=()=>seek(cursor-1);$('redo').onclick=()=>seek(cursor+1);
$('photo').onclick=()=>importPicture(false);$('compare').onclick=()=>{pen=false;compare=compare<0?.5:-1;refresh()};
$('show').onclick=present;$('premiere').onclick=$('replay').onclick=$('unseal').onclick=premiere;$('leave').onclick=leave;
window.addEventListener('keydown',e=>{
 if($('modal').open||/INPUT|SELECT|TEXTAREA/.test(e.target.tagName))return;
 if(e.key==='Escape'){leave();pen=false;compare=-1;refresh()}
 if(e.code==='Space'&&e.target.tagName!=='BUTTON'){e.preventDefault();$('play').click()}
 if(e.ctrlKey||e.metaKey){
  if(e.code==='KeyZ'){e.preventDefault();seek(cursor+(e.shiftKey?1:-1))}
  if(e.code==='KeyY'){e.preventDefault();seek(cursor+1)}
  if(e.code==='KeyS'){e.preventDefault();market()}
 }
});
document.addEventListener('visibilitychange',()=>{previous=0;if(document.hidden&&sound){sound.close().catch(()=>{});sound=null}});
library();saveState('Начало');refresh();if(seed){present();$('intro').hidden=false;playing=false}
requestAnimationFrame(runClock);
