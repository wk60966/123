'use strict';
const $=id=>document.getElementById(id);
const art=JSON.parse($('data').textContent), ids=Object.keys(art);
const palettes=[['Полярная ночь','#9ae3d6','#09101b','#121e2c'],['Шампань','#ffda99','#211713','#302326'],['Аметист','#d2baff','#100e22','#211e38'],['Северное сияние','#95ffe0','#051716','#122927'],['Императорский','#ffcf85','#1c0814','#381523'],['Кобальт','#bbcaff','#101535','#1a2348']];
const patterns={
 'Олень':[[769,266,810,254,836,284,837,316,793,364,770,338,769,266,749,228,711,212,738,255,769,266],[810,254,851,202,873,145,933,110,917,155,873,145],[851,202,891,191,943,161],[873,145,847,112,850,73],[764,261,779,204,751,156,705,143,683,108],[751,156,783,125,781,88],[779,204,821,170,819,135],[836,284,897,232,851,239,810,254],[770,338,808,325,837,316],[791,280,793,282]],
 'Большая Медведица':[[546,160,601,139,658,163,703,229,786,220,814,115,690,136,703,229]],
 'Ёлка':[[816,82,747,173,781,167,700,252,754,245,667,348,958,348,873,245,925,252,851,167,882,173,816,82],[747,173,878,210,742,283,958,348],[799,348,799,394,837,394,837,348]],
 'Сердце':[[804,345,673,200,689,133,752,111,804,165,859,111,923,133,938,200,804,345]],
 'Орион':[[667,144,756,97,830,163,793,245,769,256,746,271,701,393,877,359,793,245],[667,144,746,271]],
 'Без рисунка':[]
};
const types={note:'Заметка',event:'До события',world:'Мировое время',calendar:'Календарь',days:'С памятной даты',week:'Неделя',year:'Год в процентах',focus:'Фокус 25 / 5',wish:'Мысль дня',moon:'Освещённость Луны',agenda:'Расписание',tasks:'Мои задачи'};
const key=(At,X=0,Y=0,Scale=1,Angle=0,Alpha=1)=>({At,X,Y,Scale,Angle,Alpha});
const copy=x=>typeof structuredClone==='function'?structuredClone(x):JSON.parse(JSON.stringify(x)),clamp=(v,l,h)=>Math.min(h,Math.max(l,v)),pad=n=>String(n).padStart(2,'0');
const color=v=>typeof v==='string' && /^#[\da-f]{6}$/i.test(v);
const preset=()=>({version:100,id:'winter',photo:'',images:[],theme:0,accent:'#9ae3d6',bg:'#09101b',card:'#121e2c',radius:12,
 tree:false,treeSize:96,treeX:1030,bauble:'#ed7b69',settle:false,clock:true,date:true,seconds:false,am:false,clockSize:108,face:2,clockColor:'#fffaf3',x:235,y:206,
 greeting:'С Новым годом!',greet:true,gx:235,gy:361,gs:32,gc:'#ffdfa7',plate:true,px:330,py:524,ps:360,
 snow:2,wind:10,frost:18,aurora:14,fire:false,dusk:14,light:18,motion:true,magic:true,fps:30,audio:false,period:16,
 ink:'#ffe4a9',paths:copy(patterns['Олень']),keys:[key(0),key(.5,-4,-12,1.04,-3,.82),key(1)],
 tiles:[],font:0,italic:false,angle:0,gradient:false,spacing:0,outline:false,fade:false,autoDay:false,rotate:false});
