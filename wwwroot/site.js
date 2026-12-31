document.addEventListener('DOMContentLoaded',()=>{
 const el=id=>document.getElementById(id);
 const qty=document.querySelector('form[action="/Cart/Checkout"] input[name="quantity"]');
 if(qty && el('confirmPayment')){
   qty.addEventListener('input',()=>{
     const changed=qty.value!==qty.defaultValue;
     el('confirmPayment').disabled=changed;
     el('quantityHint').hidden=!changed;
   });
 }
 el('filterToggle')?.addEventListener('click',()=>el('extra').hidden=!el('extra').hidden);
 el('sort')?.addEventListener('change',()=>el('filters').requestSubmit(el('apply')));
 document.querySelectorAll('[data-confirm]').forEach(f=>f.addEventListener('submit',e=>{
   if(!confirm(f.dataset.confirm))e.preventDefault();
 }));
 const panel=el('chat'),form=el('question'),messages=el('messages'),input=form.querySelector('input[placeholder]'),send=form.querySelector('button');
 const lang=el('language'),clear=el('clearChat');
 const words={
   en:['What are you looking for?','Laptop under $800 with 16 GB RAM','Compare iPhone 13 Pro and Galaxy S10','For you','Clear history','Send','Ask about a product…','in stock','Specification unavailable','Add to cart','Add one to your cart?','Sign in to add','Clear your conversation?','Checking the catalog…','Please refresh and try again.','Recommend products based on my orders','Simulate API failure'],
   ar:['شو بتدور عليه؟','لابتوب أقل من 800 دولار مع 16 جيجا رام','قارن بين iPhone 13 Pro و Galaxy S10','اقتراحاتك','مسح السجل','إرسال','اسأل عن منتج…','بالمخزون','المواصفة غير متوفرة','أضف للسلة','تأكيد إضافة قطعة واحدة للسلة؟','سجّل الدخول للإضافة','مسح سجل المحادثة؟','عم بفحص المنتجات…','حدّث الصفحة وحاول مرة ثانية.','اقترح منتجات حسب طلباتي السابقة','محاكاة تعطل الخدمة'],
   he:['מה לחפש?','מחשב נייד עד 800 דולר עם 16 גיגה זיכרון','השווה בין iPhone 13 Pro לבין Galaxy S10','בשבילך','מחיקת היסטוריה','שליחה','שאלה על מוצר…','במלאי','המפרט אינו זמין','הוספה לסל','להוסיף יחידה אחת לסל?','התחברות להוספה','למחוק את היסטוריית השיחה?','בודק את הקטלוג…','רעננו את הדף ונסו שוב.','המלצות לפי הזמנות קודמות','הדמיית תקלה בשירות']
 };
 const ui=()=>words[lang.value]||words.en;
 const suggestions=panel.querySelectorAll('.suggest');
 let loaded=false;
 const token=form.elements.__RequestVerificationToken.value;
 const headers={'Content-Type':'application/json',RequestVerificationToken:token};
 function translate(){
   const w=ui();
   panel.dir=w===words.en?'ltr':'rtl';
   el('welcome').textContent=w[0];suggestions.forEach((b,i)=>b.textContent=w[i+1]);
   clear.textContent=w[4];send.textContent=w[5];input.placeholder=w[6];
   el('fail').parentElement.lastChild.textContent=' '+w[16];
 }
 lang.value=localStorage.getItem('zone-language')||'auto';
 translate();
 lang.onchange=()=>{localStorage.setItem('zone-language',lang.value);translate()};
 function busy(state){send.disabled=clear.disabled=state;}
 function add(text,cls=''){
   const p=document.createElement('p');p.dir='auto';p.textContent=text;p.className='turn '+cls;
   messages.append(p);return p;
 }
 function render(data){
   const w=words[data.lang]||ui();
   add(data.message);
   for(const p of data.products||[]){
     const card=document.createElement('div');card.className='turn answer';card.dir=w===words.en?'ltr':'rtl';
     const link=document.createElement('a');link.href='/Shop/Details/'+p.id;
     link.textContent=p.name+' · '+p.price;link.className='link';link.dir='ltr';
     const facts=document.createElement('div');facts.textContent=p.stock+' '+w[7]+' · '+p.specifications+(p.unavailable?' · '+w[8]:'');
     card.append(link,facts);
     if(p.stock>0 && panel.dataset.role==='customer'){
       const action=document.createElement('button');action.textContent=w[9];action.className='light';
       action.onclick=()=>{
         if(!confirm(p.name+' · '+p.price+'\n'+w[10]))return;
         action.disabled=true;
         const post=document.createElement('form');post.method='post';post.action='/Cart/Add';
         for(const [name,value] of Object.entries({id:p.id,quantity:1,__RequestVerificationToken:token})){
           const field=document.createElement('input');field.type='hidden';field.name=name;field.value=value;post.append(field);
         }
         document.body.append(post);post.submit();
       };
       card.append(action);
     }else if(p.stock>0&&panel.dataset.role==='guest'){
       const login=document.createElement('a');login.href='/Account/Login?returnUrl=/Shop/Details/'+p.id;
       login.className='link';login.textContent=w[11];card.append(login);
     }
     messages.append(card);
   }
 }
 const bottom=()=>messages.scrollTop=messages.scrollHeight;
 async function history(){
   busy(true);
   try{
     const r=await fetch('/AI/History',{cache:'no-store'});
     if(!r.ok)throw Error();
     for(const row of await r.json()){add(row.question,'bubble');render(row)}
     loaded=true;
   }catch{add(ui()[14])}finally{busy(false);bottom()}
 }
 const toggle=()=>{
   panel.hidden=!panel.hidden;el('toggle').setAttribute('aria-expanded',String(!panel.hidden));
   if(!panel.hidden){if(!loaded&&!send.disabled)history();input.focus();bottom()}
 };
 el('toggle').onclick=el('close').onclick=toggle;
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!panel.hidden)toggle()});
 clear.onclick=async()=>{
   if(!confirm(ui()[12]))return;
   busy(true);
   try{
      const r=await fetch('/AI/Clear',{method:'POST',headers});
      if(!r.ok)throw Error();
      messages.querySelectorAll('.turn').forEach(t=>t.remove());
   }catch{add(ui()[14])}finally{busy(false)}
 };
 async function ask(text){
   if(!text||send.disabled)return;
   add(text,'bubble');busy(true);
   const note=add(ui()[13]);bottom();
   try{
     const r=await fetch('/AI/Ask',{method:'POST',headers,body:JSON.stringify({text,lang:lang.value,fail:el('fail').checked})});
     const data=await r.json();note.remove();render(data);
   }catch{note.textContent=ui()[14]}
   finally{busy(false);bottom();input.focus()}
 }
 suggestions.forEach(b=>b.onclick=()=>ask(b.textContent));
 form.addEventListener('submit',e=>{e.preventDefault();if(send.disabled)return;ask(input.value.trim());input.value=''});
});
