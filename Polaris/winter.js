let touches=[],season=0;
function winterFX(g,s,t,now,p){
 if(s.tree){
  g.save();
  let x=s.treeX,y=643;
  g.translate(x,y);
  g.scale(s.treeSize/100,s.treeSize/100);
  rect(g,-12,-95,24,112,3,'#562e1f');
  for(let k=0;k<8;k++){
   let h=-375+44*k,w=43+k*17;
   g.save();g.translate(Math.sin(t*.58)*2*(8-k)/8,h);
   let fill=g.createLinearGradient(-w,0,w,85);fill.addColorStop(0,'#487568');fill.addColorStop(.52,'#133e35');fill.addColorStop(1,'#061b24');
   g.fillStyle=fill;g.beginPath();g.moveTo(0,-16);
   for(let i=0;i<36;i++){let f=i/35;g.lineTo(w*(1-2*f),83-23*Math.sin(Math.PI*f)+Math.sin(i*2.6)*6);}
   g.closePath();g.fill();
   for(let j=0;j<90;j++){
    let f=(j%18)/17,b=(1+Math.floor(j/18))/5,ax=(2*f-1)*b*w,ay=b*(63+17*Math.abs(2*f-1));
    g.strokeStyle=j%4===0?'#d9fff34d':'#3e756460';g.beginPath();g.moveTo(ax,ay);g.lineTo(ax+(f-.5)*24,ay+12);g.stroke();
   }
   for(let j=1;j<=6;j++){
    let f=j/7,ax=(2*f-1)*w,ay=59-16*Math.cos(f*2*Math.PI);
    let col=[s.ink,s.bauble,s.accent][(k+j)%3];
    g.globalAlpha=.72+.27*Math.sin(t*2+j*3+k*5);
    glow(g,ax,ay,18,col);dot(g,ax,ay,j%2?4:6,col);dot(g,ax-1,ay-1,1.8,'#ffffeb');
   }
   g.restore();
  }
  glow(g,0,-410,54,s.ink+'c0');ray(g,0,-410,32,s.ink);g.restore();
 }
 if(s.settle&&s.snow&&s.clock&&s.face!==1){
  let base=s.y-s.clockSize*.48,half=s.clockSize*(s.seconds?1.69:1.13),density=(.46+.54*Math.min(t/20,1))*s.snow;
  g.save();g.lineCap='round';g.strokeStyle='#e3f7ffcc';
  for(let i=0;i<100;i++){
   let x=s.x+half*(i/50-1),k=1;
   for(let mark of touches)k=Math.min(k,clamp((Math.hypot(x-mark.x,base-mark.y)+mark.age*19)/78,0,1));
   g.lineWidth=(2.7+Math.sin(i*.27)*1.3+Math.cos(i*.77)*.42)*k*density+.01;
   g.beginPath();g.moveTo(x,base);g.lineTo(x+half/50,base+.65);g.stroke();
  }g.restore();
 }
 if(s.frost&&touches.length&&!p.still){
  g.save();g.globalCompositeOperation='screen';
  for(let m of touches.filter((_,i)=>!(i%3))){g.globalAlpha=Math.max(0,.29-m.age*.08);glow(g,m.x,m.y,23,s.ink)}
  g.restore();
 }
}
function veil(g,s){
 if(!s.frost||!touches.length)return 1;
 let v=1;for(let mark of touches)v=Math.min(v,clamp((Math.hypot(mark.x-g.x,mark.y-g.y)+mark.age*32-17)/119,.025,1));
 return v;
}
function stageTime(s,date){
 if(!s.rotate)return s;
 let h=date.getHours(),slot=h<7||h>=22?3:h<12?0:h<18?1:2;
 return {...s,light:[14,8,66,21][slot],dusk:[5,0,24,52][slot],aurora:[0,0,14,60][slot],fire:slot>=2};
}
function monthPanel(g,now,tile){
 let x=tile.X,y=clamp(tile.Y,145,575),year=now.getFullYear(),month=now.getMonth(),off=(new Date(year,month,1).getDay()+6)%7;
 rect(g,x-170,y-141,340,282,18,'#061426dc');
 text(g,now.toLocaleDateString('ru-RU',{year:'numeric',month:'long'}),x,y-112,22,tile.Color,310);
 ['Пн','Вт','Ср','Чт','Пт','Сб','Вс'].forEach((w,i)=>text(g,w,x+(i-3)*43,y-77,14,s.accent));
 for(let d=1;d<=new Date(year,month+1,0).getDate();d++){
  let col=(d-1+off)%7,row=Math.floor((d-1+off)/7),px=x+(col-3)*43,py=y-43+row*31;
  if(now.getDate()===d)dot(g,px,py,15,s.accent);
  text(g,d,px,py,17,now.getDate()===d?'#061426':tile.Color);
 }
}
