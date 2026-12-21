using System;
using System.Linq;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class Tests {
 static void More(){
  var entries=((object[])Read.Json(Load("replay"))).Cast<Map>().ToArray();
  var tape=new Tape();var joined=new Tape();long t=0;
  for(int i=0;i<entries.Length;i++){
   var m=entries[i];
   t=Convert.ToInt64(m["T"]);long id=Convert.ToInt64(m["a"]);
   double p=Read.D(m["p"]),q=Read.D(m["q"]);bool buy=!(bool)m["m"];
   tape.Push(id,t,p,q,buy);
   if(i>=1975)joined.Push(id,t,p,q,buy);
  }
  var js=new System.Web.Script.Serialization.JavaScriptSerializer();
  long target=Convert.ToInt64(entries[1975]["a"]);
  var firstPage=js.Serialize(entries.Skip(975).Take(1000));
  Assert(!joined.Prepend(js.Serialize(entries.Skip(975).Take(999)),target));
  Assert(joined.Prepend(firstPage,target));
  Assert(!joined.Prepend(firstPage,target));
  Assert(joined.Prepend(js.Serialize(entries.Take(975)),target-1000));
  double[] buySum={2.365,4.708,9.777,17.755},sellSum={4.725,9.526,29.586,38.005},opens={46487.5,46480.8,46519.8,46535.7};
  foreach(var feed in new[]{tape,joined}){
   var s=feed.Snapshot(t);
   Assert(s.End==1797753715000&&s.Seconds==300);
   for(int i=0;i<4;i++){
    var w=s.Rows[i+1];int sec=Signals.Periods[i+1];
    Assert(w!=null&&Math.Abs(w.Buy-buySum[i])<1e-8&&Math.Abs(w.Sell-sellSum[i])<1e-8);
    Assert(w.Open==opens[i]&&w.Close==46480.6&&w.PricePath[0]==w.Open&&w.PricePath[sec]==w.Close);
    Assert(w.DeltaPath.Length==sec+1&&w.DeltaPath[sec]==w.Net&&w.DeltaPath[0]==0);
    Assert(Math.Abs(w.Change-100*(46480.6/opens[i]-1))<1e-8);
    Console.WriteLine("PASS "+sec+"s "+w.Net+" BTC, "+w.Change+"%, "+Reaction.Assess(w,sec,false).Text);
   }
   Assert(!feed.Snapshot(t+8001).Fresh&&feed.Snapshot(t+8001).Rows.All(w=>w==null));
   feed.Reset();Assert(feed.Snapshot(t).Rows.All(w=>w==null)&&!feed.Prepend(firstPage,target));
  }
  for(int dir=-1;dir<=1;dir++)foreach(int flow in new[]{-1,1}){
   var w=new Window{Open=100,Close=100+dir*.02,Buy=flow==1?6.12:3.88,Sell=flow==1?3.88:6.12,Active=20};
   foreach(int sec in new[]{30,60,180,300}){
    var r=Reaction.Assess(w,sec,false);
    Assert(r.Watch==(dir!=flow)&&r.Side==(dir==0?-flow:dir));
    Assert(r.Text.Contains(dir==0?"물량 흡수":dir==flow?"유효":"강세"));
   }
   w.Buy=w.Sell=4;Assert(Reaction.Assess(w,300,false).Text=="압력 혼재");
   w.Buy=.1;w.Sell=.2;Assert(Reaction.Assess(w,30,false).Text=="거래량 부족"&&Reaction.Assess(w,30,true).Watch==(dir!=-1));
   w.Active=2;Assert(Reaction.Assess(w,30,true).Text=="거래량 부족");
  }
  foreach(int direction in new[]{1,-1}){
   var w=new Window{Open=100,Close=100+.05*direction,Buy=5.5,Sell=4.5,Active=30};
   var old=new Window{Open=100,Close=100.01,Buy=10,Sell=10,Active=25};
   Assert(w.FlowSide==1&&Reaction.ThinMove(w,old,30,false).Contains(direction==1?"저항":"지지"));
   old.Close=100.03;Assert(Reaction.ThinMove(w,old,30,false)==null);
  }
  var synthetic=new Tape();
  for(int j=0;j<=302;j++){
   long stamp=1700000000000L+j*1000;
   synthetic.Push(1+j,stamp,100+j,1,true);synthetic.Push(1+j,stamp,4000,44,false);
   var frame=synthetic.Snapshot(stamp);
   for(int k=1;k<=4;k++){
    int sec=Signals.Periods[k];
    if(j<=sec)Assert(frame.Rows[k]==null);else Assert(frame.Rows[k].Buy==sec&&frame.Rows[k].Sell==0&&frame.Rows[k].Open==100+j-sec-1&&frame.Rows[k].Close==100+j-2);
   }
  }
  Console.WriteLine("PASS all 6 relations, 55%/0.02% boundaries, volume, warm-up, half-open endpoints and deduplication");
  foreach(int dir in new[]{-1,1})foreach(int min in new[]{5,10}){
   long end=t/600000*600000;var a=new List<Bar>();
   for(int i=0;i<100;i++){
    double close=i<97?100+Math.Sin(i):100;
    double low=i<97||dir<0?close-.1:95+i-97,high=i<97||dir>0?close+.1:105-i+97;
    double vol=30,net=i<97?0:-dir*(4+i-97);
    for(int j=0;j<min/5;j++){
     long ts=end-(100-i)*min*60000L+j*300000;
     a.Add(new Bar(new object[]{ts,close,high,low,close,vol*5/min,ts+299999,0,0,(vol+net)*2.5/min},300000));
    }
   }
   var z=BandReview.Inspect(a.ToArray(),end,min,8);
   Assert(z.Returned&&z.Confirmed&&z.Direction==dir);
   a.Last().B=a.Last().V/2;
   Assert(!BandReview.Inspect(a.ToArray(),end,min,8).Confirmed);
   a.RemoveAt(30);Assert(BandReview.Inspect(a.ToArray(),end,min,8).End==0);
  }
  Console.WriteLine("PASS 5m/10m NWE and BB returns, rising lows / falling highs, CVD, pressure increase, missing candle");
 }
}
