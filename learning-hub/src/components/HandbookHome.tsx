import React, {useState} from 'react';
import allTopics from '../../.generated/topics.json';
import sections from '../../.generated/sidebar.json';
import intro from '../../.generated/handbook-home.json';
type Topic=typeof allTopics[number];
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
 '04':'Knowledge retrieval and context design.',
 '05':'Reusable capabilities and persistent context.',
 '06':'Evaluation, safety and trustworthy agent behavior.',
 '07':'Coordination across agent systems.',
 '08':'Orchestration and durable workflows.',
 '09':'Applied engineering and customer outcomes.'
};
const learningMethod=['Understand','Design','Implement','Validate','Demonstrate'];
function JourneyIcon({id}:{id?:string}){
 return <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={id?disciplineIcons[id]??disciplineIcons['01']:'M12 5v16M12 5C9 3 5 3 2 4v15c4-1 7-1 10 2 3-3 6-3 10-2V4c-3-1-7-1-10 1Z'}/></svg>;
}

export default function HandbookHome({onSelect}:{onSelect:(topic:Topic)=>void}){
 const [collapsed,setCollapsed]=useState<string[]>(()=>sections.filter(section=>!(section.topics??[]).some(topic=>topic.slug!=null)).map(section=>section.id));
 const toggle=(id:string)=>setCollapsed(current=>current.includes(id)?current.filter(value=>value!==id):[...current,id]);
 const firstTopic=allTopics.find(topic=>sections.some(section=>(section.topics??[]).some(item=>item.slug===topic.slug)));
 return <article className="handbook-home"><header className="handbook-hero"><div className="handbook-hero-copy"><small className="eyebrow">YUMES LEARNING HUB</small><h1>{intro.title}</h1><p>{intro.description}</p><p className="hero-encouragement">Build confidence one idea at a time: understand the concept, try it in practice, and decide how it applies to your work.</p><div className="handbook-hero-actions">{firstTopic&&<button type="button" onClick={()=>onSelect(firstTopic)}>Start with {firstTopic.title}<span aria-hidden="true">→</span></button>}<a href="https://github.com/agent-crafts/YuMes" target="_blank" rel="noopener noreferrer">Explore the YuMes project ↗</a></div></div><aside className="hero-learning-method" aria-label="A practical learning cycle"><small>HOW TO USE THIS HANDBOOK</small><h2>Learn with intention</h2><p>Move from a clear mental model to evidence you can explain.</p><ol>{learningMethod.map((step,index)=><li key={step}><span>{String(index+1).padStart(2,'0')}</span>{step}</li>)}</ol></aside></header><h2 id="handbook-journey">Choose a learning discipline</h2><p className="journey-intro">Start with the foundations, then follow the ideas that matter to your work.</p><div className="handbook-sections">{sections.map(section=>{
 const id=section.id.slice(0,2);
 const topics=(section.topics??[]).filter(topic=>topic.slug!=null);
 const open=!collapsed.includes(section.id);
 const itemsId=`journey-${section.id}-topics`;
 return <section className="journey-card" key={section.id} onClick={event=>{if(!(event.target as Element).closest("button"))toggle(section.id)}}>
  <header className="journey-card-header">
   <h3><button type="button" className="journey-card-toggle" aria-expanded={open} aria-controls={itemsId} onClick={()=>toggle(section.id)}><JourneyIcon id={id}/><span>{section.title}</span><svg className="journey-card-chevron" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true"><path d={open?"m6 9 6 6 6-6":"m9 6 6 6-6 6"}/></svg></button></h3><p>{topics.length?disciplineDescriptions[id]:"Coming soon"}</p>
  </header>
  <ul className="journey-topics" id={itemsId} hidden={!open||!topics.length}>{topics.map(topic=>{
   const selected=allTopics.find(item=>item.slug===topic.slug);
   return <li key={topic.slug}><button type="button" disabled={!selected} onClick={()=>{if(selected)onSelect(selected)}}><span className="journey-topic-icon"><JourneyIcon/></span><span className="home-topic"><strong>{topic.title}</strong>{topic.subtitle&&<small>{topic.subtitle}</small>}</span></button></li>;
  })}</ul>
 </section>;
})}</div></article>
}
