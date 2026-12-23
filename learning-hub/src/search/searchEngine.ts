import MiniSearch from 'minisearch';
import type {SearchEntry} from './types';
export function createSearch(entries:SearchEntry[]){
 const index=new MiniSearch<SearchEntry>({fields:['title','body','type'],storeFields:['title','body','type','slug','status','tab','anchor','resource'],searchOptions:{boost:{title:4,type:0.5},prefix:true,fuzzy:0.2}});
 index.addAll(entries);
 return (query:string,category:string)=>index.search(query.trim()).filter(r=>category==='All'||r.type===category).slice(0,30).map(r=>r as unknown as SearchEntry);
}
