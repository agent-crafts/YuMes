import TheoryContents from './TheoryContents';
import useBaseUrl from '@docusaurus/useBaseUrl';
import React, {useEffect, useState} from 'react';
import sections from '../../.generated/sidebar.json';
import days from '../../.generated/days.json';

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
function DisciplineIcon({id}:{id:string}){
 return <svg className="discipline-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={disciplineIcons[id.slice(0,2)]??disciplineIcons['01']}/></svg>;
}
function StatusIcon({status}:{status:string}){
 return <svg className="topic-status-icon" data-status={status} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">{status==='planned'?<><rect x="6" y="10" width="12" height="10" rx="2"/><path d="M9 10V7a3 3 0 0 1 6 0v3"/></>:<><circle cx="12" cy="12" r="8"/>{status==='complete'?<path d="m8 12 3 3 5-6"/>:status==='in progress'?<circle cx="12" cy="12" r="3" fill="currentColor" stroke="none"/>:null}</>}</svg>;
}
export default function LearningSidebar({day,onSelect,onHome,theory,onBack,onAnchor}:{theory:boolean;onBack:()=>void;onAnchor:(anchor:string)=>void;day:Day|null;onHome:()=>void;onSelect:(day:Day)=>void}){
 const base=useBaseUrl('/');
 const activeSection=sections.find(section=>section.days.some(number=>number===day?.number))?.id??sections[0]?.id;
 const [expanded,setExpanded]=useState<string[]>(()=>activeSection?[activeSection]:[]);
 useEffect(()=>{if(activeSection)setExpanded(current=>current.includes(activeSection)?current:[...current,activeSection]);},[activeSection,day?.number,theory]);
 const toggle=(id:string)=>setExpanded(current=>current.includes(id)?current.filter(value=>value!==id):[...current,id]);
 return <nav aria-label="Learning path" className="days"><a className="brand" href={base} onClick={e=>{if(!e.ctrlKey&&!e.metaKey&&!e.shiftKey&&!e.altKey){e.preventDefault();onHome()}}}><span className="brand-mark"><img src={base+"img/favicon.svg"} width="36" height="36" alt="" /></span><div><strong>YuMes</strong><small>Learning Hub</small></div></a><div className="sidebar-scroll">{theory&&day?<TheoryContents key={day.slug} slug={day.slug} onBack={onBack} onAnchor={onAnchor}/>:sections.map(section=>{
 const open=expanded.includes(section.id);
 const headingId='sidebar-'+section.id;
 const itemsId=headingId+'-items';
 return <section className="sidebar-section curriculum-section" key={section.id} aria-labelledby={headingId}>
 <h3 className="discipline-heading" id={headingId}><button type="button" className="discipline-toggle" aria-expanded={open} aria-controls={itemsId} onClick={()=>toggle(section.id)}><DisciplineIcon id={section.id}/><span>{section.title}</span><svg className="discipline-chevron" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true"><path d={open?'m6 9 6 6 6-6':'m9 6 6 6-6 6'}/></svg></button></h3>
 <div className="sidebar-items curriculum-items" id={itemsId} hidden={!open}>{section.topics.map(topic=>{
 const d=days.find(d=>d.number===topic.day);
 const status=d?.status.trim().toLowerCase()??'planned';
 return <button type="button" className="curriculum-topic" key={topic.id} disabled={!d} aria-label={topic.title+', '+status} title={status} aria-current={d&&d.number===day?.number?'page':undefined} onClick={()=>{if(d)onSelect(d)}}><StatusIcon status={status}/><div><strong>{topic.title}</strong></div></button>;
 })}</div></section>;
 })}</div></nav>;
}
