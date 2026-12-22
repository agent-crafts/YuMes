module.exports=function(){
 return {name:'legacy-handbook-redirects',async contentLoaded({actions}){
  const days=require('./.generated/days.json');
  const component='@site/src/components/LegacyHandbookRedirect.tsx';
  actions.addRoute({path:'/handbook',component,exact:true});
  for(const day of days)for(const [legacy,tab] of [['theory','learn'],['lab','lab'],['assessment','assessment']]){
   const data=await actions.createData(day.slug+'-'+legacy+'.json',JSON.stringify({slug:day.slug,tab}));
   for(const sourcePath of new Set([day.slug,day.sourcePath])){
    actions.addRoute({path:'/handbook/'+sourcePath+'/'+legacy,component,exact:true,modules:{destination:data}});
   }
  }
 }};
};
