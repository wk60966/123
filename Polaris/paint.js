const pool=new Map();
function asset(src){
 if(!pool.has(src)){let im=new Image();im.src=src;pool.set(src,im);if(pool.size>32)pool.delete(pool.keys().next().value);}
 return pool.get(src);
}
function ok(im){return im.complete&&im.naturalWidth>0}
const tau=2*Math.PI,mod=(a,b)=>((a%b)+b)%b;
let randomSeed=778392;
function rand(){randomSeed=(randomSeed*16807)%2147483647;return randomSeed/2147483647}
const flakes=Array.from({length:220},()=>[rand()*1280,rand()*720,rand()*2.9+.6,rand()*tau]);
function rect(g,x,y,w,h,r,c){g.fillStyle=c;g.beginPath();g.roundRect(x,y,w,h,r);g.fill()}
function dot(g,x,y,r,c){g.fillStyle=c;g.beginPath();g.arc(x,y,r,0,tau);g.fill()}
function glow(g,x,y,r,c){let a=g.createRadialGradient(x,y,0,x,y,r);a.addColorStop(0,c);a.addColorStop(1,c.slice(0,7)+'00');dot(g,x,y,r,a)}
function ray(g,x,y,r,c){
 g.save();g.translate(x,y);g.fillStyle=c;g.beginPath();
 for(let i=0;i<8;i++){let a=tau*i/8,d=i%2?r*.15:r;g.lineTo(Math.cos(a)*d,Math.sin(a)*d);}
 g.fill();g.restore();
}
function text(g,t,x,y,size,c,max=1000,font='-apple-system, "Segoe UI", Arial, sans-serif',weight='500'){
 g.font=weight+' '+size+'px '+font;g.textAlign='center';g.textBaseline='middle';g.fillStyle=c;g.fillText(t,x,y,max);
}
function raw(g,s,p,still){
 const im=asset(s.photo||art[s.id].img);
 g.fillStyle='#061426';g.fillRect(0,0,1280,720);
 let d=s.motion&&!still?1:0;
 if(ok(im)){let f=Math.max(1280/im.naturalWidth,720/im.naturalHeight)*(1+d*.024),w=im.naturalWidth*f,h=im.naturalHeight*f;
 g.drawImage(im,(1280-w)/2+p.mx*12*d,(720-h)/2+p.my*8*d,w,h);}
 for(let layer of s.images){
  let pic=asset(layer.src);if(!ok(pic))continue;
  let w=layer.size,h=w*pic.naturalHeight/pic.naturalWidth;
  g.save();g.globalAlpha=layer.opacity;g.drawImage(pic,layer.x-w/2+p.mx*layer.depth*d,layer.y-h/2+p.my*layer.depth*d,w,h);g.restore();
 }
}
function air(g,s,t,now){
 let day=s.autoDay?.5+.5*Math.cos((now.getHours()+now.getMinutes()/60-13)/24*tau):.5;
 g.fillStyle='rgba(4,11,34,'+clamp(s.dusk/135+(.5-day)*.46,0,.86)+')';g.fillRect(0,0,1280,720);
 g.save();g.globalCompositeOperation='screen';
 if(s.light>0){g.globalAlpha=s.light/115;glow(g,1060,464,460,'#ffb04e');glow(g,485,682,290,'#fc9144');}
 if(s.aurora>0){
  g.globalAlpha=s.aurora/100;
  for(let k=0;k<3;k++){
   let c=['#4bf0ba','#609aff','#d6aeff'][k],fill=g.createLinearGradient(0,0,0,300);
   fill.addColorStop(0,c+'00');fill.addColorStop(.52,c+'50');fill.addColorStop(1,c+'00');
   g.fillStyle=fill;g.beginPath();g.moveTo(-2,0);
   for(let x=-2;x<1290;x+=5)g.lineTo(x,170+k*30+59*Math.sin(x/143+t*.32+k*.53)+23*Math.cos(x/44-t*.23));
   g.lineTo(1290,0);g.fill();
  }
 }
 if(s.fire){for(let i=0;i<45;i++){let x=i*30,y=9+42*Math.abs(Math.sin(x/1280*4*Math.PI));let c=['#ffd997','#ffac93','#94f7df'][i%3];
  g.globalAlpha=.6+.35*Math.sin(i+t*2);glow(g,x,y,34,c);dot(g,x,y,4,'#fff2dc');}}
 if(s.frost){
  g.globalAlpha=s.frost/125;
  for(let i=0;i<4;i++){g.save();g.translate(i%2*1280,i<2?0:720);g.scale(i%2?-1:1,i<2?1:-1);
   glow(g,0,0,345,'#b3ecff');
   for(let a=0;a<8;a++){g.save();let v=.15+a*.17;g.rotate(v);g.strokeStyle='#cffaff96';g.lineWidth=1.6;let len=60+122*(1+Math.sin(a*7+i))*.5;g.beginPath();g.moveTo(0,0);g.globalAlpha*=veil({x:(i%2?1280:0)+(i%2?-1:1)*Math.cos(v)*len*.6,y:(i<2?0:720)+(i<2?1:-1)*Math.sin(v)*len*.6},s);g.lineTo(len,0);
    for(let b=12;b<len-12;b+=9)for(let k of [-1,1]){g.moveTo(b,0);g.lineTo(b+(len-b)*.26,k*(len-b)*.19);}
    g.stroke();g.restore();
   }g.restore();
  }
 }
 g.restore();
}
function orbit(g,s,u,still,now){
 let a=sample(s.keys,u);
 g.save();g.translate(640+a.X,360+a.Y);g.rotate(a.Angle*Math.PI/180);g.scale(a.Scale,a.Scale);g.translate(-640,-360);
 g.globalAlpha=a.Alpha;g.strokeStyle=s.ink;g.lineWidth=1.45;g.lineJoin='round';
 for(let path of s.paths){
  let n=path.length/2,head=u*(n-1);
  if(!n)continue;
  g.beginPath();for(let i=0;i<n;i++)g.lineTo(path[i*2],path[i*2+1]);g.globalAlpha=.68*a.Alpha;g.stroke();g.globalAlpha=a.Alpha;
  for(let i=0;i<n;i++){let x=path[2*i],y=path[2*i+1],f=still?0:Math.max(0,1-Math.abs(head-i)/1.5)*Math.sin(u*Math.PI);
   let r=2.2+f*2;glow(g,x,y,r*5,s.ink+'93');dot(g,x,y,r,s.ink);if(i%3===0)ray(g,x,y,r*3.8,'#fff9e6');}
  if(!still&&n>1){
   let i=Math.min(n-2,Math.floor(head)),f=head-i;i*=2;
   let x=path[i]+(path[i+2]-path[i])*f,y=path[i+1]+(path[i+3]-path[i+1])*f;
   glow(g,x,y,15,s.ink);ray(g,x,y,9,'#fffede');
  }
 }
 g.restore();
 for(let tile of s.tiles){
  if(tile.Mode==='calendar'){monthPanel(g,now,tile);continue;}let {X:x,Y:y}=tile;
  rect(g,x-190,y-55,380,110,16,'#061325ae');text(g,tile.Title,x,y-27,15,tile.Color,356);
  text(g,panelValue(tile,now),x,y+11,tile.Size,tile.Color,356);
 }
}
function clock(g,s,now){
 let hour=now.getHours(),hrs=s.am?(hour%12||12):hour,m=now.getMinutes(),sec=now.getSeconds(),sz=s.clockSize;
 let str=pad(hrs)+':'+pad(m)+(s.seconds?':'+pad(sec):'')+(s.am?(hour<12?' AM':' PM'):'');
 let x=s.x,y=s.y;
 g.save();g.shadowColor='#030812b0';g.shadowBlur=14;g.shadowOffsetY=3;
 if(s.clock){
  if(s.face===1){
   dot(g,x,y,sz,'#03152680');
   for(let i=0;i<60;i++)dot(g,x+Math.sin(i/60*tau)*sz*.92,y-Math.cos(i/60*tau)*sz*.92,i%5?1:2.6,s.clockColor);
   let secs=sec+now.getMilliseconds()/1000;
   for(let [a,w,l,c] of [[(hour+m/60)/12,6,.48,s.clockColor],[(m+secs/60)/60,3.8,.72,s.clockColor],[secs/60,1.8,.84,s.ink]].slice(0,s.seconds?3:2)){
    g.beginPath();g.lineWidth=w;g.strokeStyle=c;g.moveTo(x,y);g.lineTo(x+Math.sin(a*tau)*l*sz,y-Math.cos(a*tau)*l*sz);g.stroke();
   }dot(g,x,y,5,s.ink);
  }else{
   if(s.face===4){g.shadowColor=s.clockColor;g.shadowBlur=25;}
   if(s.face===3)rect(g,x-sz*1.94,y-.61*sz,sz*3.88,sz*1.2,15,'#070d1cc9');
   text(g,str,x,y,sz,s.clockColor,sz*3.78,'-apple-system,"Segoe UI",Arial,sans-serif',s.face===2?'300':'600');
   if(s.face===3)rect(g,x-sz*1.92,y,sz*3.84,2,1,'#0e1222da');
  }
 }
 if(s.date)text(g,now.toLocaleDateString('ru-RU',{weekday:'long',day:'numeric',month:'long'}),x,y+(s.face===1?sz:sz*.68)+34,27,s.clockColor,360);
 if(s.greet){
  g.translate(s.gx,s.gy);g.rotate(s.angle*Math.PI/180);
  let fill=s.gc;if(s.gradient){fill=g.createLinearGradient(-165,0,165,0);fill.addColorStop(0,s.gc);fill.addColorStop(1,s.ink);}
  const font=['"Segoe UI",Arial,sans-serif','Georgia,serif','monospace','Arial'][s.font],weight=s.italic?'italic 500':'500';
  if('letterSpacing' in g)g.letterSpacing=s.spacing+'px';
  if(s.outline){g.font=weight+' '+s.gs+'px '+font;g.textAlign='center';g.textBaseline='middle';g.strokeStyle='#0009';g.lineWidth=4;g.strokeText(s.greeting,0,0,760);}
  text(g,s.greeting,0,0,s.gs,fill,760,font,weight);
 }
 g.restore();
}
function snow(g,s,t,p){
 g.save();let end=[0,60,120,220][s.snow];
 for(let i=0;i<end;i++){
  let [a,b,r,z]=flakes[i],y=mod(b+t*(22+r*17),750)-15,x=mod(a+s.wind*t*.7+26*Math.sin(t*.75+z),1312)-16;
  let d=Math.hypot(p.mx*640+640-x,p.my*360+360-y);
  if(s.motion&&d<105){let k=(105-d)/105;x+=(x-p.mx*640-640)*k;y+=(y-p.my*360-360)*k;}
  g.globalAlpha=.27+.14*r;
  if(r>3.1)ray(g,x,y,r*1.6,'#efffff');else dot(g,x,y,r,'#efffff');
 }g.restore();
}
function fireworks(g,t){
 g.save();g.globalCompositeOperation='screen';
 for(let k=0;k<9;k++){
  let u=t-k*.82;if(u<0||u>2.7)continue;
  let x=171+(k*323)%923,y=128+(k*149)%190,c=['#ffcc6f','#93f8f2','#ff9abd'][k%3];
  g.globalAlpha=(1-u/2.7)**2;glow(g,x,y,75,c);
  for(let i=0;i<70;i++){
   let a=tau*i/70,d=(80+(i*187)%175)*(1-Math.exp(-u*2.7)),px=x+Math.sin(a)*d,py=y+Math.cos(a)*d+48*u*u;
   dot(g,px,py,2.4,c);g.strokeStyle=c;g.beginPath();g.moveTo(px,py);g.lineTo(px-Math.sin(a)*9,py-Math.cos(a)*9-u*5);g.stroke();
  }
 }g.restore();
}
function paint(g,s,p){
 let {now,t,u,still}=p;
 g.save();g.setTransform(g.canvas.width/1280,0,0,g.canvas.height/720,0,0);
 s=stageTime(s,now);raw(g,s,p,still);air(g,s,t,now);winterFX(g,s,t,now,p);
 if(s.magic)orbit(g,s,u,still,now);
 if(s.plate){
  let picture=asset(art[art[s.id].dish].plate),w=s.ps;
  if(ok(picture)){let x=s.px+(s.motion&&!still?p.mx*18:0),y=s.py+(s.motion&&!still?p.my*9:0);
   g.save();g.shadowColor='#01040cc9';g.shadowBlur=15;g.shadowOffsetY=10;g.drawImage(picture,x-w/2,y-w/3,w,w*2/3);g.restore();}
 }
 clock(g,s,now);snow(g,s,t,p);
 if(p.demo>=0){
  fireworks(g,p.demo-3);
  if(p.demo<3){
   dot(g,640,360,87,'#061527bd');text(g,3-Math.floor(p.demo),640,360,96,'#ffffff');
  }else if(p.demo<10){
   g.save();g.globalAlpha=clamp(Math.min((p.demo-3)*2,10-p.demo),0,1);
   rect(g,197,288,886,144,26,'#021123b0');text(g,s.greeting||'С Новым годом!',640,360,61,s.ink,838,'Georgia,serif');g.restore();
  }
 }
 if(p.compare>=0){
  let x=p.compare*1280;g.save();g.beginPath();g.rect(0,0,x,720);g.clip();raw(g,s,p,still);g.restore();
  rect(g,x-1,0,2,720,1,'#fff');dot(g,x,360,23,'#fff');text(g,'↔',x,360,22,'#061320');
 }
 g.restore();
}
