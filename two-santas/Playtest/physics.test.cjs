// HTML 한 파일에서 실제 게임 루프와 기본값을 읽는다. 화면이나 브라우저 없이 실행한다.
const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const vm=require('node:vm');
const html=fs.readFileSync(__dirname+'/index.html','utf8');
const script=html.split('<script>')[1].split('</script>')[0];
new vm.Script(script);
function fixture(params={}){
 const extract=(a,b)=>script.slice(script.indexOf(a),script.indexOf(b));
 const source=extract('const {sin','const $=')+extract('const groups=','let debug=')+
   extract('function reset()','function unlock')+extract('function tone','const tau=');
 const api=vm.runInNewContext(source+';({cfg,reset,actors:()=>actors,update,hit})');
 Object.assign(api.cfg,params);
 api.reset();
 function tick(red={},green={}){
   api.update(1/120,[{x:0,z:0,...red},{x:0,z:0,...green}]);
 }
 function run(n,red,green){while(n-->0)tick(red,green)}
 return {...api,tick,run,pair:api.actors()};
}
function near(a,b,eps=1e-5){assert.ok(Math.abs(a-b)<eps,a+' vs '+b)}
test('양방향 질량 이동과 동시 펀치',()=>{
 for(let red=0;red<=6;red++)for(const p of [false,true])for(const q of [false,true]){
   const {tick,pair:[a,b]}=fixture({red});tick({punch:p},{punch:q});
   assert.equal(a.mass,red+Number(p&&red<6)-Number(q&&red>0));
   assert.equal(a.mass+b.mass,6);
   assert.equal(a.stun>0,q);assert.equal(b.stun>0,p);
 }
});
test('연타 제한과 타격 거리',()=>{
 const f=fixture({push:0,cooldown:.4});f.run(48,{punch:true});assert.equal(f.pair[0].mass,4);
 f.tick({punch:true});assert.equal(f.pair[0].mass,5);
 const g=fixture({reach:1});g.tick({punch:true});assert.equal(g.pair[0].mass,3);
});
test('각도, 수직 거리, 근접 예외',()=>{
 const {hit,pair:[a,b],cfg}=fixture({angle:45});a.dx=0;a.dz=1;assert.ok(!hit(a,b));
 cfg.angle=90;assert.ok(hit(a,b));b.y=2;assert.ok(!hit(a,b));
 b.x=a.x;b.y=1;cfg.angle=10;assert.ok(hit(a,b))
});
test('밀림 거리와 래그돌 시간 독립 조절',()=>{
 for(const push of [0,.5,2.75])for(const stun of [.05,.4,1.2]){
   const f=fixture({push,stun}),b=f.pair[1],x=b.x;
   f.tick({punch:true});f.run(Math.round(stun*120));near(b.x-x,push);near(b.stun,0);
 }
});
test('무중력 상승, 천장, 질량 회복 후 착지',()=>{
 const f=fixture({red:6,rise:2,ceiling:2.2}),b=f.pair[1];
 f.run(24);near(b.y,.4);f.run(80);near(b.y,.6);
 f.tick({},{punch:true});f.run(120);near(b.y,0);assert.equal(b.mass,1);
});
test('중력과 점프 배율에 따른 최고 높이',()=>{
 for(const gravity of [4,20,40])for(const jump of [.5,1,2]){
   const f=fixture({gravity,jump});let peak=0;
   f.tick({jump:true});for(let n=0;n<250;n++){f.tick();peak=Math.max(peak,f.pair[0].y)}
   near(peak,1.5*jump,.08)
 }
});
test('몸 크기 보간과 벽 경계',()=>{
 const f=fixture({resize:1}),a=f.pair[0];
 f.tick({punch:true});f.run(59);near(a.r,.525);f.run(60);near(a.r,.6);
 f.run(240,{x:-1});near(a.x,-5+a.r);
});
test('이동 배율과 정지',()=>{
 const f=fixture({move:.5}),a=f.pair[0],x=a.x;
 f.run(120,{x:1});near(a.x-x,2.25);f.run(60);near(a.x-x,2.25)
});

