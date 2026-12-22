import {resolveRepositoryLinks} from './link-resolver.mjs';
import {buildSearchIndex} from './search-index.mjs';
import {readFileSync,writeFileSync,mkdirSync,readdirSync,existsSync,rmSync} from 'node:fs';
import {resolve,join} from 'node:path';
import {parseAssessment} from './assessment.mjs';
import {readHandbookDays} from './handbook-days.mjs';
const source=resolve('handbook');
const outline=readFileSync(join(source,'outline.md'),'utf8');
const days=[];
const lessonTarget=resolve('static/lesson-content');rmSync(lessonTarget,{recursive:true,force:true});mkdirSync(lessonTarget,{recursive:true});
// The standalone handbook uses cross-page navigation below its H1 title.
// The Learning Studio has its own persistent tabs: omit only those standalone
// navigation paragraphs from the projected content, preserving source docs.
const navLabels=new Set(['theory','lab','handbook index','progress outline','progress tracker']);
const navTargets=new Set(['README.md','Lab.md','assessment.md','../README.md','../outline.md','../../README.md','../../outline.md']);
function removeLessonNavigation(markdown){
 const lines=markdown.split(/\r?\n/);
 const result=[];
 let removed=0;
 for(const line of lines){
  const trimmed=line.trim();
  // Match complete standalone paragraphs composed solely of known navigation
  // links separated by middot delimiters. Do not alter links in prose/lists.
  const links=[...trimmed.matchAll(/\[([^\]]+)\]\(([^)]+)\)/g)];
  const remainder=trimmed.replace(/\[([^\]]+)\]\(([^)]+)\)/g,'').replace(/[·\s]/g,'');
  if(links.length>0&&remainder===''&&links.every(([,label,target])=>navLabels.has(label.toLowerCase())&&navTargets.has(target))){
   removed++;
   continue;
  }
  result.push(line);
 }
 return {markdown:result.join('\n'),removed};
}
for(const day of readHandbookDays(outline)){
 const {slug,sourcePath}=day;const dir=join(source,sourcePath);const mapPath=join(dir,'knowledge-map.json');const map=existsSync(mapPath)?JSON.parse(readFileSync(mapPath,'utf8')):null;
 if(map){const ids=new Set();for(const g of map.groups)for(const c of g.concepts){if(ids.has(c.id)||!c.definition||!existsSync(join(dir,c.source.file)))throw Error('Invalid concept '+c.id);ids.add(c.id);if(c.source.anchor){const headings=readFileSync(join(dir,c.source.file),'utf8').split('\n').filter(l=>/^#+ /.test(l)).map(l=>l.replace(/^#+ /,'').toLowerCase().replace(/[^\p{L}\p{N} _-]/gu,'').replace(/ /g,'-'));if(!headings.includes(c.source.anchor))throw Error('Missing anchor '+c.source.anchor);}}for(const e of map.relationships)if(!ids.has(e.from)||!ids.has(e.to))throw Error('Invalid edge');for(const v of map.visuals)if(!existsSync(join(dir,v.file))||v.concepts.some(id=>!ids.has(id)))throw Error('Invalid visual');}
 days.push({...day,map});
 for(const [file,id] of [['README.md','theory'],['Lab.md','lab'],['assessment.md','assessment']]){const p=join(dir,file);if(existsSync(p)){let body=resolveRepositoryLinks(readFileSync(p,'utf8'),{file:p,source,repoRoot:resolve('..'),repositoryRef:process.env.HUB_REPOSITORY_REF||'main'});body=body.replace(/^---\n[\s\S]*?\n---\n/,'');const lessonDir=join(lessonTarget,slug);mkdirSync(lessonDir,{recursive:true});const projected=removeLessonNavigation(body);let lessonBody=projected.markdown;if(id==='theory'){const title=/^# Day \d+\s*[—–-]\s*[^\r\n]+\r?\n(?:\r?\n)*/;if(!title.test(lessonBody))throw Error('Expected standalone Theory title in '+slug);lessonBody=lessonBody.replace(title,'');}writeFileSync(join(lessonDir,id+'.md'),lessonBody);if(id==='assessment'){const exam=parseAssessment(lessonBody);if(exam)writeFileSync(join(lessonDir,'assessment.json'),JSON.stringify(exam));}if(slug==='day01-agentic-ai-fundamentals'&&projected.removed!==1)throw Error('Expected one standalone navigation row in Day 01 '+id+', found '+projected.removed);}}
}
if(days.length!==21)throw Error('Expected 21 handbook days');
mkdirSync('.generated',{recursive:true});writeFileSync('.generated/days.json',JSON.stringify(days));console.log('Validated '+days.length+' days');

const sidebar=JSON.parse(readFileSync(join(source,'sidebar.json'),'utf8'));
const assigned=new Set(),sectionIds=new Set(),known=new Set(days.map(d=>d.number));
if(!Array.isArray(sidebar.sections)||!sidebar.sections.length)throw Error('Missing sidebar sections');
for(const section of sidebar.sections){if(typeof section.id!=='string'||!section.id||sectionIds.has(section.id)||typeof section.title!=='string'||!section.title.trim()||!Array.isArray(section.days)||!section.days.length)throw Error('Invalid sidebar section');sectionIds.add(section.id);for(const number of section.days){if(!known.has(number)||assigned.has(number))throw Error('Invalid or duplicate sidebar day '+number);assigned.add(number);}}
if(assigned.size!==known.size)throw Error('Sidebar must include every handbook day');
for(const section of sidebar.sections){
 const topics=section.topics??section.days.map(number=>({id:number,title:days.find(d=>d.number===number).title,subtitle:'',day:number}));
 const ids=new Set(),linked=new Set();
 for(const topic of topics){
  if(!topic.id||ids.has(topic.id)||!topic.title?.trim()||typeof topic.subtitle!=='string')throw Error('Invalid sidebar topic');
  ids.add(topic.id);
  if(topic.day!==null){if(!section.days.includes(topic.day)||linked.has(topic.day))throw Error('Invalid sidebar topic day');linked.add(topic.day);}
 }
 if(linked.size!==section.days.length)throw Error('Sidebar topics must cover section days');
 section.topics=topics;
}
writeFileSync('.generated/sidebar.json',JSON.stringify(sidebar.sections));

const handbookIntro=readFileSync(join(source,'README.md'),'utf8').split(/^## /m)[0].trim();const introLines=handbookIntro.split(/\r?\n/);writeFileSync('.generated/handbook-home.json',JSON.stringify({title:introLines[0].replace(/^# /,''),description:introLines.slice(1).find(line=>line.trim())??''}));

buildSearchIndex({days,source,lessonTarget,output:resolve('static/search-index.json')});
