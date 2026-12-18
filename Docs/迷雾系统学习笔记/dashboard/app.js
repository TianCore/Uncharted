'use strict';
(() => {
const {courses,sections,design} = window.LEARNING;
const $ = id => document.getElementById(id);
const main = $('main'), popup = $('popup');
const icons = {
 archive:'M3 4h18v5H3zM5 9v11h14V9M10 13h4',
 next:'M4 12h15m-6-6 6 6-6 6', go:'m9 6 6 6-6 6',
 search:'M17 10a7 7 0 1 1-14 0 7 7 0 1 1 14 0Zm-2 5 6 6',
 play:'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0ZM10 8l6 4-6 4z',
 book:'M12 6Q7 3 2 5v14q5-2 10 1 5-3 10-1V5q-5-2-10 1v14',
 pen:'M4 16 16.5 3.5a2.8 2.8 0 0 1 4 4L8 20l-5 1 1-5Zm10-10 4 4M4 16l4 4M14 20h7',
 check:'m4 12 5 5L20 6', close:'M6 6l12 12M18 6 6 18',
 add:'M5 12h14M12 5v14', download:'M12 3v12m-5-5 5 5 5-5M4 16v5h16v-5',
 upload:'M12 16V4m-5 5 5-5 5 5M4 16v5h16v-5',
 flag:'M5 22V4c5-4 9 4 15 0v11c-6 4-10-4-15 0',
 bulb:'M10 21h4m-5-4c0-3-4-4-4-8a7 7 0 0 1 14 0c0 4-4 5-4 8Zm3 0v-5m-2-2 2 2 2-2',
 doc:'M5 2h10l4 4v16H5zM14 2v5h5M9 12h6m-6 4h5',
 copy:'M8 8h12v13H8zM4 16V3h11', layers:'m2 7 10-5 10 5-10 5ZM2 12l10 5 10-5M2 17l10 5 10-5',
 mark:'M6 3h12v18l-6-4-6 4Z'
};
const icon = k=>`<svg aria-hidden="true" class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="${icons[k]}"/></svg>`;
document.querySelectorAll('[data-icon]').forEach(el=>el.outerHTML=icon(el.dataset.icon));
const esc = s=>String(s).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
const course = id=>courses.find(c=>c.id===id);
const ready = courses.filter(c=>c.file);
const title = c=>`第 ${c.id} 课 · ${esc(c.name)}`;
const storageKey = 'uncharted.exploration.learning.v1';
const empty = ()=>({version:1,done:[],review:[],notes:[],last:'',draft:'',draftCourse:''});
let state=empty(), timer, pendingImport, storageProtected=false;
function checked(data){
  const fail=()=>{throw Error('备份格式不匹配，未修改现有内容。')};
  if(!data || data.version!==1 || !Array.isArray(data.notes) || typeof data.draft!=='string' ||
     typeof data.last!=='string' || (data.last && !course(data.last))) fail();
  for(const k of ['done','review']){
    if(!Array.isArray(data[k]) || data[k].some(id=>!course(id) || (k==='done' && !course(id).file)))fail();
  }
  if(data.notes.some(n=>!n || typeof n.text!=='string' || !n.text.trim() || typeof n.course!=='string' ||
    (n.course && !course(n.course)) || !Number.isFinite(n.time) || isNaN(new Date(n.time).getTime()))) fail();
  return {version:1,done:[...new Set(data.done)],review:[...new Set(data.review)],last:data.last,draft:data.draft,draftCourse:course(data.draftCourse)?.id||'',
    notes:data.notes.map(({course,text,time})=>({course,text,time}))};
}
function warn(){
  $('warning').hidden=false;
  $('warning').textContent='浏览器暂时无法安全保存记录。关闭前请在「备份与恢复」中导出 JSON。';
}
try{
  const saved=localStorage.getItem(storageKey);
  if(saved)state=checked(JSON.parse(saved));
}catch{storageProtected=true;warn()}
function save(){
  if(storageProtected)return;
  try{localStorage.setItem(storageKey,JSON.stringify(state));$('warning').hidden=true}
  catch{warn()}
}
function notify(str){
  $('toast').textContent=str;$('toast').classList.add('visible');
  clearTimeout(timer); timer=setTimeout(()=>$('toast').classList.remove('visible'),2400);
}
function toggle(key,id){
  const list=state[key];
  if(list.includes(id))list.splice(list.indexOf(id),1);
  else list.push(id);
  save();
}
const done=id=>state.done.includes(id), review=id=>state.review.includes(id);
const resume=()=>ready.find(c=>c.id===state.last&&!done(c.id)) || ready.find(c=>!done(c.id)) || ready.find(c=>c.id===state.last) || ready[0];
const when=n=>new Date(n).toLocaleString('zh-CN',{month:'numeric',day:'numeric',year:'numeric',hour:'2-digit',minute:'2-digit'});
const demoBtn=c=>c.demo?`<button class="btn ghost" data-action="demo" data-id="${c.id}">${icon('play')}互动演示</button>`:'';
const searchBox=(hint)=>`<label class="search">${icon('search')}<input type="search" id="search" aria-label="${hint}" placeholder="${hint}"></label>`;
function courseRow(c){
  const status=done(c.id)?'已学完':c.file?'讲义':'预览';
  return `<a class="course ${c.file?'ready':''}" href="#lesson/${c.id}">
    <span class="num ${done(c.id)?'done':''}">${done(c.id)?icon('check'):c.id}</span>
    <div><strong>${esc(c.name)}</strong><small>${esc(c.question)}</small></div>
    <span class="status">${review(c.id)?'待复习 · ':''}${status}</span>${icon('go')}</a>`;
}
function overview(){
  const c=resume(), pct=Math.round(1000*state.done.length/courses.length)/10;
  const label=done(c.id)?'复习课程':c.id===state.last?'继续学习':'开始学习';
  main.innerHTML=`<div class="overview">
    <section class="hero">
      <div class="eyebrow"><i></i> UNITY 6 <b> / </b> URP 17</div>
      <h1>大世界迷雾系统</h1><p>${title(c)}</p>
      <div class="tools"><a class="btn primary" href="#lesson/${c.id}">${label}${icon('next')}</a>${demoBtn(c)}</div>
    </section>
    <section class="panel progress"><div class="row"><h2>学习进度</h2><span class="muted">共 ${courses.length} 课</span></div>
      <div class="stats">
        <div class="ring" style="--fill:${state.done.length/courses.length*360}deg"><div><b>${pct}<em>%</em></b><small>已学完</small></div></div>
        <div class="statlines">
          <div><i></i>已学完 <b>${state.done.length}</b></div>
          <div><i></i>待复习 <b>${state.review.length}</b></div>
          <div><i></i>个人笔记 <b id="note-count">${state.notes.length}</b></div>
        </div>
      </div>
      <div class="split foot"><span>已整理 ${ready.length} 课讲义</span><a href="#notes">查看笔记 ${icon('go')}</a></div>
    </section>
    <section class="panel roadmap">
      <div class="row route-head"><h2>课程路线</h2>${searchBox('搜索课程或知识点')}</div>
      <div class="filterline" id="filters">
        <button data-kind="all" aria-pressed="true">全部课程</button>
        <button data-kind="ready" aria-pressed="false">已有讲义</button>
        <button data-kind="review" aria-pressed="false">待复习</button>
      </div>
      <div id="results"></div>
    </section>
    <aside class="side">
      <section class="panel jot">
        <div class="row"><h2>${icon('pen')}随手记</h2><a href="#notes">全部笔记 ${icon('go')}</a></div>
        <form id="jot"><textarea id="draft" aria-label="随手记" placeholder="记下刚弄懂的概念，或下次想问的问题…" rows="4"></textarea>
        <div class="split"><select id="scope" aria-label="关联课程">${options(c.id)}</select>
        <button type="submit" class="btn primary compact" id="keep">保存笔记</button></div></form>
      </section>
      <section class="panel quiz"><div class="row"><h2>${icon('bulb')}随堂自测</h2><span class="muted">第 01 课</span></div>
      <p>地图每行有 6 格，格子 (2, 1) 对应的数组下标是多少？</p>
      <div class="choices">${[7,8,13].map(n=>`<button data-action="quiz" data-n="${n}">${n}</button>`).join('')}</div>
      <div id="answer" aria-live="polite"></div></section>
    </aside></div>`;
  let kind='all';
  function filter(){
    const q=$('search').value.trim().toLowerCase();
    const rows=courses.filter(v=>(kind==='all'||(kind==='ready'?v.file:review(v.id))) &&
      (v.id+v.name+v.question+v.html.replace(/<[^>]*>/g,'')).toLowerCase().includes(q));
    $('results').innerHTML=rows.map(courseRow).join('') ||
      `<p class="empty">${q?'没有匹配的课程。':'在课程页标记「待复习」后，可以在这里找到它。'}</p>`;
  }
  $('filters').onclick=e=>{
    if(!e.target.dataset.kind)return;
    kind=e.target.dataset.kind;
    for(const b of $('filters').children)b.setAttribute('aria-pressed',b.dataset.kind===kind);
    filter();
  };
  $('search').oninput=filter;filter();
  $('draft').value=state.draft;
  $('scope').value=state.draft && (state.draftCourse===''||course(state.draftCourse))?state.draftCourse:c.id;
  $('scope').onchange=()=>{state.draftCourse=$('scope').value;save()};
  $('keep').disabled=!state.draft.trim();
  $('draft').oninput=()=>{
    state.draft=$('draft').value;state.draftCourse=$('scope').value;
    $('keep').disabled=!state.draft.trim();save();
  };
  $('jot').onsubmit=e=>{
    e.preventDefault();
    if(!$('draft').value.trim())return;
    state.notes.unshift({course:$('scope').value,text:$('draft').value.trim(),time:Date.now()});
    $('draft').value='';state.draft='';$('keep').disabled=true;
    $('note-count').textContent=state.notes.length;
    save();notify('已加入我的笔记');
  };
}
function options(id){
  return '<option value="">不关联课程</option>'+courses.map(c=>`<option value="${c.id}" ${c.id===id?'selected':''}>${c.id} · ${esc(c.name)}</option>`).join('');
}

function sidebar(isDesign,id){
  const items=isDesign?sections:courses;
  return `<aside class="panel contents"><h2>${icon(isDesign?'layers':'book')}${isDesign?'方案目录':'课程目录'}</h2>
    ${items.map(v=>`<a class="${v.id===id?'current':''}" href="#${isDesign?'design':'lesson'}/${v.id}">
      <span>${isDesign?v.id.padStart(2,'0'):v.id}</span>${esc(v.name)}
      ${!isDesign&&done(v.id)?icon('check'):''}</a>`).join('')}
    <a class="source" href="${isDesign?design:'README.md'}" target="_blank" rel="noopener">${icon('doc')}打开 Markdown 原文</a>
  </aside>`;
}
function refLinks(c){
  return c.refs.map(ref=>`<a href="#design/${ref}">方案第 ${ref} 节 ${icon('go')}</a>`).join('');
}
function preview(c){
  return `<div class="callout"><b>技术方案预览</b><p>${esc(c.question)}</p>本课讲义尚未整理。可以先阅读下面的设计章节，把疑问记在本课。</div>`+
  c.refs.map(ref=>{
    const s=sections.find(v=>v.id===ref.split('.')[0]);
    return s.parts[ref]||`<h2>${s.id}. ${esc(s.name)}</h2>`+s.html;
  }).join('');
}
function proseEnhance(){
  for(const table of main.querySelectorAll('article table')){
    const w=document.createElement('div');w.className='tablebox';table.before(w);w.append(table);
  }
  for(const pre of main.querySelectorAll('article pre')){
    const code=pre.querySelector('code');
    if(!code)continue;
    const lang=code.className.replace('language-','');
    const copy=document.createElement('div');copy.className='copyline';
    copy.innerHTML=`<span>${esc(lang==='csharp'?'C#':lang.toUpperCase())}</span><button data-action="copy">${icon('copy')}复制</button>`;
    pre.before(copy);
    if(lang==='csharp'||lang==='hlsl'){
      code.innerHTML=code.textContent.split(/(\/\/[^\n]*|"[^"\n]*"|\b(?:bool|void|byte|float|int|using|public|class|private|readonly|if|new|return|true|false|throw|get|set|checked|interface)\b)/g)
        .map((s,i)=>i%2?`<span class="${s.startsWith('//')?'comment':s.startsWith('"')?'string':'kw'}">${esc(s)}</span>`:esc(s)).join('');
    }
  }
}
function lesson(c){
  if(c.file && state.last!==c.id){state.last=c.id;save()}
  const completion=c.file?`<button class="btn ${done(c.id)?'donebtn':'primary'}" data-action="complete" data-id="${c.id}">${icon('check')}${done(c.id)?'已学完 · 撤销':'标记学完'}</button>`:'';
  const next=courses[courses.indexOf(c)+1], count=state.notes.filter(n=>n.course===c.id).length;
  main.innerHTML=`<div class="reader">${sidebar(false,c.id)}<section class="panel page">
    <div class="eyebrow">第 ${c.id} 课　/　${c.file?'课程讲义':'预习'}</div>
    <h1>${esc(c.name)}</h1>
    <div class="tools">${demoBtn(c)}
     <button class="btn" data-action="write" data-id="${c.id}">${icon('pen')}记笔记</button>
     <button class="btn" data-action="review" data-id="${c.id}" aria-pressed="${review(c.id)}">${icon('mark')}${review(c.id)?'已标待复习':'待复习'}</button>
     ${completion}</div>
    <div class="refs">${refLinks(c)} <a href="#notes/${c.id}">本课笔记 (${count}) ${icon('go')}</a>
    ${c.file?`<a href="${esc(c.file)}" target="_blank" rel="noopener">讲义原文 ${icon('doc')}</a>`:''}</div>
    <article>${c.file?c.html:preview(c)}</article>
    <div class="end tools">${completion}<button class="btn" data-action="write" data-id="${c.id}">${icon('pen')}记笔记</button>
    ${next?`<a href="#lesson/${next.id}">${next.file?'下一课':'预览下节'} · ${esc(next.name)} ${icon('next')}</a>`:''}</div>
  </section></div>`;
  proseEnhance();
}
function designPage(ref){
  const s=sections.find(s=>s.id===ref.split('.')[0])||sections[0], next=sections[sections.indexOf(s)+1];
  main.innerHTML=`<div class="reader">${sidebar(true,s.id)}<section class="panel page">
    <div class="eyebrow">大世界迷雾系统　/　技术方案　V1.0</div>
    <h1>${s.id}. ${esc(s.name)}</h1>
    <article>${s.html}</article>
    <div class="end tools"><a href="#home">返回学习总览</a>
    ${next?`<a href="#design/${next.id}">下一节 · ${esc(next.name)} ${icon('next')}</a>`:''}</div>
  </section></div>`;
  proseEnhance();
  if(ref.includes('.'))[...main.querySelectorAll('h3')].find(v=>v.textContent.startsWith(ref+' '))?.scrollIntoView();
}
function notes(scope){
  main.innerHTML=`<section class="panel notebook">
    <div class="row"><h1>我的笔记</h1><button class="btn primary" data-action="write" data-id="${course(scope)?.id||''}">${icon('add')}新建笔记</button></div>
    <div class="tools">${searchBox('搜索笔记或课程')}<select id="note-scope" aria-label="筛选课程"><option value="all">全部课程</option>${options(scope)}</select>
    <button class="btn" data-action="markdown">${icon('download')}导出 Markdown</button></div>
    <div id="results"></div>
  </section>`;
  function filter(){
    const q=$('search').value.trim().toLowerCase(), match=$('note-scope').value;
    $('results').innerHTML=state.notes.map((n,i)=>{
      const c=course(n.course);
      if(match!=='all'&&match!==n.course || !(n.text+(c?.name||'')).toLowerCase().includes(q))return '';
      return `<section class="entry"><div class="row">
       ${c?`<a href="#lesson/${c.id}">${title(c)} ${icon('go')}</a>`:'<b>随手记</b>'}
       <span class="muted">${when(n.time)}</span></div>
       <p>${esc(n.text)}</p><div class="tools"><button data-action="write" data-index="${i}">${icon('pen')}编辑</button>
       <button data-action="delete" data-index="${i}">删除</button></div></section>`;
    }).join('')||`<p class="empty">${state.notes.length?'没有符合条件的笔记。':'还没有保存的笔记。写下一个问题，复习时再回来补上答案。'}</p>`;
  }
  if(scope==='free')$('note-scope').value='';
  $('search').oninput=filter;
  $('note-scope').onchange=()=>{
    const selection=$('note-scope').value;
    history.replaceState(null,'',selection==='all'?'#notes':'#notes/'+(selection||'free'));
    main.querySelector('[data-action=write]').dataset.id=course(selection)?.id||'';
    filter();
  };
  filter();
}
function modal(heading,body,wide=false){
  popup.className=wide?'large':'';
  popup.innerHTML=`<div class="row"><h2 id="pop-title">${heading}</h2>
    <button class="x" aria-label="关闭" data-action="close">${icon('close')}</button></div>${body}`;
  if(!popup.open)popup.showModal();
}
popup.onclose=()=>{popup.replaceChildren();pendingImport=null};
function changeNote(id,i){
  const n=state.notes[i];
  modal(n?'编辑笔记':'新建笔记',`<form id="edit">
    <label>关联课程<select id="for-course">${options(n?.course??id)}</select></label>
    <label>内容<textarea id="body" rows="7" placeholder="写下你的理解、代码或疑问…" autofocus required></textarea></label>
    <div class="tools end"><button class="btn" type="button" data-action="close">取消</button>
    <button type="submit" class="btn primary">保存笔记</button></div></form>`);
  $('body').value=n?.text||'';
  $('body').focus();
  $('edit').onsubmit=e=>{
    e.preventDefault();
    const text=$('body').value.trim();if(!text){$('body').focus();return}
    const entry={course:$('for-course').value,time:Date.now(),text};
    if(n)state.notes.splice(i,1);state.notes.unshift(entry);
    save();popup.close();updatedNotes();notify('笔记已保存');
  };
}
function updatedNotes(){
  if($('note-scope'))$('note-scope').onchange();
  else if(main.querySelector('.refs')){
    const id=location.hash.split('/')[1]||resume().id;
    const link=main.querySelector('.refs a[href^="#notes/"]');
    if(link)link.innerHTML=`本课笔记 (${state.notes.filter(n=>n.course===id).length}) ${icon('go')}`;
  }
}
function download(md){
  const body=md?'# 大世界迷雾系统 · 我的笔记\n\n'+courses.map(c=>`- [${done(c.id)?'x':' '}] ${title(c)}${review(c.id)?'（待复习）':''}`).join('\n')+
    '\n\n'+state.notes.map(n=>`## ${n.course?title(course(n.course)):'随手记'}　${when(n.time)}\n\n${n.text}`).join('\n\n')+
    (state.draft?'\n\n## 随手记草稿\n\n'+state.draft:''):JSON.stringify(state,null,2);
  const url=URL.createObjectURL(new Blob([body],{type:md?'text/markdown;charset=utf-8':'application/json'}));
  const a=document.createElement('a');a.href=url;
  a.download='迷雾学习记录-'+new Date().toISOString().slice(0,10)+(md?'.md':'.json');
  document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(url),30000);
}
function backup(){
  modal('备份与恢复',`<p>个人进度与笔记保存在当前浏览器中。移动目录、清理数据或换浏览器前，请导出 JSON 备份。</p>
    <div class="tools"><button class="btn primary" data-action="json">${icon('download')}导出 JSON</button>
    <button class="btn" data-action="markdown">${icon('doc')}导出 Markdown</button></div>
    <div class="import"><h3>从 JSON 恢复</h3>
    <input type="file" id="file" accept=".json,application/json" aria-label="选择学习记录备份">
    <p role="status" id="inspect"></p><button class="btn primary" data-action="restore" id="restore" disabled>确认替换当前记录</button></div>`);
  $('file').onchange=async e=>{
    const f=e.target.files[0];$('restore').disabled=true;pendingImport=null;
    if(!f)return;
    try{
      const data=checked(JSON.parse(await f.text()));
      if(!$('file') || $('file').files[0]!==f)return;
      pendingImport=data;
      $('inspect').textContent=`备份中有 ${data.notes.length} 条笔记、${data.done.length} 课已学完。确认后会覆盖当前的 ${state.notes.length} 条笔记、草稿和进度。`;
      $('restore').disabled=false;
    }catch{if($('inspect'))$('inspect').textContent='无法读取这份备份。请检查文件及课程编号，现有记录未变更。'}
  };
}

const current=()=>location.hash.slice(1).split('/');
function render(){
  if(popup.open)popup.close();
  let [view,id='']=current();
  if(!['notes','design','lesson'].includes(view))view='home';
  for(const a of document.querySelectorAll('nav a')){
    if(a.dataset.view===view)a.setAttribute('aria-current','page');else a.removeAttribute('aria-current');
  }
  if(view==='lesson'){
    const c=course(id)||resume();
    if(id!==c.id)history.replaceState(null,'','#lesson/'+c.id);
    lesson(c);
  }
  else if(view==='design')designPage(id);
  else if(view==='notes')notes(id);
  else overview();
  document.title=(main.querySelector('h1')?.textContent||'学习总览')+' · 探索手记';
}
document.addEventListener('click',async e=>{
  const b=e.target.closest('button[data-action]');if(!b)return;
  const {action,id,index}=b.dataset,c=course(id);
  switch(action){
    case 'demo':
      modal(title(c),`<p>点击格子移动角色，观察探索记录和迷雾的变化。</p><iframe title="${esc(c.name)}演示" src="${esc(c.demo)}"></iframe><a href="${esc(c.demo)}" target="_blank" rel="noopener">在新窗口打开 ${icon('next')}</a>`,true);
      break;
    case 'close':popup.close();break;
    case 'quiz':{
      const correct=b.dataset.n==='8';
      for(const el of b.parentElement.children)el.removeAttribute('class');
      b.className=correct?'right':'wrong';
      $('answer').textContent=correct?'答对了！先跳过 1 行，再向右数 2 格。1 × 6 + 2 = 8。':'再试一次。下标从 0 开始，行号乘每行的格子数，再加列号。';
      break;
    }
    case 'write':changeNote(id,Number(index));break;
    case 'delete':
      modal('删除这条笔记？',`<p class="excerpt">${esc(state.notes[index].text.slice(0,120))}</p>
        <div class="tools end"><button class="btn" data-action="close">取消</button><button class="btn danger" data-action="confirm" data-index="${index}">确认删除</button></div>`);break;
    case 'confirm':state.notes.splice(Number(index),1);save();popup.close();updatedNotes();notify('已删除');break;
    case 'backup':backup();break;
    case 'markdown':case 'json':download(action==='markdown');break;
    case 'restore':
      if(pendingImport){
        state=pendingImport;storageProtected=false;save();popup.close();render();notify('已恢复学习记录');
      }break;
    case 'complete':case 'review':{
      const mark=action==='complete';
      if(mark&&!c.file)return;
      toggle(mark?'done':'review',id);
      for(const button of main.querySelectorAll('[data-action="'+action+'"]')){
        if(mark){
          button.className='btn '+(done(id)?'donebtn':'primary');
          button.innerHTML=icon('check')+(done(id)?'已学完 · 撤销':'标记学完');
        }else{
          button.setAttribute('aria-pressed',review(id));
          button.innerHTML=icon('mark')+(review(id)?'已标待复习':'待复习');
        }
      }
      if(mark)main.querySelector('.contents .current').innerHTML=`<span>${id}</span>${esc(c.name)}${done(id)?icon('check'):''}`;
      notify(mark?(done(id)?'已记录完成进度':'已撤销学完标记'):(review(id)?'已加入待复习':'已移出待复习'));
      break;
    }
    case 'copy':{
      const code=b.parentElement.nextElementSibling.querySelector('code');
      try{await navigator.clipboard.writeText(code.textContent);notify('代码已复制')}
      catch{
        const range=document.createRange();range.selectNodeContents(code);
        getSelection().removeAllRanges();getSelection().addRange(range);
        notify('代码已选中，按 Ctrl+C 复制');
      }break;
    }
  }
});
window.addEventListener('hashchange',()=>{window.scrollTo(0,0);render()});
render();
})();
