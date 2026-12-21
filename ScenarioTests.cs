using System;
partial class Tests {
 static void ScenarioTests(){
  long start=1797776400000L;
  var c=new Assumptions();
  Assert(c.Valid&&c.Net(1,46000m,46200m)==1.539m&&c.Net(-1,46000m,45800m)==1.541m);
  Assert(!new Assumptions{Quantity=0}.Valid&&!new Assumptions{Minutes=61}.Valid);
  var bytes=Chime.Load();
  Assert(Output.ValidWave(bytes)&&bytes.Length==123524);
  bytes[22]=1;Assert(!Output.ValidWave(bytes)&&!Output.ValidWave(null));
  Console.WriteLine("PASS long/short net P&L, fee, quantity, timer limits, valid and malformed embedded audio");
  foreach(int d in new[]{1,-1}){
   long t=start+10000;
   var tape=new Tape();
   var sim=new Simulator(c);
   var s=new Signals();var v=new ViewData();
   var a=new LiveGuide(5){Fast=new Lead{Sign=d}};
   var b=new LiveGuide(10){Fast=new Lead{Sign=d}};
   var r=new RWatch{Five=new RSignal{Minutes=5,End=start},Ten=new RSignal{Minutes=10,End=start}};
   s.F=s.Futures.Rows;s.S=s.Cash.Rows;s.Futures.Fresh=s.Cash.Fresh=true;
   s.F[1]=s.F[2]=s.S[1]=Tick(d);
   double p=46000+d*45;
   var f=s.Futures;f.LastTime=t;f.Last=p;f.End=t-1000;
   var box=new PriceBox(-d,46000,150,start-900000);
   var z=box.Inspect(p,46000,Tick(d),t-2000,start,300000,true);
   Assert(!z.Witnessed&&z.Rank==6);
   a.Include(z);
   Func<Projection> eval=()=>Simulator.Evaluate(d,t,s,v,a,b,r,c,0);
   Assert(!eval().Ready);
   box.Inspect(46000,46000,Tick(-d),t-1000,start,300000,false);
   z=box.Inspect(p,p,Tick(d),t,start,300000,false);
   Assert(z.Witnessed&&z.Direction==d);
   a.Support=a.Resistance=null;a.Include(z);
   var q=eval();
   Assert(q.Ready&&q.Entry==(decimal)p&&q.Stop==46000-d*165&&q.Target==q.Entry+d*525&&q.Ratio>=1.3m);
   Assert(q.Profit>0&&q.Loss<0&&q.Hold(t,c)=="최대 15분");
   Assert(!Simulator.Evaluate(d,t,s,v,a,b,r,c,d).Ready);
   b.Fast.Sign=-d;Assert(!eval().Ready);b.Fast.Sign=d;
   r.Five.Direction=-d;Assert(!eval().Ready);r.Five.Direction=0;
   s.F[1]=Tick(-d);Assert(!eval().Ready);s.F[1]=Tick(d);
   s.F[1].Buy=5-3*d;s.F[1].Sell=5+3*d;
   Assert(eval().Ready&&eval().Reason.Contains("흡수"));
   s.F[1]=Tick(d);
   s.Alert=-d;Assert(!eval().Ready);s.Alert=0;
   v.Direction=-d;Assert(!eval().Ready);v.Direction=0;
   s.Cash.Fresh=false;Assert(!eval().Ready);s.Cash.Fresh=true;
   f.LastTime=t-5000;Assert(eval().Entry==0);f.LastTime=t;
   z.Rejected=t-91000;Assert(!eval().Ready);z.Rejected=t;
   f.Last=p+d*100;Assert(!eval().Ready);f.Last=p;
   b.Include(new ZoneEvent{Role=d,Edge=p+d*100,Width=100});
   Assert(!eval().Ready&&eval().Ratio<1.3m);b.Resistance=b.Support=null;
   var highFee=new Assumptions{FeeIn=1,FeeOut=1};
   Assert(!Simulator.Evaluate(d,t,s,v,a,b,r,highFee,0).Ready);
   Func<Projection> current=()=>d>0?sim.Long:sim.Short;
   for(int i=1;i<=70;i++){
    t+=500;f.LastTime=t;f.End=t-1000;f.LastId=i;tape.Push(i,t,p,1,true);
    sim.Update(t,s,v,a,b,r,0,tape);
    if(i<=66)Assert(!current().Running);
   }
   q=current();
   Assert(q.Running&&q.Status.Contains("조건 충족")&&q.Until-q.Started==900000&&q.Hold(q.Started,c)=="남은 15:00");
   Assert(!(d>0?sim.Short:sim.Long).Running);
   decimal fixedEntry=q.Entry;f.Last=p+d*5;sim.Update(t+50,s,v,a,b,r,0,tape);
   Assert(q.Entry==fixedEntry&&q.Running);
   tape.Push(71,t+100,(double)q.Target,1,true);tape.Push(72,t+200,(double)q.Stop,1,true);
   sim.Update(t+500,s,v,a,b,r,0,tape);
   Assert(q.Finished&&q.Status=="목표 도달"&&!q.Running);
   for(int i=73;i<=137;i++){
    t+=500;f.Last=p;f.LastTime=t;f.End=t-1000;f.LastId=i;tape.Push(i,t,p,1,true);
    sim.Update(t,s,v,a,b,r,0,tape);
   }
   Assert(!current().Running&&current().Reason=="재진입 대기");
   q.Until=t+1000;
   Assert(!tape.Arm(136,q)&&tape.Arm(137,q));
   tape.Push(138,t+100,(double)q.Stop,1,false);tape.Push(139,t+200,(double)q.Target,1,false);
   Assert(tape.Result(t+300)==-1&&tape.Arm(139,q));
   tape.Push(140,t+1000,(double)q.Target,1,false);Assert(tape.Result(t+1000)==2);
   q.Until=t+900000;
   Assert(tape.Arm(140,q));tape.Push(142,t+1100,(double)q.Target,1,false);
   Assert(tape.Result(t+1200)==-2&&tape.Arm(142,q)&&tape.Result(t+11000)==-2);
   sim.Reset(tape);Assert(tape.Result(t+1200)==-2&&!sim.Long.Running&&!sim.Short.Running);
   Console.WriteLine("PASS "+q.Name+" live rejection, price levels, ratio, flow filters, stale data, startup hold, cooldown, fixed prices, first hit, expiry and gap");
  }
 }
}