test('화면 초기화, 조작, 설정 교체, 정지와 복원',()=>{
 // DOM과 캔버스가 하는 일은 기록만 하고 실제 게임의 이벤트 처리 함수를 실행한다.
 const nodes={},events={},draws=[];
 let frame;
 const context=new Proxy({}, {get:(_,name)=>(...args)=>{
   if(name==='createLinearGradient'||name==='createRadialGradient')return {addColorStop(){}};
   for(const v of args)if(typeof v==='number')assert.ok(Number.isFinite(v),String(name));
   if(name==='fillText')draws.push(args[0]);
 }});
 function element(){
   return {classList:{toggle(){}},style:{setProperty(){}},append(){},setAttribute(){},
     getContext:()=>context,getBoundingClientRect:()=>({width:940,height:580})};
 }
 const env={
   window:{},navigator:{},devicePixelRatio:1,document:{
    querySelector:key=>nodes[key]??=element(),querySelectorAll:()=>[],createElement:element
   },
   addEventListener:(name,cb)=>events[name]=cb, requestAnimationFrame:f=>frame=f
 };
 const state=vm.runInNewContext(script+';()=>({actors,cfg,paused})',env);
 const press=code=>{events.keydown({code,target:{},preventDefault(){}});events.keyup({code})};
 frame(16);assert.ok(draws.includes('질량  3'));
 nodes['#debug'].onclick();
 press('KeyF');frame(64);assert.equal(state().actors[0].mass,4);
 nodes['#compare'].onclick();state().cfg.red=0;nodes['#compare'].onclick();
 assert.equal(state().cfg.red,3);nodes['#compare'].onclick();assert.equal(state().cfg.red,0);
 frame(90);nodes['#pause'].onclick();const y=state().actors[0].y;
 frame(122);assert.equal(state().actors[0].y,y);
 nodes['#defaults'].onclick();nodes['#pause'].onclick();frame(145);
 press('Period');frame(170);assert.equal(state().actors[1].mass,4);
 press('KeyR');assert.equal(state().actors[0].mass,3);
});
test('Unity와 브라우저의 조절 항목 기본값과 범위 일치',()=>{
 const file=fs.readFileSync(__dirname+'/../Assets/_Game/Scripts/Game/Flow/PhysicsTuning.cs','utf8');
 const unity={};
 for(const [,lo,hi,name,def] of file.matchAll(/\[Range\(([.\d]+)f?, ([.\d]+)f?\)\] public (?:int|float) (\w+) = ([.\d]+)f?;/g))
    unity[name]=[+def,+lo,+hi];
 const groups=vm.runInNewContext(script.slice(script.indexOf('const groups='),script.indexOf('const original='))+';groups');
 const lab=Object.fromEntries(Object.values(groups).flat().map(([key,_,def,lo,hi])=>[key,[def,lo,hi]]));
 assert.equal(Object.keys(lab).length,15);assert.deepEqual(unity,lab)
});
test('모든 조절 항목의 양 끝에서 질량과 위치가 유효함',()=>{
 const groups=vm.runInNewContext(script.slice(script.indexOf('const groups='),script.indexOf('const original='))+';groups');
 for(const index of [3,4]){
  const cfg=Object.fromEntries(Object.values(groups).flat().map(row=>[row[0],row[index]]));
  for(let red=0;red<=6;red++){
    const f=fixture({...cfg,red});
    for(let i=0;i<600;i++){
       f.tick({x:Math.sin(i/80),punch:i%12===0,jump:i%101===0},{x:-Math.sin(i/80),punch:i%17===0});
       const [a,b]=f.pair;assert.equal(a.mass+b.mass,6);
       for(const actor of f.pair){
         assert.ok(actor.y>=0 && actor.y<=cfg.ceiling-1.6);
         assert.ok(Math.abs(actor.x)<=5-actor.r && actor.r>0 && actor.r<=.8);
       }
    }
  }
 }
});
test('펀치 슬라이더 입력이 다음 타격에 적용되고 보관 값과 교체됨',()=>{
 const nodes={},sliders=[],tabs=[];
 const valuePanel={set innerHTML(text){
   sliders.length=0;
   for(const [,id,min,max,step,unit] of text.matchAll(/id="(\w+)" type="range" min="([^"]+)" max="([^"]+)" step="([^"]+)" data-unit="([^"]*)"/g)){
       const output={};
       sliders.push({id,min,max,step,dataset:{unit},style:{setProperty(){}},parentNode:{querySelector:()=>output},output});
   }
 }};
 nodes['#values']=valuePanel;
 nodes['.tabs']={set innerHTML(text){
    tabs.length=0;
    for(const [,textContent] of text.matchAll(/<button [^>]*>([^<]+)<\/button>/g))tabs.push({textContent});
 }};
 const env={document:{
   querySelector:key=>nodes[key]??={getContext(){},append(){}},
   querySelectorAll:key=>key.startsWith('input')?sliders:key==='.tabs button'?tabs:[],
   createElement:()=>({})
 },addEventListener(){},requestAnimationFrame(){}};
 const ui=vm.runInNewContext(script+';()=>({cfg,actors,update})',env);
 const punch=()=>ui().update(1/120,[{x:0,z:0,punch:true},{x:0,z:0}]);
 const slide=(id,value)=>{
    const el=sliders.find(s=>s.id===id);el.value=String(value);el.oninput();
    assert.equal(ui().cfg[id],value);assert.ok(el.output.textContent.startsWith(String(value)));
 };
 assert.equal(sliders.length,5);
 nodes['#compare'].onclick();
 slide('reach',1.24);slide('angle',63);slide('reach',.8);punch();assert.equal(ui().actors[0].mass,3);
 nodes['#compare'].onclick();punch();assert.equal(ui().actors[0].mass,4);
 tabs[1].onclick();slide('gravity',15);slide('move',1.5);slide('speed',.5);
 tabs[2].onclick();slide('ceiling',2.25);assert.equal(ui().actors[0].mass,3);slide('red',6);assert.equal(ui().actors[1].mass,0);
 nodes['#defaults'].onclick();assert.equal(ui().cfg.red,3);
});
test('첫 번째 패드 분리 뒤에도 두 번째 패드와 키보드 입력이 함께 작동함',()=>{
 const events={},nodes={};
 let pads=[{index:0,axes:[0,0],buttons:[]},{index:1,axes:[-1,0],buttons:[{pressed:true}]}];
 const env={document:{
    querySelector:k=>nodes[k]??={append(){},getContext(){}},
    querySelectorAll:()=>[],createElement:()=>({})
 },addEventListener:(k,cb)=>events[k]=cb,requestAnimationFrame(){},window:{},navigator:{getGamepads:()=>pads}};
 const sample=vm.runInNewContext(script+';sample',env);
 assert.equal(sample()[1].jump,true);
 events.gamepaddisconnected({gamepad:pads[0]});pads[0]=null;
 events.keydown({code:'KeyF',target:{},preventDefault(){}});
 const [r,g]=sample();assert.ok(r.punch);assert.equal(g.x,-1);assert.equal(g.jump,false);
 assert.equal(sample()[0].punch,false);
});
