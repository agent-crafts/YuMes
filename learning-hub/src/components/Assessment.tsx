import React,{useEffect,useRef,useState} from 'react';
import useBaseUrl from '@docusaurus/useBaseUrl';
import Markdown from 'react-markdown';
import remarkGfm from 'remark-gfm';

type Question={id:number;type:'single'|'multiple';prompt:string;options:{id:string;text:string}[];correct:string[];explanation:string};
type Exam={version:number;intro:string;questions:Question[]};
type Attempt={date:string;score:number;total:number};
type Answers=Record<number,string[]>;
const correct=(q:Question,a:Answers)=>{const selected=a[q.id]??[];return selected.length===q.correct.length&&q.correct.every(v=>selected.includes(v))};
const grade=(p:number)=>p>=90?'Excellent':p>=80?'Very Good':p>=70?'Good':p>=60?'Needs Improvement':'Review Required';
function parseAttempts(raw:string|null):Attempt[]{try{const data:unknown=JSON.parse(raw??'[]');return Array.isArray(data)?data.filter((a):a is Attempt=>a&&typeof a.date==='string'&&Number.isInteger(a.score)&&Number.isInteger(a.total)&&a.total>0&&a.score>=0&&a.score<=a.total):[]}catch{return []}}
function readAttempts(slug:string):Attempt[]{
 const key='yumes.assessment.v2.'+slug;
 try{
  const current=localStorage.getItem(key);
  if(current!==null)return parseAttempts(current);
  let oldKey:string|null=null;
  for(let index=0;index<localStorage.length;index++){
   const candidate=localStorage.key(index);
   if(candidate?.startsWith('yumes.assessment.v1.')&&candidate.endsWith('-'+slug)){oldKey=candidate;break;}
  }
  if(!oldKey)return [];
  const attempts=parseAttempts(localStorage.getItem(oldKey));
  try{localStorage.setItem(key,JSON.stringify(attempts));localStorage.removeItem(oldKey)}catch{}
  return attempts;
 }catch{return []}
}
function ExamForm({exam,slug}:{exam:Exam;slug:string}){
 const key='yumes.assessment.v2.'+slug;
 const [answers,setAnswers]=useState<Answers>({});
 const [submitted,setSubmitted]=useState(false);
 const [attempts,setAttempts]=useState(()=>readAttempts(slug));
 const [storageError,setStorageError]=useState(false);
 const [historyMessage,setHistoryMessage]=useState('');
 const resultRef=useRef<HTMLDivElement>(null);
 const answered=exam.questions.filter(q=>(answers[q.id]?.length??0)>0).length;
 const score=exam.questions.filter(q=>correct(q,answers)).length;
 const percent=Math.round(score/exam.questions.length*100);
 useEffect(()=>{if(submitted)resultRef.current?.focus()},[submitted]);
 function select(q:Question,id:string){if(submitted)return;setAnswers(prev=>{const old=prev[q.id]??[];return {...prev,[q.id]:q.type==='single'?[id]:old.includes(id)?old.filter(v=>v!==id):[...old,id]}})}
 function clearHistory(){if(!window.confirm('Clear all saved attempts for this lesson? This cannot be undone.'))return;try{localStorage.removeItem(key);setAttempts([]);setHistoryMessage('Attempt history cleared.');}catch{setHistoryMessage('Could not clear saved history. Please try again.');}}
 function submit(){if(submitted||answered!==exam.questions.length)return;const next=[{date:new Date().toISOString(),score,total:exam.questions.length},...attempts].slice(0,20);setAttempts(next);setHistoryMessage('');try{localStorage.setItem(key,JSON.stringify(next))}catch{setStorageError(true)}setSubmitted(true)}
 return <article className="lesson-document exam-document">
 <h1>Assessment</h1><Markdown remarkPlugins={[remarkGfm]}>{exam.intro}</Markdown>
 <div className="exam-progress"><div><strong>Exam progress</strong><span>{answered} / {exam.questions.length} answered</span></div><progress aria-label="Questions answered" value={answered} max={exam.questions.length}/></div>
 {submitted&&<div className="exam-results" ref={resultRef} tabIndex={-1} role="status"><h2>Assessment Results</h2><div className="exam-score">{percent}%</div><strong>{grade(percent)}</strong><p>{score} correct · {exam.questions.length-score} incorrect · {exam.questions.length} total</p><p>Review the answers and explanations below. This score measures knowledge, not demonstrated engineering mastery.</p></div>}
 {exam.questions.map(q=><fieldset className="exam-question" key={q.id}><legend>Question {q.id} <small>{q.type==='single'?'Single choice':'Multiple select'}</small></legend><Markdown remarkPlugins={[remarkGfm]}>{q.prompt}</Markdown>{q.options.map(o=>{const selected=(answers[q.id]??[]).includes(o.id);const state=submitted?(q.correct.includes(o.id)?'correct':selected?'incorrect':''):selected?'selected':'';return <label key={o.id} className={'exam-option '+state}><input type={q.type==='single'?'radio':'checkbox'} name={'question-'+q.id} checked={selected} disabled={submitted} onChange={()=>select(q,o.id)}/><span><strong>{o.id}.</strong> {o.text}</span>{submitted&&q.correct.includes(o.id)&&<small>Correct answer</small>}{submitted&&selected&&!q.correct.includes(o.id)&&<small>Incorrect selection</small>}</label>})}{submitted&&<div className="exam-feedback" data-correct={correct(q,answers)}><strong>{correct(q,answers)?'Correct':'Incorrect'}</strong><p>Your answer: {(answers[q.id]??[]).join(', ')||'None'} · Correct: {q.correct.join(', ')}</p><Markdown>{q.explanation}</Markdown></div>}</fieldset>)}
 <div className="exam-actions">{submitted?<button onClick={()=>{setAnswers({});setSubmitted(false);document.querySelector('.workspace')?.scrollTo(0,0)}}>Retake Exam</button>:<><span>{answered===exam.questions.length?'Ready to submit':'Answer every question to submit'}</span><button disabled={answered!==exam.questions.length} onClick={submit}>Submit Exam</button></>}</div>
 {storageError&&<p role="status">Browser storage unavailable. This attempt is available only until you leave the page.</p>}
 {historyMessage&&<p role="status">{historyMessage}</p>}
 {attempts.length>0&&<div className="exam-history-row"><details className="exam-history"><summary>Attempt history ({attempts.length})</summary><ul>{attempts.map((a,i)=><li key={i}>{new Date(a.date).toLocaleString()} — {a.score}/{a.total} ({Math.round(a.score/a.total*100)}%)</li>)}</ul></details><button type="button" className="clear-history" onClick={clearHistory}>Clear history</button></div>}
 </article>
}
export default function Assessment({slug}:{slug:string}){
 const base=useBaseUrl('/');const [exam,setExam]=useState<Exam|null>(null);const [error,setError]=useState(false);
 useEffect(()=>{const c=new AbortController();setExam(null);setError(false);fetch(base+'lesson-content/'+slug+'/assessment.json',{signal:c.signal}).then(r=>{if(!r.ok)throw Error('Assessment unavailable');return r.json()}).then((data:Exam)=>{if(data.version!==1||!data.questions?.length)throw Error('Assessment unavailable');setExam(data)}).catch(e=>{if(e.name!=='AbortError')setError(true)});return()=>c.abort()},[base,slug]);
 if(error)return <article className="lesson-document"><h1>Assessment</h1><p>Interactive assessment is not available for this lesson.</p><a href={base+'handbook/'+slug+'/assessment'}>Open handbook assessment</a></article>;
 if(!exam)return <p role="status">Loading assessment…</p>;
 return <ExamForm key={slug} exam={exam} slug={slug}/>;
}
