import {existsSync,statSync} from 'node:fs';
import {resolve,relative,dirname,sep} from 'node:path';
import {unified} from 'unified';
import remarkParse from 'remark-parse';

// Rewrite repository-only links, preserving published handbook links and images.
export function resolveRepositoryLinks(markdown,{file,source,repoRoot,repositoryRef='main'}){
 const edits=[];
 const root=resolve(repoRoot);
 const tree=unified().use(remarkParse).parse(markdown);
 function walk(node){
  if((node.type==='link'||node.type==='definition')&&node.url&&!/^(?:[a-z][a-z0-9+.-]*:|\/|#)/i.test(node.url)){
   const [pathname,...fragment]=node.url.split('#');
   if(pathname){
    const destination=resolve(dirname(file),decodeURIComponent(pathname));
    const repoPath=relative(root,destination);
    if(repoPath==='..'||repoPath.startsWith('..'+sep))throw Error('Link escapes repository: '+node.url+' in '+file);
    if(!existsSync(destination))throw Error('Missing link destination: '+node.url+' in '+file);
    const handbookPath=relative(source,destination);
    const published=handbookPath!=='..'&&!handbookPath.startsWith('..'+sep)&&!destination.endsWith(sep+'AGENTS.md');
    if(!published){
     const kind=statSync(destination).isDirectory()?'tree':'blob';
     const url='https://github.com/agent-crafts/YuMes-FDE/'+kind+'/'+repositoryRef+'/'+repoPath.split(sep).map(encodeURIComponent).join('/')+(fragment.length?'#'+fragment.join('#'):'');
     const start=node.position.start.offset,end=node.position.end.offset;
     const raw=markdown.slice(start,end);
     const offset=raw.lastIndexOf(node.url);
     if(offset<0)throw Error('Cannot locate link destination: '+node.url);
     edits.push({start:start+offset,end:start+offset+node.url.length,url});
    }
   }
  }
  for(const child of node.children??[])walk(child);
 }
 walk(tree);
 for(const edit of edits.sort((a,b)=>b.start-a.start))markdown=markdown.slice(0,edit.start)+edit.url+markdown.slice(edit.end);
 return markdown;
}
