// The sidebar defines topic order; source folders and public routes use topic slugs.
export function readHandbookTopics(outline,sidebar){
 const rows=new Map();
 for(const [,title,sourcePath,status] of outline.matchAll(/^\| \[([^\]]+)\]\(([^)]+)\/README\.md\).*?\| ([^|]+) \|/gm)){
  const slug=sourcePath.split('/').at(-1);
  if(rows.has(slug))throw Error('Duplicate handbook topic '+slug);
  if(!/^01-agent-foundation\/[a-z][a-z0-9-]*$/.test(sourcePath))throw Error('Invalid handbook topic path: '+sourcePath);
  rows.set(slug,{title,sourcePath,status:status.trim()});
 }
 if(!sidebar||!Array.isArray(sidebar.sections)||!sidebar.sections.length)throw Error('Missing sidebar topic order');
 const ordered=sidebar.sections.flatMap(section=>Array.isArray(section.topics)?section.topics.map(topic=>topic.slug).filter(slug=>slug!==null):[]);
 if(!ordered.length)throw Error('Missing sidebar topic order');
 const seen=new Set();
 const topics=ordered.map(slug=>{
  const row=rows.get(slug);
  if(!row||seen.has(slug))throw Error('Invalid sidebar topic order entry: '+slug);
  seen.add(slug);
  return {title:row.title,slug,sourcePath:row.sourcePath,status:row.status};
 });
 if(seen.size!==rows.size)throw Error('Every handbook topic must appear in the sidebar');
 return topics;
}
