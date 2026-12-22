import TheoryContents from './TheoryContents';
import useBaseUrl from '@docusaurus/useBaseUrl';
import React from 'react';
import sections from '../../.generated/sidebar.json';
import days from '../../.generated/days.json';
type Day=typeof days[number];
export default function LearningSidebar({day,onSelect,onHome,theory,onBack,onAnchor}:{theory:boolean;onBack:()=>void;onAnchor:(anchor:string)=>void;day:Day|null;onHome:()=>void;onSelect:(day:Day)=>void}){
 const base=useBaseUrl("/");
 return <nav aria-label="Learning path" className="days"><a className="brand" href={base} onClick={e=>{if(!e.ctrlKey&&!e.metaKey&&!e.shiftKey&&!e.altKey){e.preventDefault();onHome()}}}><span className="brand-mark"><img src={base+"img/favicon.svg"} width="36" height="36" alt="" /></span><div><strong>YuMes</strong><small>Learning Hub</small></div></a><div className="sidebar-scroll">{theory&&day?<TheoryContents key={day.slug} slug={day.slug} onBack={onBack} onAnchor={onAnchor}/>:sections.map(section=><section className="sidebar-section" key={section.id} aria-labelledby={'sidebar-'+section.id}><div className="path-heading"><h3 id={'sidebar-'+section.id}>{section.title}</h3></div><div className="sidebar-items">{section.topics.map(topic=>{const d=days.find(d=>d.number===topic.day);return <button type="button" key={topic.id} disabled={!d} aria-current={d?.number===day?.number&&d?'page':undefined} onClick={()=>{if(d)onSelect(d)}}><div><strong>{topic.title}</strong>{topic.subtitle&&<small className="topic-subtitle">{topic.subtitle}</small>}{(!d||d.status.trim().toLowerCase()!=='complete')&&<small className="day-status" data-status={d?.status.trim().toLowerCase()??'planned'}>{d?.status??'Planned'}</small>}</div></button>})}</div></section>)}</div></nav>
}
