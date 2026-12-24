import TheoryContents from './TheoryContents';
import useBaseUrl from '@docusaurus/useBaseUrl';
import React, {useEffect, useState} from 'react';
import sections from '../../.generated/sidebar.json';
import topics from '../../.generated/topics.json';

type Topic=typeof topics[number];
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
function DisciplineIcon({id}:{id:string}){
 return <svg className="discipline-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={disciplineIcons[id.slice(0,2)]??disciplineIcons['01']}/></svg>;
}
export default function LearningSidebar({topic,onSelect,onHome,theory,onBack,onAnchor}:{theory:boolean;onBack:()=>void;onAnchor:(anchor:string)=>void;topic:Topic|null;onHome:()=>void;onSelect:(topic:Topic)=>void}){
 const base=useBaseUrl('/');
 const activeSection=sections.find(section=>(section.topics??[]).some(item=>item.slug===topic?.slug))?.id??sections[0]?.id;
 const [expanded,setExpanded]=useState<string[]>(()=>activeSection?[activeSection]:[]);
 useEffect(()=>{if(activeSection)setExpanded(current=>current.includes(activeSection)?current:[...current,activeSection]);},[activeSection,topic?.slug,theory]);
 const toggle=(id:string)=>setExpanded(current=>current.includes(id)?current.filter(value=>value!==id):[...current,id]);
 return <nav id="learning-path" aria-label="Learning path" className="learning-path"><a className="brand" href={base} onClick={e=>{if(!e.ctrlKey&&!e.metaKey&&!e.shiftKey&&!e.altKey){e.preventDefault();onHome()}}}><span className="brand-mark"><img src={base+"img/favicon.svg"} width="36" height="36" alt="" /></span><div><strong>YuMes</strong><small>Learning Hub</small></div></a><div className="sidebar-scroll">{theory&&topic?<TheoryContents key={topic.slug} slug={topic.slug} onBack={onBack} onAnchor={onAnchor}/>:sections.map(section=>{
 const open=expanded.includes(section.id);
 const headingId='sidebar-'+section.id;
 const itemsId=headingId+'-items';
 return <section className="sidebar-section curriculum-section" key={section.id} aria-labelledby={headingId}>
 <h3 className="discipline-heading" id={headingId}><button type="button" className="discipline-toggle" aria-expanded={open} aria-controls={itemsId} onClick={()=>toggle(section.id)}><DisciplineIcon id={section.id}/><span>{section.title}</span><svg className="discipline-chevron" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true"><path d={open?'m6 9 6 6 6-6':'m9 6 6 6-6 6'}/></svg></button></h3>
 <div className="sidebar-items curriculum-items" id={itemsId} hidden={!open}>{(section.topics??[]).every(topic=>topic.slug===null)&&<small className="coming-soon">Coming soon</small>}{(section.topics??[]).filter(item=>item.slug!=null).map(item=>{
 const d=topics.find(d=>d.slug===item.slug);
 const status=d?.status.trim().toLowerCase()??'planned';
 return <button type="button" className="curriculum-topic" key={item.slug} disabled={!d} aria-label={item.title+', '+status} title={status} aria-current={d&&d.slug===topic?.slug?'page':undefined} onClick={()=>{if(d)onSelect(d)}}><div><strong>{item.title}</strong></div></button>;
 })}</div></section>;
 })}</div></nav>;
}
