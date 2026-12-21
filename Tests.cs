using System.Linq;
using System;
using System.IO;
partial class Tests {
 static void Assert(bool condition){if(!condition)throw new Exception("Failed");}
 static string Load(string name){return File.ReadAllText("samples/"+name+".json");}
 static void BothSides(Bar[] history,long t){
  for(int min=5;min<=10;min+=5){
   for(int sign=-1;sign<=1;sign+=2){
    long end=t/(min*60000L)*(min*60000L);
    foreach(var b in history){
     long j=(b.T-end+12L*min*60000)/(min*60000L);
     if(b.T<end-12L*min*60000)j=-1;
     b.C=b.O=j<0?100:100+sign*(.5+j*.04);
     b.H=b.C+.04;b.L=b.C-.04;b.V=10;b.B=sign>0?2:8;
     if(j>=0&&j%3==2){if(sign>0)b.L=99.9;else b.H=100.1;}
    }
    var z=Structure.Get(history,t,min,8,null,null);
    Console.WriteLine(min+"m "+z.Warning+" / "+z.Summary+" / "+z.Tests+" / "+z.SupportTests);
    Assert(sign>0?z.Defend==4&&z.LowerWicks==4&&z.SellAbsorb&&z.HighTrend==1:z.Reject==4&&z.UpperWicks==4&&z.Absorb&&z.LowTrend==-1);
    foreach(var b in history){
     long j=(b.T-end+12L*min*60000)/(min*60000L);
     if(b.T<end-12L*min*60000)continue;
     if(sign>0)b.H=103-j*.1;else b.L=97+j*.1;
    }
    z=Structure.Get(history,t,min,8,Tuple.Create(t,.15),null);
    Assert(sign>0?z.DownCompression&&!z.Compression:z.Compression&&!z.DownCompression);
    foreach(var b in history){
     if(b.T<end-12L*min*60000)continue;
     if(sign>0)b.L=99;else b.H=101;
    }
    z=Structure.Get(history,t,min,8,null,null);
    Assert(z.Defend+z.Reject<=1);
    foreach(var b in history){
     if(b.T<end-min*60000L||b.T>=end)continue;
     b.C=100-sign;b.H=102;b.L=98;
    }
    z=Structure.Get(history,t,min,8,null,null);
    Assert(z.Reject==0&&z.Defend==0);
   }
  }
  var w=new Walls();
  var book=new System.Collections.Generic.Dictionary<string,object>();
  book["a"]=new object[]{new object[]{101,.1},new object[]{102,5},new object[]{103,.1}};
  book["b"]=new object[]{new object[]{98,.1},new object[]{99,5},new object[]{100,.1}};
  w.Dispatch(book,true,t);
  var sale=new System.Collections.Generic.Dictionary<string,object>{{"m",true},{"p",99},{"q",4}};
  var buy=new System.Collections.Generic.Dictionary<string,object>{{"m",false},{"p",102},{"q",4}};
  w.Dispatch(sale,false,t+10);
  var bid=(object[])((object[])book["b"])[1];var ask=(object[])((object[])book["a"])[1];
  bid[1]=ask[1]=.1;w.Dispatch(book,true,t+150);
  bid[1]=ask[1]=5;w.Dispatch(book,true,t+250);
  Assert(w.Bid.State(t+250).Refills==1&&w.State(t+250).Refills==0);
  w.Dispatch(buy,false,t+500);ask[1]=.1;w.Dispatch(book,true,t+600);
  ask[1]=5;w.Dispatch(book,true,t+700);Assert(w.State(t+700).Refills==1);
  w.Dispatch(sale,false,t+800);bid[1]=.1;
  for(int j=1;j<=7;j++)w.Dispatch(book,true,t+1000*j);
  Assert(w.Bid.State(t+7000).Faded&&!w.State(t+7000).Faded);
  Console.WriteLine("PASS bid/ask separation and mirrored 5m/10m contacts, compression, continuity and resets");
 }
 static Window Tick(int d){
  return new Window{Open=100,Close=100+d*.1,Early=100+d*.02,Late=100+d*.06,Buy=5+d*3,Sell=5-d*3,Active=22,High=101,Low=99};
 }
 static void LiveTests(){
  long now=1797749581200;
  foreach(bool spot in new[]{true,false}){
   var tape=new Tape();
   foreach(System.Collections.Generic.Dictionary<string,object> m in (object[])Read.Json(Load(spot?"spot_tape":"futures_usds_tape"))){
    tape.Push(Convert.ToInt64(m["a"]),Convert.ToInt64(m["T"]),Read.D(m["p"]),Read.D(m["q"]),!(bool)m["m"]);
   }
   var x=tape.Get(now,30);var y=tape.Get(now,60);
   Assert(x!=null&&y!=null&&Math.Abs(x.Buy-(spot?.19354:3.461))<1e-7&&Math.Abs(x.Sell-(spot?.19381:2.659))<1e-7);
   Assert(Math.Abs(y.Buy-(spot?.28059:5.443))<1e-7&&Math.Abs(y.Sell-(spot?.25247:3.095))<1e-7);
   Assert(tape.Get(now+9000,30)==null);
   tape.Push(900000000,now,1,2,true);Assert(tape.Get(now,30)==null);
  }
  Console.WriteLine("PASS 1000 BTCUSDC aggregate trades, 30s/60s buy and sell, stale and ID gap");
  var hist=Structure.Decode(Load("trend"));
  foreach(int d in new[]{-1,1}){
   int side;var w=Tick(d);
   Assert(Signals.Response(w,out side).Contains("유효")&&side==d);
   Assert(Signals.Direction(w,w).Contains("동반")&&Signals.Direction(Tick(-d),w).Contains("단독")&&Signals.Direction(Tick(0),w).Contains("선물 주도"));
   var x=new Signals();x.F[0]=w;x.F[1]=x.S[1]=w;x.F[2]=Tick(-d);
   x.Movement(w,Tick(-d));Assert(x.SpeedSide==d);
   for(int i=0;i<hist.Length;i++){
    var b=hist[i];b.O=b.C=200+d*.1*i;b.L=b.C-.01;b.H=b.C+.01;b.V=i==hist.Length-1?10:1;
   }
   x.Evaluate(hist,8,5,true);Assert(x.Adx>99&&x.Alert==d);
   foreach(int minutes in new[]{5,10}){
    x.Evaluate(hist,8,minutes,true);
    Assert(x.Trend==(d==1?"강한 상승":"강한 하락")&&x.RiskSide==(d==1?"숏 위험":"롱 위험"));
    Assert(x.TrendHint(minutes).Contains(minutes+"분")&&x.TrendHint(minutes).Contains(d==1?"숏 포지션":"롱 포지션"));
    x.Evaluate(hist,8,minutes,false);Assert(x.Alert==0&&x.RiskSide==""&&x.Trend=="체결 자료 대기");
    x.Evaluate(hist,8,minutes,true);x.Evaluate(null,8,minutes,false);
    Assert(x.Alert==0&&x.RiskSide==""&&x.Trend=="마감봉 대기");
   }
   var flat=hist.Select(b=>new Bar(new object[]{b.T,100,101,99,100,1,b.T+299999,0,1,.5},300000)).ToArray();
   x.Evaluate(hist,8,5,true);x.Evaluate(flat,8,5,true);
   Assert(x.Alert==0&&x.Trend=="추세 약함"&&x.RiskSide=="");
   x.S[1]=null;x.Evaluate(hist,8,5,true);Assert(x.RiskSide==""&&x.Trend=="체결량 확인 중");
   Console.WriteLine("PASS futures trend, opposing position warning, 5/10m, flat and stale data reset "+d);
   w.Close=100;Assert(Signals.Response(w,out side).Contains(d>0?"매수 물량":"매도 물량")&&side==-d);
   w.Buy=w.Sell=.001;Assert(Signals.Response(w,out side).Contains("부족")&&side==0);
  }
  for(int i=0;i<hist.Length;i++){
   var b=hist[i];b.O=b.C=100;b.H=i%4==0?101:100.1;b.L=i%4==0?99:99.9;
  }
  Assert(PriceZone.Find(hist,true).Count==9&&PriceZone.Find(hist,false).Count==9);
  var meter=new SpreadMeter();for(int i=40;i>0;i--)meter.Update(now-1000*i,.1);
  meter.Update(now,.5);Assert(meter.Multiple(now)>4&&meter.Multiple(now+4000)<0);
  var oi=PositionChange.Parse(Load("oi"));Assert(!double.IsNaN(oi.Delta)&&oi.Half!=null);
  var a=new Signals();a.Interest(oi,null,oi.End+610000);Assert(a.OI=="자료 대기");
  var last=hist[hist.Length-1];last.T=oi.End-300000;last.C=101;last.B=9;last.V=10;
  hist[hist.Length-2].T=last.T-300000;
  a.Interest(new PositionChange{End=oi.End,Delta=-.5},new[]{hist[hist.Length-2],last},oi.End);
  Assert(a.Meaning.Contains("숏 정리"));
  for(int i=0;i<hist.Length;i++){hist[i].T=(now/60000-1-hist.Length+i)*60000;hist[i].V=1;hist[i].B=.5;}
  a.F[2]=Tick(1);a.Abnormal(hist,now,5);Assert(a.Wide&&a.Spike);
  Console.WriteLine("PASS 2-way absorption, continuation, low volume, alignment, reversal, ADX alerts, zones, spread, OI, spike");
 }
 static void Main(){
  ScenarioTests();AdvanceTests();ExhaustionTests();OverviewTests();More();LiveTests();
  var history=Structure.Decode(Load("trend"));
  long t0=history[history.Length-1].T+60000;
  foreach(var b in history){b.V=20;b.B=10;}
  int move;
  foreach(int side in new[]{1,-1}){
   var detector=new Focus();
   for(int j=0;j<=15;j++){
    detector.Add(j+1,t0+j*1000,46000+side*j,.25,side>0);
    if(j<15)Assert(detector.Signal(t0+j*1000,history,out move)==0);
   }
   Assert(detector.Signal(t0+15000,history,out move)==side&&move==side);
   Assert(detector.Signal(t0+20000,history,out move)==0);
   detector.Add(18,t0+16000,46000,15,side>0);
   Assert(detector.Signal(t0+16000,history,out move)==0);
  }
  var focus=new Focus();
  focus.Add(1,t0,46000,1,true);focus.Add(2,t0+15000,46000,50,true);
  Assert(focus.Signal(t0+15000,history,out move)==0);
  focus.Reset();
  for(int j=0;j<=15;j++)focus.Add(j+1,t0+j*1000,46000-j,.2,j%2==0);
  Assert(focus.Signal(t0+15000,history,out move)==0);
  focus.Reset();
  for(int j=0;j<=15;j++)focus.Add(j+1,t0+j*1000,46000-j,.2,true);
  Assert(focus.Signal(t0+15000,history,out move)==1&&move==-1);
  foreach(var b in history){b.V=100;b.B=50;}
  Assert(focus.Signal(t0+15000,history,out move)==0);
  var stream=new Walls();
  foreach(var obj in (object[])Read.Json(Load("trades"))){
   var map=(System.Collections.Generic.Dictionary<string,object>)obj;
   stream.Dispatch(map,false,Convert.ToInt64(map["T"]));
  }
  Console.WriteLine("PASS concentration both directions, divergence, 250 trade replay, gaps, thresholds and expiration");
  long now=1797742220000;
  var hist=Structure.Decode(Load("trend"));
  long stamp=hist[hist.Length-1].T+12345;
  BothSides(Structure.Decode(Load("trend")),stamp);
  var a5=Structure.Get(hist,stamp,5,8,null,null);
  var a10=Structure.Get(hist,stamp,10,8,null,null);
  Assert(a5!=null&&a10!=null&&a5.End==stamp-12345&&a10.End%600000==0);
  Console.WriteLine(a5.Central+" "+a5.Summary+" | "+a10.Central);
  hist[hist.Length-1].C*=2;
  Assert(Structure.Get(hist,stamp,5,8,null,null).Nwe==a5.Nwe);
  hist[hist.Length-3].T++;Assert(Structure.Get(hist,stamp,5,8,null,null)==null);
  hist=Structure.Decode(Load("trend"));
  for(int i=0;i<hist.Length;i++){
   Bar bar=hist[i];bar.O=bar.C=100;bar.H=100.2;bar.L=99.8;bar.V=10;bar.B=5;
  }
  Assert(Math.Abs(Structure.Get(hist,stamp,5,8,null,null).Nwe-100)<.0001);
  for(int j=0;j<12;j++){
   var b=hist[287+j];b.C=b.O=99.5-j*.02;b.H=j%3==2?100.5:99.53-j*.02;b.L=b.C-.1;b.B=8;
  }
  var fall=Structure.Get(hist,stamp,5,8,null,null);
  Console.WriteLine(fall.Tests+" "+fall.Lows+" "+fall.Supply);
  Assert(fall.LineRead=="중앙선 아래 · 저항 "+fall.Reject+"회"&&fall.LineSide==-1);
  Assert(fall.LineHint(5).Contains("5분봉 종가")&&fall.LineHint(10).Contains("NWE 중앙선"));
  var spotLine=new Structure{Nwe=100,LastClose=100.12};
  Assert(spotLine.LineRead=="중앙선보다 0.12% 위");
  spotLine.Defend=2;Assert(spotLine.LineRead=="중앙선 위 · 지지 2회");
  spotLine.LastClose=100;Assert(spotLine.LineRead=="중앙선과 일치");
  spotLine.LastClose=99.999;Assert(spotLine.LineRead=="중앙선보다 0.01% 미만 아래");
  Assert(new Structure().LineRead=="마감봉 대기");
  Console.WriteLine("PASS intuitive close vs center, support, resistance, equality, precision and missing data");
  Assert(fall.Reject>=2&&fall.LowTrend==-1&&fall.Absorb);
  for(int j=0;j<12;j++)hist[287+j].L=97+j*.1;
  var pinch=Structure.Get(hist,stamp,5,8,Tuple.Create(stamp,.1),null);
  Assert(pinch.Compression&&pinch.LowTrend==1);
  for(int j=0;j<hist.Length;j++){hist[j].O=hist[j].C=100;hist[j].H=100.05;hist[j].L=99.95;}
  hist[297].C=101;hist[297].H=101;
  hist[298].C=100.7;hist[298].H=100.9;
  var line=Structure.Center(hist,298,8);
  hist[298].O=100.5;hist[298].L=line;
  Assert(Structure.Get(hist,stamp,5,8,null,null).Support);
  var above=Structure.Get(hist,stamp,5,8,null,null);
  Assert(above.LineRead=="중앙선 돌파 후 지지");
  Assert(above.Warning=="상향 돌파 후 지지"&&above.Summary==above.Warning);
  for(int i=0;i<hist.Length;i++){
   var b=hist[i];double oldH=b.H;b.H=200-b.L;b.L=200-oldH;b.O=200-b.O;b.C=200-b.C;b.B=b.V-b.B;
  }
  var below=Structure.Get(hist,stamp,5,8,null,null);
  Assert(below.LineRead=="중앙선 이탈 후 저항");
  Assert(below.Warning=="하향 이탈 후 저항"&&below.Summary==below.Warning);
  Console.WriteLine("PASS both direction labels in summary and NWE analysis");
  var w=new Walls();
  var levels=new System.Collections.Generic.Dictionary<double,double>{{99,.1},{100,5},{101,.2}};
  w.Book(stamp,levels);w.Trade(stamp+100,100,4);levels[100]=.2;w.Book(stamp+150,levels);
  levels[100]=5;w.Book(stamp+800,levels);Assert(w.State(stamp+800).Refills==1);
  levels[100]=.1;w.Trade(stamp+950,100,4);
  for(int j=1;j<=7;j++)w.Book(stamp+1000*j,levels);
  Assert(w.State(stamp+7000).Faded&&w.State(stamp+12000).Price==0);
  var cancel=new Walls();levels[100]=5;cancel.Book(stamp,levels);levels[100]=.1;cancel.Book(stamp+200,levels);levels[100]=5;cancel.Book(stamp+400,levels);
  Assert(cancel.State(stamp+400).Refills==0);
  Console.WriteLine("PASS 5/10m NWE, no repaint, gap rejection, absorption, rising lows, wall refill/depletion/cancellation");
  var flat=Read.Bars(Load("spot"));
  foreach(var x in flat){x.O=x.C=100;x.H=100.5;x.L=100;x.V=10;x.B=5;}
  Assert(ViewData.Analyze(flat,now,100,null).RiseLevel==0);
  Assert(ViewData.Analyze(flat,now,100.30,null).RiseLevel==1);
  Assert(ViewData.Analyze(flat,now,100.30,null,3).RiseLevel==2);
  Assert(ViewData.Analyze(flat,now,100.30,Tuple.Create(now,-.6)).RiseLevel==2);
  Assert(ViewData.Analyze(flat,now,100.30,Tuple.Create(now-600001,-.6)).RiseLevel==1);
  Assert(ViewData.Analyze(flat,now,100.20,Tuple.Create(now,-.6),3).RiseLevel==1);
  Assert(ViewData.Analyze(flat,now,100.80,null).RiseLevel==2);
  Assert(ViewData.Analyze(flat,now,99,null,7).RiseLevel==0);
  Assert(ViewData.Analyze(flat,now,99,null,7).Level==2);
  foreach(var x in flat)x.B=8;
  Assert(ViewData.Analyze(flat,now,100.30,null).RiseLevel==2);
  Assert(ViewData.Analyze(flat,now+200000,101,null)==null);
  bool buy;
  Assert(Streams.Liquidation(@"{""o"":{""s"":""BTCUSDC"",""S"":""BUY"",""z"":""0.1"",""T"":123}}",out buy)==123&&buy);
  Assert(Streams.Liquidation(@"{""o"":{""s"":""BTCUSDC"",""S"":""BUY"",""z"":""0"",""T"":123}}",out buy)==0);
  var ticks=new System.Collections.Generic.List<long>{now-60000,now-59000,now-1000,now,now+10};
  Assert(Streams.CountRecent(ticks,now)==3);
  Console.WriteLine("PASS upward risk thresholds, corroboration, expiry, both directions, forced buys");
  var top=Read.Ratio(Load("positions"));
  Assert(Read.PositionShare(top,1797742501000)==56.89);
  Assert(Math.Round(100-Read.PositionShare(top,1797742501000),2)==43.11);
  Assert(Read.PositionShare(null,now)==-1&&Read.PositionShare(top,top.Item1-1)==-1&&Read.PositionShare(top,top.Item1+600001)==-1);
  Assert(Read.PositionShare(Tuple.Create(now,50d),now)==50);
  Console.WriteLine("PASS 5m top position sample, empty, stale, future and neutral");
  var bars=Read.Bars(Load("spot"));
  var oi=Read.Interest(Load("oi"));
  var ratios=Read.Ratio(Load("ratio"));
  Assert(Math.Abs(ratios.Item2-68.42)<.001);
  var v=ViewData.Analyze(bars,now,46451.98,oi);
  Assert(v!=null&&v.End==1797742200000);
  var flow=Flow.Decode(Load("fut"),300000);
  var f=Flow.Current(flow,now,false);
  Assert(f.Time==1797741900000&&f.Share==61.3&&f.Lead=="매수 우세");
  Assert(Flow.Current(flow,now+600000,false)==null);
  var other=new Flow{Time=1797742200000,Buy=1,Sell=3};
  Assert(Flow.Current(new[]{other},now,true).Lead=="매도 우세");
  Assert(Flow.Current(new[]{other},now+60000,true)==null);
  Assert(new Flow().Share<0&&new Flow{Buy=1,Sell=1}.Lead=="균형");
  Assert(ViewData.Analyze(bars,now,40000,oi).Level==2);
  Assert(ViewData.Analyze(bars,now+240000,46400,oi)==null);
  Assert(Streams.Sell("{\"o\":{\"s\":\"BTCUSDC\",\"S\":\"SELL\",\"z\":\"1.2\",\"T\":123}}")==123);
  Assert(Streams.Sell("{\"o\":{\"s\":\"BTCOTHER\",\"S\":\"SELL\",\"z\":\"1.2\",\"T\":123}}")==0);
  Assert(Read.Price("{\"symbol\":\"BTCUSDC\",\"price\":\"46450.1\"}")==46450.1);
  Console.WriteLine("PASS BTCUSDC market sample "+f.Share+"% / "+(100-f.Share)+"%, risk, one-minute, missing data, symbol filter");
 }
}
