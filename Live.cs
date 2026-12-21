using System;
using System.Collections.Generic;
using System.Linq;
using Map=System.Collections.Generic.Dictionary<string,object>;
public class Window{
 public double Buy,Sell,Open,Close,High,Low,Early,Late;
 public int Active;
 public double[] PricePath,DeltaPath;
 public double Net{get{return Buy-Sell;}}
 public double Volume{get{return Buy+Sell;}}
 public double Share{get{return Volume>0?100*Buy/Volume:-1;}}
 public double Change{get{return Open>0?100*(Close/Open-1):0;}}
 public int Dir{get{return Change>=.02-1e-10?1:Change<=-.02+1e-10?-1:0;}}
 public int FlowSide{get{return Share>=55-1e-10?1:Share<=45+1e-10?-1:0;}}
 public bool Enough(int sec,bool spot=false){return Active>=Math.Min(4,sec/3)&&Volume+1e-10>=sec*(spot?.002:.02);}
}
public partial class Tape{
 class Cell{public long Sec;public double O,C,H,L,B,S;}
 readonly Cell[] ring=new Cell[620];long first,last,seq;
 public void Reset(){lock(ring){Array.Clear(ring,0,ring.Length);firstId=first=last=seq=0;if(tracker!=null)tracker.Gap=true;}}
 public void Push(long id,long t,double p,double q,bool buy){
  if(t<=0||p<=0||q<=0)return;
  lock(ring){
   if(seq>0&&id<=seq)return;
   if(seq>0&&(id!=seq+1||t<last-1000||t-last>30000))Reset();
   if(first==0){first=t;firstId=id;}
   seq=id;last=Math.Max(last,t);if(tracker!=null)tracker.Observe(t,p);
   long sec=t/1000,idx=sec%ring.Length;var c=ring[idx];
   if(c==null||c.Sec!=sec)c=ring[idx]=new Cell{Sec=sec,O=p,H=p,L=p};
   c.C=p;c.H=Math.Max(c.H,p);c.L=Math.Min(c.L,p);
   if(buy)c.B+=q;else c.S+=q;
  }
 }
 public bool Fresh(long now){lock(ring)return last>0&&last<=now+1500&&now-last<=8000;}
 public string Status(long now){
  lock(ring)return last==0?"연결 대기":!Fresh(now)?"수신 지연":(now-first<31000?"수집 "+Math.Max(0,(now-first)/1000)+"초":"정상");
 }
 public Window Get(long now,int sec,int back=0,bool trace=false){
  lock(ring){
   long end=now/1000-back,start=end-sec;
   if(!Fresh(now)||first>start*1000||sec+back>610)return null;
   var w=new Window();
   if(trace){w.PricePath=new double[sec+1];w.DeltaPath=new double[sec+1];}
   for(long i=start;i<end;i++){
    var c=ring[i%ring.Length];if(c==null||c.Sec!=i)continue;
    if(w.Active++==0){w.Open=c.O;w.Low=c.L;}
    w.Buy+=c.B;w.Sell+=c.S;w.High=Math.Max(w.High,c.H);w.Low=Math.Min(w.Low,c.L);w.Close=c.C;
    if(trace){w.PricePath[i-start+1]=w.Close;w.DeltaPath[i-start+1]=w.Net;}
    if(i<start+sec/3)w.Early=c.C;
    if(i<start+2*sec/3)w.Late=c.C;
   }
   if(trace&&w.Active>0){
    w.PricePath[0]=w.Open;
    for(int k=1;k<=sec;k++)if(w.PricePath[k]==0){w.PricePath[k]=w.PricePath[k-1];w.DeltaPath[k]=w.DeltaPath[k-1];}
   }
   return w.Active==0?null:w;
  }
 }
}
public class SpreadMeter{
 readonly Dictionary<long,double> history=new Dictionary<long,double>();long last;double value;
 public void Reset(){lock(history){history.Clear();last=0;}}
 public void Update(long t,double width){
  if(width<=0)return;
  lock(history){
   if(t<=last)return;if(t-last>4000)Reset();last=t;value=width;
   long s=t/1000;history[s]=width;
   if(history.Count>125)foreach(long k in history.Keys.Where(x=>x<s-120).ToArray())history.Remove(k);
  }
 }
 public double Multiple(long now){
  lock(history){
   if(last==0||now-last>3000||last-now>1500)return -1;
   var sorted=history.Where(x=>x.Key<now/1000&&x.Key>=now/1000-120).Select(x=>x.Value).OrderBy(x=>x).ToArray();
   return sorted.Length<30?0:value/sorted[sorted.Length/2];
  }
 }
}
public class PositionChange{
 public long End; public double Delta;public Tuple<long,double> Half;
 public static PositionChange Parse(string s){
  var d=((object[])Read.Json(s)).Cast<Map>().Where(x=>(string)x["symbol"]=="BTCUSDC").ToDictionary(x=>Convert.ToInt64(x["timestamp"]),x=>Read.D(x["sumOpenInterest"]));
  var t=d.Keys.Max();var p=new PositionChange{End=t,Delta=double.NaN};
  if(d[t]<=0)throw new FormatException();
  if(d.ContainsKey(t-300000)&&d[t-300000]>0)p.Delta=100*(d[t]/d[t-300000]-1);
  if(d.ContainsKey(t-1800000)&&d[t-1800000]>0)p.Half=Tuple.Create(t,100*(d[t]/d[t-1800000]-1));
  return p;
 }
 public Tuple<long,double> Value{get{return Half;}}
}
