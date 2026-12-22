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

test('all five retained lessons are nested under Agent Foundation',()=>{
 const days=readHandbookDays(readFileSync(new URL('outline.md',source),'utf8'));
 assert.deepEqual(days.map(day=>day.number),['01','02','04','05','06']);
 for(const day of days){
  assert.equal(day.sourcePath,'01-agent-foundation/'+day.slug.slice(3));
  for(const file of ['README.md','Lab.md','assessment.md'])assert.ok(existsSync(new URL(join(day.sourcePath,file),source)));
  const assessment=parseAssessment(readFileSync(new URL(join(day.sourcePath,'assessment.md'),source),'utf8'));
  assert.ok(assessment.questions.length>=10);
 }
});
