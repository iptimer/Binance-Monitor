using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Focus {
 struct Tick { public long T; public double P,Q; public bool Buy; }
 readonly List<Tick> ticks=new List<Tick>();
 long first,last,id;
 public void Reset(){lock(ticks){ticks.Clear();first=last=id=0;}}
 public void Add(long seq,long t,double p,double q,bool buy){
  if(t<=0||q<=0||p<=0)return;
  lock(ticks){
   if(id!=0&&seq<=id)return;
   if(id!=0&&(seq!=id+1||t<last||t-last>15000))Reset();
   if(first==0)first=t;
   last=t;id=seq;
   if(ticks.Count==0||ticks[0].T<=t-15000)ticks.RemoveAll(x=>x.T<=t-15000);
   ticks.Add(new Tick{T=t,P=p,Q=q,Buy=buy});
  }
 }
 public int Signal(long now,Bar[] history,out int move){
  move=0;
  if(history==null)return 0;
  long end=(now-15000)/300000*300000;
  var bars=history.Where(b=>b.T<end&&b.T>=end-1800000).ToArray();
  if(bars.Length!=6)return 0;
  for(int i=0;i<6;i++)if(bars[i].T!=end-1800000+i*300000)return 0;
  lock(ticks){
   if(first==0||now-first<15000||last>now+1000||now-last>4000)return 0;
   double buys=0,sells=0,open=0,close=0;
   int bc=0,sc=0;long bt=-1,st=-1;
   foreach(var x in ticks){
    if(x.T<=now-15000||x.T>now)continue;
    if(open==0)open=x.P;
    close=x.P;
    if(x.Buy){buys+=x.Q;if(bt!=x.T/1000){bt=x.T/1000;bc++;}}
    else{sells+=x.Q;if(st!=x.T/1000){st=x.T/1000;sc++;}}
   }
   bool buy=buys>sells;
   double qty=buy?buys:sells;
   double baseline=bars.Sum(b=>buy?b.B:b.V-b.B)/120;
   if(baseline<=0||qty<Math.Max(2,baseline*2)||qty<.7*(buys+sells)||(buy?bc:sc)<3)return 0;
   move=close>open?1:close<open?-1:0;
   return buy?1:-1;
  }
 }
}
