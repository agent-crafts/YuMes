import React, {useState} from 'react';
import useBaseUrl from '@docusaurus/useBaseUrl';
import days from '../../.generated/days.json';
import sections from '../../.generated/sidebar.json';
import intro from '../../.generated/handbook-home.json';
type Day=typeof days[number];
const disciplineIcons: Record<string,string> = {
 '01':'M12 2 2 7l10 5 10-5-10-5ZM2 12l10 5 10-5M2 17l10 5 10-5',
 '02':'M2 12h4l3-8 5 16 3-8h5',
 '03':'M3 3h18v13H8l-5 5V3Z',
 '04':'M4 5h16v14H4zM4 10h16M9 5v14',
 '05':'M12 3v18M5 7h14M5 17h14M5 7v10M19 7v10',
 '06':'M12 2 3 6v6c0 5 9 10 9 10s9-5 9-10V6l-9-4ZM8 12l3 3 5-6',
 '07':'M12 3v5M5 16v-4h14v4M12 8v4M2 16h6v5H2zM16 16h6v5h-6zM9 2h6v6H9z',
 '08':'M3 3h6v6H3zM15 15h6v6h-6zM9 6h9v9M15 12l3 3 3-3',
 '09':'M3 7h18v14H3zM8 7V3h8v4M3 13h18'
};
const disciplineDescriptions: Record<string,string> = {
 '01':'The core of agentic engineering.',
 '02':'Runtime visibility and reliable execution.',
 '03':'Stateful interactions and conversation management.',
 '05':'Reusable capabilities and persistent context.',
 '06':'Evaluation, safety and trustworthy agent behavior.',
 '07':'Coordination across agent systems.',
 '08':'Orchestration and durable workflows.',
 '09':'Applied engineering and customer outcomes.'
};
function JourneyIcon({id}:{id?:string}){
 return <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={id?disciplineIcons[id]??disciplineIcons['01']:'M12 5v16M12 5C9 3 5 3 2 4v15c4-1 7-1 10 2 3-3 6-3 10-2V4c-3-1-7-1-10 1Z'}/></svg>;
}

export default function HandbookHome({onSelect}:{onSelect:(day:Day)=>void}){
 const base=useBaseUrl('/');
 const [collapsed,setCollapsed]=useState<string[]>([]);
 const toggle=(id:string)=>setCollapsed(current=>current.includes(id)?current.filter(value=>value!==id):[...current,id]);
 return <article className="handbook-home"><header className="handbook-hero"><div className="handbook-hero-copy"><small className="eyebrow">YUMES LEARNING HUB</small><h1>{intro.title}</h1><p>{intro.description}</p><div className="handbook-hero-actions"><button type="button" onClick={()=>document.getElementById('handbook-journey')?.scrollIntoView({behavior:'smooth',block:'start'})}>→ Explore roadmap</button><a href="https://github.com/agent-crafts/YuMes" target="_blank" rel="noopener noreferrer">⌘ Open YuMes</a></div></div><svg className="handbook-hero-art" viewBox="0 0 600 250" fill="none" aria-hidden="true"><defs><pattern id="hero-grid" width="26" height="26" patternUnits="userSpaceOnUse"><path d="M26 0H0V26" stroke="currentColor" strokeOpacity=".12"/></pattern><radialGradient id="hero-glow"><stop stopColor="currentColor" stopOpacity=".24"/><stop offset="1" stopColor="currentColor" stopOpacity="0"/></radialGradient></defs><rect width="600" height="250" fill="url(#hero-grid)"/><ellipse cx="340" cy="125" rx="270" ry="160" fill="url(#hero-glow)"/><g stroke="currentColor" strokeOpacity=".45" strokeWidth="1.5"><path d="M105 48 250 22 390 65 490 118 545 210 420 207 235 220 90 210 180 120 105 48M250 22 180 120 320 125 390 65M250 22 320 125 490 118 420 207 320 125 235 220 180 120M90 210 235 220 420 207 545 210"/></g>{[[105,48],[250,22],[390,65],[490,118],[545,210],[420,207],[235,220],[90,210],[180,120]].map(([x,y])=><g key={x}><circle cx={x} cy={y} r="10" fill="var(--hero-node)" stroke="currentColor" strokeOpacity=".8"/><circle cx={x} cy={y} r="3.5" fill="currentColor"/></g>)}<circle cx="320" cy="125" r="34" fill="var(--hero-node)" stroke="currentColor"/><circle cx="320" cy="125" r="14" fill="currentColor"/><path d="M302 125h36M320 107v36" stroke="var(--hero-node)" strokeWidth="1.5"/></svg></header><h2 id="handbook-journey">Learning Journey</h2><div className="handbook-sections">{sections.map(section=>{
 const id=section.id.slice(0,2);
 const topics=section.topics.filter(topic=>topic.day!=null);
 const open=!collapsed.includes(section.id);
 const itemsId=`journey-${section.id}-topics`;
 return <section className="journey-card" key={section.id}>
  <header className="journey-card-header">
   <h3><button type="button" className="journey-card-toggle" aria-expanded={open} aria-controls={itemsId} onClick={()=>toggle(section.id)}><JourneyIcon id={id}/><span>{section.title}</span><svg className="journey-card-chevron" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true"><path d={open?"m6 9 6 6 6-6":"m9 6 6 6-6 6"}/></svg></button></h3><p>{disciplineDescriptions[id]}</p>
  </header>
  <ul className="journey-topics" id={itemsId} hidden={!open}>{topics.map(topic=>{
   const day=days.find(d=>d.number===topic.day);
   return <li key={topic.id}><button type="button" disabled={!day} onClick={()=>{if(day)onSelect(day)}}><span className="journey-topic-icon"><JourneyIcon/></span><span className="home-topic"><strong>{topic.title}</strong>{topic.subtitle&&<small>{topic.subtitle}</small>}</span></button></li>;
  })}</ul>
 </section>;
})}</div><h2>Shared resources</h2><div className="handbook-resources">{[['Glossary','glossary.md'],['References','references.md'],['Progress tracker','outline.md']].map(([label,file])=><a key={file} href={base+file} target="_blank" rel="noopener noreferrer">{label} ↗</a>)}<a href="https://github.com/agent-crafts/YuMes-FDE/blob/main/sdk/yumes-agentic.md" target="_blank" rel="noopener noreferrer">YuMes foundation ↗</a></div></article>
}
