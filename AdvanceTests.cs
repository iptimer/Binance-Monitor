using System;
using System.Linq;
partial class Tests {
 static Bar TestBar(long t,double low,double high,double close){
  return new Bar(new object[]{t,close,high,low,close,5,t+299999,0,0,3},300000);
 }
 static void AdvanceTests(){
  long now=1797776400000L;
  foreach(int d in new[]{-1,1}){
   var history=new double[]{-50,-50+d*3,-50+d*5};
   var tick=Tick(d);
   var f=Lead.Make(history,-50+d*8,tick);
   Assert(f.Surge&&f.Sign==d&&f.Steps==3);
   var early=Lead.Make(history,-50+d*8,Tick(-d));
   Assert(early.Watch&&!early.Surge&&early.Text.Contains(d>0?"가격 하락":"가격 상승"));
   Assert(f.Watch&&f.Text.Contains(d>0?"매수 동반":"매도 동반"));
   Assert(!Lead.Make(history,-50+d*5.1,tick).Surge);
   Assert(!Lead.Make(history,-50+d*8,null).Surge);
   tick.Active=1;Assert(!Lead.Make(history,-50+d*8,tick).Watch);
   Assert(Lead.Make(history,-50+d*4,Tick(d)).Sign==-d);
   var box=new PriceBox(d,100,10,now-600000);
   Func<double,int,int,ZoneEvent> point=(p,move,sec)=>box.Inspect(100+p*d,100+p*d,Tick(move),now+sec*1000,now,300000,false);
   Assert(point(-4,d,0).Rank==0);
   Assert(point(-2,d,1).Text.Contains("접근"));
   var touch=point(.3,d,2);
   Assert(touch.Text.Contains("시험 중")&&touch.Level==100+d*10);
   Assert(touch.Display==(d>0?"↑ 상향 돌파 시도":"↓ 하향 이탈 시도"));
   var paused=point(.4,-d,2);
   Assert(paused.Direction==0&&paused.Display==(d>0?"저항 접촉":"지지 접촉"));
   Assert(point(.4,d,3).Text.Contains("시험 중")&&box.Count==1);
   var fail=point(-2.4,d,4);
   Assert(fail.Direction==-d&&fail.Text.Contains("실패"));
   var burst=point(-4.5,-d,5);
   Assert(burst.Direction==-d&&burst.Rank==10&&burst.Text.Contains(d==1?"급락":"급등"));
   Assert(point(-2,d,6).Display==(d>0?"↑ 다시 위로 돌파 시도":"↓ 다시 아래로 이탈 시도"));
   Assert(point(.3,d,7).Text.Contains("재시도")&&box.Count==2);
   var pass=point(12,d,8);
   Assert(pass.Text.Contains("미확정")&&pass.SideName==(d>0?"상단 저항":"하단 지지"));
   Assert(pass.Display==(d>0?"↑ 상향 돌파 중 · 미확정":"↓ 하향 이탈 중 · 미확정"));
   Assert(fail.Display==(d>0?"↓ 저항에 막혀 하락":"↑ 지지선에서 반등"));
   Assert(burst.Display==(d>0?"↓ 저항에 막힘 · 급락 주의":"↑ 지지선 반등 · 급등 주의"));
   box.Closed(TestBar(now,100+d*11-2,100+d*11+2,100+d*11),now+300000);
   Assert(box.Role==d);
   box.Closed(TestBar(now+300000,100+d*14-2,100+d*14+2,100+d*14),now+600000);
   Assert(box.Role==-d);
   var flip=box.Inspect(100+d*15,100+d*15,Tick(d),now+600001,now+600000,300000,false);
   Assert(flip.Text.Contains("확정")&&flip.Direction==d);
   var retest=box.Inspect(100+d*9,100+d*9,Tick(-d),now+600010,now+600000,300000,false);
   Assert(retest.Text.Contains("재시험")&&retest.Role==-d);
   Assert(flip.Display.Contains(d>0?"저항선 위로 올라섬":"지지선 아래로 내려감"));
   Assert(retest.Display.Contains(d>0?"넘었던 저항선까지 하락":"깨진 지지선 회복 시도"));
   var pair=new LiveGuide(5);
   pair.Include(pass);pair.Include(flip);pair.Include(burst);
   Assert(pair.Resistance.Role==1&&pair.Support.Role==-1&&pair.Best==burst);
   Assert((d>0?pair.Resistance:pair.Support)==burst);
   pair.Clear();Assert(pair.Resistance==null&&pair.Support==null&&pair.Best==null);
   var bounce=box.Inspect(100+d*16,100+d*16,Tick(d),now+601000,now+600000,300000,false);
   Assert(bounce.Rank==10&&bounce.Direction==d);
  }
  Console.WriteLine("PASS live fast slope and surge, opposite flow, weak volume, two-way touch, rejection, retry, role change, strong retest");
  var raw=Structure.Decode(Load("guide"));
  var closed=raw.Take(raw.Length-1).ToArray();
  foreach(object[] row in (object[])Read.Json(Load("zone_ref"))){
   int min=Convert.ToInt32(row[0]),d=Convert.ToInt32(row[1]);
   long t=Convert.ToInt64(row[2]);
   var b=ZoneBook.Build(raw,t,min);var box=d>0?b.Upper:b.Lower;
   Assert(box.Known==Convert.ToInt64(row[3])&&Math.Abs((d>0?box.Low:box.High)-Read.D(row[4]))<1e-8);
   Assert(Math.Abs(box.Width-Read.D(row[5]))<1e-8);
   Assert(ZoneBook.Build(closed.Where(k=>k.T!=t-3000000).ToArray(),t,min)==null);
   var running=raw.Last();
   var sample=new Samples{Fresh=true,LastTime=t+5000,Last=running.C,LiveHigh=running.H,LiveLow=running.L};
   sample.Rows[1]=Tick(d);
   var r=RSignal.Evaluate(closed,t,min);
   var guide=new LiveGuide(min);
   guide.Update(closed,running,sample,r,t+5200);
   Assert(guide.Best!=null&&guide.Fast!=null);
   double value=guide.Fast.Value;
   guide.Update(closed,running,sample,r,t+5800);
   Assert(value==guide.Fast.Value);
   sample.Fresh=false;guide.Update(closed,running,sample,r,t+6100);
   Assert(guide.Best==null&&guide.Fast==null&&guide.Resistance==null&&guide.Support==null);
  }
  Console.WriteLine("PASS independent pandas comparison on four 5m/10m box edges and ATRs, live projection, gap and stale prevention");
  foreach(int min in new[]{5,10}){
   long span=min*60000;
   for(int k=0;k<40;k++){
    long end=now-k*span;
    var prior=RSignal.Evaluate(raw,end-span,min);
    var check=RSignal.Evaluate(raw,end,min);
    var bars=Structure.Closed(raw,end-span,min,200);
    var last=Structure.Closed(raw,end,min,200).Last();
    var f=Lead.Project(bars,prior,last.H,last.L,last.C,null);
    Assert(Math.Abs(f.Value-check.Fast)<1e-8);
   }
  }
  Console.WriteLine("PASS 80 projected versus final fast values");
  EmergencyTests();
 }
}
