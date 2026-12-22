import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,existsSync} from 'node:fs';
import {join} from 'node:path';
import {readHandbookDays} from './handbook-days.mjs';
import {parseAssessment} from './assessment.mjs';

const source=new URL('../handbook/',import.meta.url);
const row=(number,path)=>`| ${number} | [Topic](${path}/README.md) · [Practice](${path}/Lab.md) | Complete | Evidence |`;

test('flat and nested source paths preserve the same public slug and status',()=>{
 const [flat]=readHandbookDays(row('01','day01-agentic-ai-fundamentals'));
 const [nested]=readHandbookDays(row('01','01-agent-foundation/01-agentic-ai-fundamentals'));
 assert.deepEqual({...nested,sourcePath:flat.sourcePath},flat);
 assert.throws(()=>readHandbookDays(row('01','01-agent-foundation/02-topic')),/Invalid handbook path/);
 assert.throws(()=>readHandbookDays(row('01','../day01-topic')),/Invalid handbook path/);
 assert.throws(()=>readHandbookDays(row('01','day01-topic')+'\n'+row('01','day01-other')),/Duplicate handbook day/);
});

test('only Day 01 and Day 02 are nested; all 21 lessons remain discoverable',()=>{
 const days=readHandbookDays(readFileSync(new URL('outline.md',source),'utf8'));
 assert.equal(days.length,21);
 for(const [i,day] of days.entries()){
  assert.equal(day.number,String(i+1).padStart(2,'0'));
  assert.equal(day.sourcePath,i<2?'01-agent-foundation/'+day.slug.slice(3):day.slug);
  for(const file of ['README.md','Lab.md','assessment.md'])assert.ok(existsSync(new URL(join(day.sourcePath,file),source)));
  const assessment=parseAssessment(readFileSync(new URL(join(day.sourcePath,'assessment.md'),source),'utf8'));
  assert.ok(assessment.questions.length>=10);
 }
});
