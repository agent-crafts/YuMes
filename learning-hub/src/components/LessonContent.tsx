import React,{useEffect,useState} from 'react';
import useBaseUrl from '@docusaurus/useBaseUrl';
import topics from '../../.generated/topics.json';
import Markdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import rehypeRaw from 'rehype-raw';
import rehypeHighlight from 'rehype-highlight';
import CodeBlock from './CodeBlock';
import Mermaid from '@theme/Mermaid';

class DiagramBoundary extends React.Component<{chart:string;children:React.ReactNode},{failed:boolean}>{
 state={failed:false};
 static getDerivedStateFromError(){return {failed:true};}
 render(){return this.state.failed?<details><summary>Diagram unavailable — view Mermaid source</summary><pre>{this.props.chart}</pre></details>:this.props.children;}
}
import {lessonAlerts, nodeText} from './lessonMarkdown';
import rehypeSlug from 'rehype-slug';
import rehypeSanitize,{defaultSchema} from 'rehype-sanitize';

export type LessonTab='explore'|'learn'|'lab'|'assessment';
const schema={...defaultSchema,tagNames:[...(defaultSchema.tagNames??[]),'details','summary'],attributes:{...defaultSchema.attributes,details:['open']},clobberPrefix:''};
export default function LessonContent({slug,sourcePath,tab,onNavigate,anchor}:{anchor?:string|null;slug:string;sourcePath:string;tab:Exclude<LessonTab,'explore'>;onNavigate:(tab:LessonTab,anchor?:string)=>void}){
 const base=useBaseUrl('/');const contentTab=tab==='learn'?'theory':tab;const [body,setBody]=useState<string|null>(null);const [error,setError]=useState(false);
 useEffect(()=>{const controller=new AbortController();setBody(null);setError(false);fetch(base+'lesson-content/'+slug+'/'+contentTab+'.md',{signal:controller.signal}).then(r=>{if(!r.ok)throw Error('Content unavailable');return r.text()}).then(setBody).catch(e=>{if(e.name!=='AbortError')setError(true)});return()=>controller.abort()},[base,slug,tab]);
 useEffect(()=>{if(body){if(anchor)document.getElementById(anchor)?.scrollIntoView()}},[body,anchor]);
 if(error)return <p role="alert">This lesson content is not available. Please refresh the page to retry.</p>;
 if(body===null)return <p role="status">Loading lesson…</p>;
 return <article className="lesson-document"><Markdown remarkPlugins={[remarkGfm]} rehypePlugins={[rehypeRaw,rehypeSlug,[rehypeSanitize,schema],rehypeHighlight,lessonAlerts]} components={{
 table:({node,children,...props})=><div className="lesson-table-scroll"><table {...props}>{children}</table></div>,
 pre:({node,children,...props})=>{
  const code=node?.children.find(child=>child.type==='element'&&child.tagName==='code');
  if(code?.type==='element'&&Array.isArray(code.properties.className)&&code.properties.className.includes('language-mermaid')){
   const chart=nodeText(code).trim();
   return <div className="lesson-mermaid"><DiagramBoundary key={chart} chart={chart}><Mermaid value={chart}/></DiagramBoundary></div>;
  }
  return <CodeBlock {...props}>{children}</CodeBlock>;
 },
 img:({node,src,...props})=><img {...props} src={src&& !/^(https?:|\/|data:)/i.test(src)?base+sourcePath+'/'+src:src}/>,
 a:({node,href,children,...props})=>{const match=href?.match(/^(?:\.\/)?(README\.md|Lab\.md|assessment\.md)(?:#(.*))?$/i);if(match){const target=match[1].toLowerCase()==='readme.md'?'learn':match[1].toLowerCase()==='lab.md'?'lab':'assessment';return <a {...props} href={base+'?topic='+slug+'&tab='+target+(match[2]?'&anchor='+encodeURIComponent(match[2]):'')} onClick={e=>{if(!e.ctrlKey&&!e.metaKey&&!e.shiftKey&&!e.altKey){e.preventDefault();onNavigate(target,match[2])}}}>{children}</a>}if(href?.startsWith('#'))return <a {...props} href={href} onClick={e=>{e.preventDefault();onNavigate(tab,decodeURIComponent(href.slice(1)));document.getElementById(decodeURIComponent(href.slice(1)))?.scrollIntoView()}}>{children}</a>;const sourceBase='https://github.com/agent-crafts/YuMes-FDE/blob/main/learning-hub/handbook/';const resolved=href&&!/^(https?:|mailto:|\/)/i.test(href)?new URL(href,sourceBase+sourcePath+'/').href:href;const cross=resolved?.startsWith(sourceBase)?resolved.slice(sourceBase.length).match(/^(.+)\/(README\.md|Lab\.md|assessment\.md)(?:#(.*))?$/i):null;const targetDay=cross&&topics.find(d=>d.sourcePath===cross[1]);if(cross&&targetDay){const target=cross[2].toLowerCase()==='readme.md'?'learn':cross[2].toLowerCase()==='lab.md'?'lab':'assessment';return <a {...props} href={base+'?topic='+encodeURIComponent(targetDay.slug)+'&tab='+target+(cross[3]?'&anchor='+encodeURIComponent(decodeURIComponent(cross[3])):'')}>{children}</a>}return <a {...props} href={resolved}>{children}</a>}
 }}>{body}</Markdown></article>
}
