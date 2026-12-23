import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,existsSync} from 'node:fs';
import {join} from 'node:path';
import {readHandbookTopics} from './handbook-topics.mjs';
import {parseAssessment} from './assessment.mjs';

const source=new URL('../handbook/',import.meta.url);
const outline=readFileSync(new URL('outline.md',source),'utf8');
const sidebar=JSON.parse(readFileSync(new URL('sidebar.json',source),'utf8'));

test('sidebar controls clean topic paths and public slugs',()=>{
 const topics=readHandbookTopics(outline,sidebar);
 const sidebarSlugs=sidebar.sections.flatMap(section=>(section.topics??[]).map(topic=>topic.slug).filter(slug=>slug!==null));
 assert.deepEqual(topics.map(topic=>topic.slug),sidebarSlugs);
 assert.deepEqual(topics.slice(0,4).map(topic=>topic.slug),['agentic-ai-fundamentals','agentic-ai-architecture','agent-identity','agent-definition-and-instructions']);
 assert.ok(topics.every(topic=>topic.sourcePath==='01-agent-foundation/'+topic.slug));
});

test('all listed topics have complete lesson files and valid authored assessments',()=>{
 const topics=readHandbookTopics(outline,sidebar);
 for(const topic of topics){
  assert.equal(topic.sourcePath,'01-agent-foundation/'+topic.slug);
  for(const file of ['README.md','Lab.md','assessment.md'])assert.ok(existsSync(new URL(join(topic.sourcePath,file),source)));
  const assessment=parseAssessment(readFileSync(new URL(join(topic.sourcePath,'assessment.md'),source),'utf8'));
  if(assessment)assert.ok(assessment.questions.length>=10);
 }
});

test('sidebar order rejects missing, duplicate, and invalid topics',()=>{
 const missing=structuredClone(sidebar);
 missing.sections[0].topics=missing.sections[0].topics.filter(topic=>topic.slug!=='agent-identity');
 assert.throws(()=>readHandbookTopics(outline,missing),/Every handbook topic/);
 const duplicate=structuredClone(sidebar);
 duplicate.sections[0].topics.push({...duplicate.sections[0].topics[0]});
 assert.throws(()=>readHandbookTopics(outline,duplicate),/Invalid sidebar topic order/);
 assert.throws(()=>readHandbookTopics('| [Invalid](01-agent-foundation/04-topic/README.md) · [Practice](x/Lab.md) | Planned | x |',{sections:[{topics:[{slug:'04-topic'}]}]}),/Invalid handbook topic path/);
});
