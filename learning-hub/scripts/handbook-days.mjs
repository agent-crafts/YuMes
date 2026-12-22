// Source locations can change without changing public day IDs or saved scores.
export function readHandbookDays(outline){
 const days=[];
 const numbers=new Set(),slugs=new Set();
 for(const [,number,title,sourcePath,status] of outline.matchAll(/^\| (\d\d) \| \[([^\]]+)\]\(([^)]+)\/README\.md\).*?\| ([^|]+) \|/gm)){
  const flat=/^day(\d\d)-([a-z0-9-]+)$/.exec(sourcePath);
  const nested=/^\d\d-[a-z0-9-]+\/(\d\d)-([a-z0-9-]+)$/.exec(sourcePath);
  const match=flat??nested;
  if(!match||match[1]!==number)throw Error('Invalid handbook path for day '+number+': '+sourcePath);
  const slug='day'+number+'-'+match[2];
  if(numbers.has(number)||slugs.has(slug))throw Error('Duplicate handbook day '+number);
  numbers.add(number);slugs.add(slug);
  days.push({number,title,slug,sourcePath,status:status.trim()});
 }
 return days;
}
