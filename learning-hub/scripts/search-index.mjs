import {readFileSync,writeFileSync,existsSync} from 'node:fs';
import {join} from 'node:path';
import {unified} from 'unified';
import remarkParse from 'remark-parse';
import {toString} from 'mdast-util-to-string';
import GithubSlugger from 'github-slugger';

export function sections(markdown){
 const tree=unified().use(remarkParse).parse(markdown);
 const slugger=new GithubSlugger();
 const result=[{title:'',anchor:'',body:''}];
 for(const node of tree.children){
  if(node.type==='heading'){const title=toString(node);result.push({title,anchor:slugger.slug(title),body:''});}
  else if(node.type!=='html')result[result.length-1].body+=' '+toString(node);
 }
 return result.map(s=>({...s,body:s.body.trim().replace(/\s+/g,' ')})).filter(s=>s.title||s.body);
}
export function buildSearchIndex({topics,source,lessonTarget,output}){
 const docs=[];
 const add=d=>docs.push({...d,id:String(docs.length)});
 for(const topic of topics){
  const common={slug:topic.slug,status:topic.status};
  add({...common,type:'Chapter',tab:'explore',title:topic.title,body:topic.title,anchor:''});
  for(const tab of ['theory','lab']){
   const file=join(lessonTarget,topic.slug,tab+'.md');
   if(!existsSync(file))continue;
   for(const s of sections(readFileSync(file,'utf8')))add({...common,...s,title:s.title||topic.title,type:tab==='theory'?'Learn':'Lab',tab:tab==='theory'?'learn':tab});
  }
  for(const group of topic.map?.groups??[])for(const concept of group.concepts){
   const tab=concept.source.file==='Lab.md'?'lab':'learn';
   add({...common,type:'Explore',title:concept.title,body:[concept.definition,concept.example,group.title].filter(Boolean).join(' '),tab,anchor:concept.source.anchor??''});
  }
 }
 for(const file of ['glossary.md','references.md']){
  const path=join(source,file);if(!existsSync(path))continue;
  for(const s of sections(readFileSync(path,'utf8')))add({...s,title:s.title||file.replace('.md',''),type:'Resource',slug:'',status:'',tab:'learn',resource:file});
 }
 writeFileSync(output,JSON.stringify(docs));console.log('Indexed '+docs.length+' search records (assessments excluded)');
}
