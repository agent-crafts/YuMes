import React,{useEffect,useMemo,useRef,useState} from 'react';
import useBaseUrl from '@docusaurus/useBaseUrl';
import {createSearch} from '../search/searchEngine';
import type {SearchEntry} from '../search/types';
const categories=['All','Chapter','Learn','Explore','Lab','Resource'];
function Highlight({value,query}:{value:string;query:string}){
 const words=query.trim().split(/\s+/).filter(Boolean).map(w=>w.replace(/[.*+?^${}()|[\]\\]/g,'\\$&'));
 if(!words.length)return <>{value}</>;
 const regex=new RegExp('('+words.join('|')+')','gi');
 return <>{value.split(regex).map((part,n)=>n%2?<mark key={n}>{part}</mark>:<React.Fragment key={n}>{part}</React.Fragment>)}</>;
}
export default function GlobalSearch({onSelect}:{onSelect:(entry:SearchEntry)=>void}){
 const base=useBaseUrl('/');
 const [open,setOpen]=useState(false),[query,setQuery]=useState(''),[category,setCategory]=useState('All'),[active,setActive]=useState(0);
 const [entries,setEntries]=useState<SearchEntry[]|null>(null),[error,setError]=useState(false);
 const [sidebarOpen,setSidebarOpen]=useState(true);
 const dialog=useRef<HTMLDialogElement>(null),input=useRef<HTMLInputElement>(null),trigger=useRef<HTMLButtonElement>(null);
 useEffect(()=>{const handler=(e:KeyboardEvent)=>{if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'){e.preventDefault();setOpen(true)}};window.addEventListener('keydown',handler);return()=>window.removeEventListener('keydown',handler)},[]);
 useEffect(()=>{if(open){dialog.current?.showModal();input.current?.focus()}else if(dialog.current?.open){dialog.current.close();trigger.current?.focus()}},[open]);
 useEffect(()=>{if(!open||entries)return;const controller=new AbortController();setError(false);fetch(base+'search-index.json',{signal:controller.signal}).then(r=>{if(!r.ok)throw Error('Search unavailable');return r.json()}).then(setEntries).catch(e=>{if(e.name!=='AbortError')setError(true)});return()=>controller.abort()},[open,entries,base]);
 const search=useMemo(()=>entries?createSearch(entries):null,[entries]);
 const results=useMemo(()=>query.trim()&&search?search(query,category):[],[query,category,search]);
 useEffect(()=>setActive(0),[query,category]);
 useEffect(()=>{dialog.current?.querySelector('[data-active="true"]')?.scrollIntoView({block:'nearest'})},[active]);
 const select=(entry:SearchEntry)=>{setOpen(false);onSelect(entry)};
 return <><button type="button" className="sidebar-toggle" aria-label={sidebarOpen?'Close sidebar':'Open sidebar'} title={sidebarOpen?'Close sidebar':'Open sidebar'} aria-expanded={sidebarOpen} aria-controls="learning-path" onClick={()=>setSidebarOpen(open=>!open)}><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" aria-hidden="true"><path d="M4 6h16M4 12h16M4 18h16"/></svg></button><button ref={trigger} type="button" className="global-search-trigger" onClick={()=>setOpen(true)} aria-label="Search handbook (Control or Command K)"><svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/></svg><span>Search handbook...</span><kbd>Ctrl K</kbd></button>
 <dialog ref={dialog} className="global-search-dialog" aria-label="Search handbook" onCancel={e=>{e.preventDefault();setOpen(false)}} onClick={e=>{if(e.target===dialog.current)setOpen(false)}}>
 <div className="global-search-inner"><div className="global-search-input"><input ref={input} aria-label="Search handbook content" placeholder="Search concepts, lessons, labs..." value={query} onChange={e=>setQuery(e.target.value)} onKeyDown={e=>{if(e.key==='ArrowDown'||e.key==='ArrowUp'){e.preventDefault();setActive(a=>Math.max(0,Math.min(results.length-1,a+(e.key==='ArrowDown'?1:-1))))}else if(e.key==='Enter'&&results[active]){e.preventDefault();select(results[active])}}}/><button type="button" onClick={()=>setOpen(false)} aria-label="Close search">Esc</button></div>
 <div className="global-search-filters">{categories.map(t=><button key={t} type="button" aria-pressed={category===t} onClick={()=>setCategory(t)}>{t}</button>)}</div>
 <div className="global-search-results" aria-label="Search results"><p role="status">{error?'Search index unavailable. Close and reopen to retry.':!entries?'Loading search index…':!query.trim()?'Search the handbook by keyword.':results.length?results.length+' results':'No matching results.'}</p>{results.map((entry,n)=><button type="button" key={entry.id} data-active={n===active} onMouseEnter={()=>setActive(n)} onClick={()=>select(entry)}><small>{entry.type}{entry.status&&entry.status.toLowerCase()!=='complete'?' · '+entry.status:''}</small><strong><Highlight value={entry.title} query={query}/></strong><span><Highlight value={entry.body.slice(0,220)} query={query}/></span></button>)}</div><footer>↑ ↓ Navigate · Enter Open · Esc Close</footer></div></dialog></>;
}