function parseDoc(o){
 if(!o||o.version!==100||!ids.includes(o.id))throw Error('Нужен файл проекта «Полярис 100».');
 let s=preset(),number=(v,a,b)=>clamp(Number.isFinite(v)?v:a,a,b);
 for(let [k,d] of Object.entries(s)){
  if(typeof d==='boolean'&&typeof o[k]==='boolean')s[k]=o[k];
  if(typeof d==='number')s[k]=number(o[k]??d,-5000,5000);
  if(color(d)&&color(o[k]))s[k]=o[k];
 }
 for(let [k,lo,hi] of [['treeSize',44,137],['treeX',130,1150],['theme',0,5],['radius',0,24],['clockSize',48,140],['gs',16,70],['ps',80,560],['period',4,90],['face',0,4],['font',0,3],['angle',-180,180],['spacing',0,14],['wind',-100,100],['snow',0,3],['fps',15,60],['aurora',0,100],['light',0,100],['frost',0,100],['dusk',0,100],['x',0,1280],['y',0,720],['gx',0,1280],['gy',0,720],['px',0,1280],['py',0,720]])s[k]=Math.round(number(s[k],lo,hi));
 s.id=o.id;s.greeting=String(o.greeting??'').slice(0,66);
 const src=v=>typeof v==='string'&&/^data:image\/(jpeg|png);base64,[A-Za-z0-9+/=]+$/.test(v)&&v.length<8000000?v:'';
 s.photo=src(o.photo);
 s.images=o.images.slice(0,6).map(i=>({src:src(i.src),x:number(i.x,0,1280),y:number(i.y,0,720),size:number(i.size,50,1280),depth:number(i.depth,0,60),opacity:number(i.opacity,0,1),locked:!!i.locked})).filter(i=>i.src);
 s.paths=o.paths.slice(0,12).map(p=>p.slice(0,Math.min(160,p.length-p.length%2)).map((v,i)=>number(v,0,i%2?720:1280))).filter(p=>p.length>3);
 s.keys=o.keys.slice(0,30).map(k=>key(number(k.At,0,1),number(k.X,-640,640),number(k.Y,-360,360),number(k.Scale,.25,2),number(k.Angle,-180,180),number(k.Alpha,0,1))).sort((a,b)=>a.At-b.At).filter((k,i,a)=>!i||k.At>a[i-1].At);
 s.tiles=o.tiles.slice(0,16).filter(t=>Object.hasOwn(types,t.Mode)).map(t=>({Mode:t.Mode,Title:String(t.Title).slice(0,40),Value:String(t.Value).slice(0,96),Size:Math.round(number(t.Size,14,48)),Color:color(t.Color)?t.Color:'#ffffff',X:number(t.X,192,1088),Y:number(t.Y,60,660)}));
 return s;
}
function sample(keys,t){
 if(!keys.length)return key(0);
 if(t<=keys[0].At)return keys[0];
 for(let i=1;i<keys.length;i++){
  let a=keys[i-1],b=keys[i];if(t>b.At)continue;
  let u=(t-a.At)/(b.At-a.At);u=u*u*(3-2*u);
  return key(t,...['X','Y','Scale','Angle','Alpha'].map(k=>a[k]+(b[k]-a[k])*u));
 }
 return keys[keys.length-1];
}
function panelValue(p,now){
 const v=p.Value,n=now.getMinutes()%30*60+now.getSeconds(),ms=now.valueOf(),day=86400000;
 const year=now.getFullYear(),d=Math.floor((Date.UTC(year,now.getMonth(),now.getDate())-Date.UTC(year,0,1))/day)+1;
 const timer=t=>t<0?'Событие наступило':(t>=86400?Math.floor(t/86400)+' д  ':'')+[Math.floor(t/3600)%24,Math.floor(t/60)%60,t%60].map(pad).join(':');
 switch(p.Mode){
  case 'world':return new Date(ms+clamp(+v||0,-720,840)*60000).toISOString().slice(11,19);
  case 'calendar':return now.toLocaleDateString('ru-RU',{weekday:'short',day:'numeric',month:'long',year:'numeric'});
  case 'week':{let dt=new Date(Date.UTC(year,now.getMonth(),now.getDate()));dt.setUTCDate(dt.getUTCDate()+4-(dt.getUTCDay()||7));return 'Неделя '+Math.ceil(((dt-Date.UTC(dt.getUTCFullYear(),0,1))/day+1)/7)+' · '+now.toLocaleDateString('ru-RU',{weekday:'long'});}
  case 'year':return year+'   ·   '+Math.floor(100*(ms-new Date(year,0,1))/(new Date(year+1,0,1)-new Date(year,0,1)))+' %';
  case 'focus':return (n<1500?'Фокус   ':'Отдых   ')+timer((n<1500?1500:1800)-n).slice(-5);
  case 'wish':return ['Замечай хорошее','Позвони близким','Загадай желание','Время для себя','Поделись теплом','Начни с малого','Сохрани этот миг'][d%7];
  case 'moon':return 'Луна   ≈ '+Math.round(50-50*Math.cos((ms-Date.UTC(2000,0,6,18,14))/day*2*Math.PI/29.53058867))+' %';
  case 'event':return !isFinite(Date.parse(v))?'Укажите дату':ms>=Date.parse(v)?'Событие наступило':timer(Math.ceil((Date.parse(v)-ms)/1000));
  case 'days':return isFinite(Date.parse(v))?Math.floor((ms-Date.parse(v))/day)+' д':'Укажите дату';
  case 'agenda':return v.split('|').map(x=>x.trim()).sort().find(x=>/^([01]\d|2[0-3]):[0-5]\d /.test(x)&&x.slice(0,5)>now.toTimeString().slice(0,5))||'На сегодня всё';
  default:return v;
 }
}
function crc(data){
 let n=-1;for(const byte of data){n^=byte;for(let i=0;i<8;i++)n=(n>>>1)^((n&1)?0xedb88320:0);}
 return (n^-1)>>>0;
}
function zip(files){
 const enc=new TextEncoder(),le=(n,b=2)=>Array.from({length:b},(_,i)=>(n>>>(8*i))&255),d=n=>le(n,4);
 let entries=[],dir=[],offset=0;
 for(let [name,bytes] of files){
  let nm=enc.encode(name),common=[...le(20),0,0,0,0,0,0,33,0,...d(crc(bytes)),...d(bytes.length),...d(bytes.length),...le(nm.length),0,0];
  const a=new Uint8Array([80,75,3,4,...common,...nm]);entries.push(a,bytes);
  dir.push(...[80,75,1,2,20,0,...common,0,0,0,0,0,0,0,0,0,0,...d(offset),...nm]);offset+=a.length+bytes.length;
 }
 return new Blob([...entries,new Uint8Array(dir),new Uint8Array([80,75,5,6,0,0,0,0,...le(files.length),...le(files.length),...d(dir.length),...d(offset),0,0])],{type:'application/zip'});
}
function windows(s,hasPhoto){
 const widget=(Id,Kind,Size,X,Y,Visible,Color,extra={})=>({Id,Kind,Size,X,Y,Visible,Color,...extra});
 const cs=s.clockSize,cw=s.face===1?cs*2+20:cs*3.8,ch=s.face===1?cw:Math.ceil(cs*1.36)+16;
 let widgets=[
  widget('clock',0,cs,s.x-cw/2,s.y-ch/2,s.clock,s.clockColor,{Face:s.face}),
  widget('date',1,27,s.x-189,s.y+ch/2,s.date,s.clockColor),
  widget('greeting',3,s.gs,s.gx-clamp(s.gs*14,340,800)/2,s.gy-(20+s.gs*1.45)/2,s.greet,s.gc,{Typeface:['Segoe UI','Georgia','Consolas','Arial'][s.font]}),
  widget('salad',4,s.ps,s.px-(s.ps+20)/2,s.py-(s.ps/1.5+20)/2,s.plate,'#FFFFFF')];
 for(let i=0;i<9;i++)widgets.push(widget('decor:'+i,5,34,0,0,false,s.ink));
 return {SchemaVersion:4,Template:s.id,CustomWallpaper:hasPhoto?'photo.jpg':'',Greeting:s.greeting,Widgets:widgets,
  Snow:s.snow>0,SnowIntensity:s.snow||1,SnowFps:s.fps,SnowWind:s.wind,TimeFormat:s.am?'12h':'24h',ShowSeconds:s.seconds,DateFormat:'weekday',
  Effects:{Tree:s.tree,Toys:s.tree,Banks:s.settle,Thaw:s.settle,ContrastGuard:true,Garland:s.fire,Aurora:s.aurora>0,Glow:Math.max(s.aurora,s.light),Frost:s.frost>0,FrostAmount:s.frost,Daylight:s.autoDay,Parallax:s.motion,Depth:10,
    Orbit:{Enabled:s.magic,Paths:s.paths,Panels:s.tiles,Keys:s.keys,Color:s.ink,Period:s.period}}};
}
