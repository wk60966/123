const fs=require('fs'),sharp=require('sharp');
(async()=>{
 const art={};
 for(const id of ['winter','classic','polar','alpine','moscow','pearl','royal','retro']){
  const meta=JSON.parse(fs.readFileSync('Assets/Scenes/'+id+'/scene.json','utf8'));
  const read=async(w,q)=>'data:image/jpeg;base64,'+(await sharp(meta.Wallpaper).resize(w).jpeg({quality:q}).toBuffer()).toString('base64');
  art[id]={title:meta.Name,img:await read(1920,91),thumb:await read(360,80),dish:meta.SaladImageUri.split('/')[2],anchor:meta.Anchors.salad,ink:meta.AccentColor};
 }
 for(const id of ['winter','classic'])art[id].plate='data:image/png;base64,'+(await sharp('Assets/Scenes/'+id+'/dish.png').resize(690).png().toBuffer()).toString('base64');
 const html=fs.readFileSync('Polaris/shell.html','utf8').replace('ASSETS_HERE',()=>JSON.stringify(art)).replace('CODE_HERE',()=>['model','winter','paint','export','interface'].map(k=>fs.readFileSync('Polaris/'+k+'.js','utf8')).join('\n'));
 fs.writeFileSync('Polaris-100.html',html);
})().catch(err=>{console.error(err);process.exitCode=1});
