using System;
using System.Linq;
partial class Tests {
 static void ExhaustionTests(){
  Assert(RSignal.Region(-20,-20)==1&&RSignal.Region(-80,-80)==-1);
  Assert(RSignal.Region(-19,-20.001)==0&&RSignal.Region(-82,-79.99)==0);
  Assert(RSignal.Exit(-1,0)==1&&RSignal.Exit(1,0)==-1);
  foreach(int d in new[]{-1,1}){
   Assert(RSignal.Exit(d,d)==0&&RSignal.Exit(0,d)==0);
  }
  var raw=Structure.Decode(Load("percentR"));
  foreach(int m in new[]{5,10}){
   int up=0,down=0,count=0;
   var reference=(object[])Read.Json(Load("ref"+m));
   foreach(object[] row in reference){
    long end=Convert.ToInt64(row[0]);
    var z=RSignal.Evaluate(raw,end+1900,m);
    Assert(z.Ready&&z.End==end&&Math.Abs(z.Fast-Read.D(row[1]))<1e-8&&Math.Abs(z.Slow-Read.D(row[2]))<1e-8);
    Assert(z.Zone==Convert.ToInt32(row[3])&&z.Direction==Convert.ToInt32(row[4]));
    if(z.Direction==1){up++;Assert(z.Label=="과매도 벗어남");}
    if(z.Direction==-1){down++;Assert(z.Label=="과매수 벗어남");}
    count++;
   }
   Assert(up>0&&down>0);
   long t=Convert.ToInt64(((object[])reference.Last())[0]);
   var closed=raw.Where(b=>b.T<t).ToArray();
   var z1=RSignal.Evaluate(closed,t,m);
   Assert(z1.Ready&&z1.Fast==RSignal.Evaluate(raw,t,m).Fast);
   Assert(!RSignal.Evaluate(closed.Take(closed.Length-1).ToArray(),t,m).Ready);
   Assert(!RSignal.Evaluate(closed.Where(b=>b.T!=t-3000000).ToArray(),t,m).Ready);
   Assert(!RSignal.Evaluate(closed,t+m*60000,m).Ready);
   Assert(!RSignal.Evaluate(null,t,m).Ready);
   var flat=closed.Select(b=>new Bar(new object[]{b.T,5,5,5,5,3,b.T+299999,0,1,1},300000)).ToArray();
   Assert(!RSignal.Evaluate(flat,t,m).Ready);
   Console.WriteLine("PASS %R "+m+"m matches pandas reference on "+count+" candles, up "+up+", down "+down+"; gaps, missing and flat data suppressed");
  }
  long time=1797737400000;
  var watch=new RWatch();
  watch.Update(raw,time+1500);
  Assert(watch.Five.Direction==1&&watch.Ten.Direction==1);
  watch.Update(null,time+2200);Assert(!watch.Five.Ready&&!watch.Ten.Ready);
  watch.Update(raw,1797774308000);Assert(watch.Five.Direction==-1);
  Func<double,double,string> label=(f,l)=>new RSignal{End=time,Fast=f,Slow=l,Zone=RSignal.Region(f,l)}.Label;
  Assert(label(-85,-67)=="단기만 과매도"&&label(-80,-82)=="둘 다 과매도");
  Assert(label(-70,-60)=="둘 다 -50 아래"&&label(-30,-25)=="둘 다 -50 위");
  Assert(label(-20,-40)=="단기만 과매수"&&label(-81,-30)=="단기만 과매도");
  Assert(RSignal.ValueText(-79.99)==">-80"&&RSignal.ValueText(-80.01)=="<-80");
  Console.WriteLine("PASS closed %R, single extreme, both extremes, midpoint, threshold rounding and data gaps");
 }
}
