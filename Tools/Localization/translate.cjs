const fs=require('fs'),path=require('path');
const root=process.cwd(), source=JSON.parse(fs.readFileSync('Tools/Localization/source.json','utf8'));
const bunker=JSON.parse(fs.readFileSync('Tools/Localization/bunker-reference.json','utf8'));
const norm=s=>s.trim().replace(/[‘’]/g,"'").replace(/ +/g,' ').toLowerCase();
const bmap=new Map(bunker.slice(1).map(r=>[norm(r[0]),r]));
const cachePath='Tools/Localization/translation-cache.json';let cache=fs.existsSync(cachePath)?JSON.parse(fs.readFileSync(cachePath)):{};
const review=JSON.parse(fs.readFileSync('Tools/Localization/reviewed-overrides.json','utf8'));
for(const row of review.overrides)for(let j=1;j<source.codes.length;j++){cache[source.codes[j]]??={};cache[source.codes[j]][row[0]]=row[j];}
for(const code of source.codes.slice(1))for(const [alias,key] of Object.entries(review.aliases))cache[code][alias]=cache[code][key];
for(const [code,items] of Object.entries(review.single||{}))Object.assign(cache[code],items);
async function translate(lines,lang,retry=0){
 const aliases=JSON.parse(fs.readFileSync('Tools/Localization/reviewed-overrides.json','utf8')).contextual;
 const q=lines.map(s=>aliases[s]||s).join('\n');const url='https://translate.googleapis.com/translate_a/single?client=gtx&sl=en&tl='+lang+'&dt=t&q='+encodeURIComponent(q);
 try{const r=await fetch(url,{signal:AbortSignal.timeout(30000)});if(!r.ok)throw Error('HTTP '+r.status);const d=await r.json();const result=d[0].map(x=>x[0]||'').join('').trim().split('\n');
 if(result.length!==lines.length){if(lines.length===1)return [result.join(' ')];const mid=Math.ceil(lines.length/2);return [...await translate(lines.slice(0,mid),lang),...await translate(lines.slice(mid),lang)];}return result;
 }catch(e){if(retry>=3)throw e;await new Promise(r=>setTimeout(r,1000*(retry+1)));return translate(lines,lang,retry+1);}
}
(async()=>{
 const jobs=[];
 for(let j=1;j<source.codes.length;j++){
  const code=source.codes[j];cache[code]??={};const missing=new Set();
  for(const e of source.entries){for(const s of e.en.split('\n').filter(x=>x.trim())){const k=s.trim();if(cache[code][k])continue;
    const b=bmap.get(norm(k));if(b&&b[j]?.trim()&&norm(b[j])!==norm(k))cache[code][k]=b[j].trim();
    else if(code==='es'&&e.es&&e.en===s)cache[code][k]=e.es.trim();else missing.add(k);}}
  let batch=[];let length=0;for(const s of missing){if(length+s.length>2300||batch.length>=24){jobs.push({code,lines:batch});batch=[];length=0;}batch.push(s);length+=s.length;}if(batch.length)jobs.push({code,lines:batch});
 }
 console.log('Translation batches: '+jobs.length);let next=0,done=0;
 async function worker(){while(next<jobs.length){const job=jobs[next++];const results=await translate(job.lines,job.code);job.lines.forEach((s,i)=>cache[job.code][s]=results[i]);fs.writeFileSync(cachePath,JSON.stringify(cache,null,2));console.log(++done+'/'+jobs.length+' '+job.code);}}
 await Promise.all(Array.from({length:4},worker));
 const entries=source.entries.map(e=>({key:e.key,texts:source.codes.map((code,j)=>j===0?e.en:e.en.split('\n').map(s=>{if(!s.trim())return s;const value=cache[code][s.trim()];if(!value)throw Error('Missing '+code+' '+s);return (s.match(/^\s*/)?.[0]||'')+value+(s.match(/\s*$/)?.[0]||'');}).join('\n'))}));
 for(const entry of entries)for(let j=1;j<source.codes.length;j++)if(entry.key.length>15){for(const action of ['PICK','PLACE','DROP','SEARCH','MAGNET','GOT IT','USE CASH','ITEM PROGRESS']){const translated=cache[source.codes[j]][action];if(translated)entry.texts[j]=entry.texts[j].replace(new RegExp('\\b'+action+'\\b','g'),translated);}}
 fs.writeFileSync('Assets/_LabSorting/Localization/Translations.json',JSON.stringify({codes:source.codes,entries},null,2));console.log('DONE '+entries.length+' entries x '+source.codes.length+' languages');
})().catch(e=>{console.error(e);process.exitCode=1});
