async function movie(){
 if(!stage.captureStream||typeof MediaRecorder==='undefined')throw Error('Браузер без записи Canvas. Выберите живую открытку.');
 if(loading)throw Error('Дождитесь окончания замера.');
 const mime=['video/webm;codecs=vp9','video/webm;codecs=vp8','video/mp4','video/webm'].find(t=>MediaRecorder.isTypeSupported(t));
 if(!mime)throw Error('Нет подходящего формата видео в браузере');
 await readyImages();
 let snap=copy(s),c=document.createElement('canvas');c.width=1280;c.height=720;
 let g=c.getContext('2d'),stream=c.captureStream(30),chunks=[],rec,tickId,active=true;
 const modal=$('modal'),progress=$('modalTitle');$('options').replaceChildren();progress.textContent='Подготовка видео';
 node('p',$('options'),'Оставьте вкладку открытой. Кнопка «Закрыть» отменит запись.');
 const cleanup=()=>{clearTimeout(tickId);stream.getTracks().forEach(t=>t.stop());modal.removeEventListener('close',abort);if(modal.open)modal.close();loading=false};
 function abort(){active=false;if(rec&&rec.state!=='inactive')rec.stop();cleanup()}
 try{
  rec=new MediaRecorder(stream,{mimeType:mime,videoBitsPerSecond:6400000});loading=true;
  rec.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};
  rec.onerror=()=>{abort();ping('Запись видео прервалась. Попробуйте HTML.')};
  rec.onstop=()=>{
   cleanup();if(!active||!chunks.length)return;
   let file=new Blob(chunks,{type:mime}),name='Polaris.'+(mime.includes('mp4')?'mp4':'webm');
   menu('Видео готово',[[name,'Скачать 12 секунд без звука',()=>download(name,file)]]);
  };
  if(!modal.open)modal.showModal();modal.addEventListener('close',abort,{once:true});
  let t0=performance.now();
  function draw(){
   if(document.hidden){abort();return}
   let sec=(performance.now()-t0)/1000;
   progress.textContent='Запись   '+Math.min(12,Math.floor(sec))+' / 12 с';
   paint(g,snap,{u:(sec/snap.period)%1,t:sec,now:new Date(),demo:sec,compare:-1,still:false,mx:Math.sin(sec*.5),my:0});
   if(sec>=12)rec.stop();else tickId=setTimeout(draw,32);
  }
  rec.start();draw()
 }catch(err){abort();throw err}
}
