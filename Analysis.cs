using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Net;
using System.Xml;
using System.IO;
using Map=System.Collections.Generic.Dictionary<string,object>;
public class Bar{
 public long T;public double O,H,L,C,V,B;
 public double Net{get{return 2*B-V;}}
 public Bar(object[] a,long duration=60000){
  T=Convert.ToInt64(a[0]);O=Read.D(a[1]);H=Read.D(a[2]);L=Read.D(a[3]);C=Read.D(a[4]);V=Read.D(a[5]);B=Read.D(a[9]);
  if(Convert.ToInt64(a[6])!=T+duration-1||T%duration!=0||L<=0||H<Math.Max(O,C)||L>Math.Min(O,C)||B<0||B>V)throw new FormatException();
 }
}
public class Read{
 public static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 public static long Now{get{return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}}
 public static string K(long t){return DateTimeOffset.FromUnixTimeMilliseconds(t).ToOffset(TimeSpan.FromHours(9)).ToString("HH:mm");}
 public static string Age(long t,long now){return now-t<60000?"":(" · "+((now-t)/60000)+"분 전");}
 public static string Signed(double x){return x.ToString("+0.00;-0.00;0.00",Inv);}
 public static double D(object x){double d=double.Parse(Convert.ToString(x,Inv),Inv);if(double.IsNaN(d)||double.IsInfinity(d))throw new FormatException();return d;}
 public static object Json(string s){return new JavaScriptSerializer().DeserializeObject(s);}
 public static Bar[] Bars(string s){return ((object[])Json(s)).Cast<object[]>().Select(a=>new Bar(a)).OrderBy(a=>a.T).ToArray();}
 public static Tuple<long,double> Interest(string s){
  var m=((object[])Json(s)).Cast<Map>().Where(x=>(string)x["symbol"]=="BTCUSDC").ToDictionary(x=>Convert.ToInt64(x["timestamp"]),x=>D(x["sumOpenInterest"]));
  long t=m.Keys.Max();if(m[t]<=0||!m.ContainsKey(t-1800000)||m[t-1800000]<=0)throw new FormatException();
  return Tuple.Create(t,100*(m[t]/m[t-1800000]-1));
 }
 public static double PositionShare(Tuple<long,double> row,long now){
  if(row==null||row.Item1>now||now-row.Item1>600000||row.Item2<0||row.Item2>100)return -1;
  return Math.Round(row.Item2,2,MidpointRounding.AwayFromZero);
 }
 public static Tuple<long,double> Ratio(string s){
  var pair=((object[])Json(s)).Cast<Map>().Where(x=>(string)x["symbol"]=="BTCUSDC").OrderByDescending(x=>Convert.ToInt64(x["timestamp"])).First();
  return CheckedRatio(pair);
 }
 public static Tuple<long,double> CheckedRatio(Map pair){
  double a=D(pair["longAccount"]),b=D(pair["shortAccount"]);
  if(a<0||b<0||a>1||b>1||Math.Abs(a+b-1)>.005)throw new FormatException();
  return Tuple.Create(Convert.ToInt64(pair["timestamp"]),a*100);
 }
 public static double Price(string s){
  var x=(Map)Json(s); if((string)x["symbol"]!="BTCUSDC")throw new FormatException();
  double v=D(x["price"]);if(v<=0)throw new FormatException();return v;
 }
}
public class Flow{
 public long Time;public double Buy,Sell;
 public double Share {get{return Buy+Sell<=0?-1:Math.Round(100*Buy/(Buy+Sell),1,MidpointRounding.AwayFromZero);}}
 public string Lead{get{return Share<0?"체결 대기":Share>50?"매수 우세":Share<50?"매도 우세":"균형";}}
 public static Flow Parse(object[] a,long duration){
  long t=Convert.ToInt64(a[0]); double v=Read.D(a[5]),b=Read.D(a[9]);
  if(t%duration!=0||Convert.ToInt64(a[6])!=t+duration-1||b<0||b>v)throw new FormatException();
  return new Flow{Time=t,Buy=b,Sell=v-b};
 }
 public static Flow[] Decode(string s,long duration){return ((object[])Read.Json(s)).Cast<object[]>().Select(a=>Parse(a,duration)).ToArray();}
 public static Flow Current(Flow[] data,long now,bool minute){
  long t=minute?now/60000*60000:now/300000*300000-300000;
  return data==null?null:data.FirstOrDefault(f=>f.Time==t);
 }
}
public class ViewData{
 public string Trend,Risk,RiseRisk;
 public int Direction,Level,RiseLevel;
 public long End;
 public static string SideText(double n){return (n<0?"순매도 ":n>0?"순매수 ":"균형 ")+Math.Abs(n).ToString("N2");}
 public static ViewData Analyze(Bar[] all,long now,double price,Tuple<long,double> oi,int shortSamples=-1){
  var bars=all.Where(b=>b.T+60000<=now).OrderByDescending(b=>b.T).Take(60).Reverse().ToArray();
  if(bars.Length<60||price<=0)return null;
  for(int i=1;i<60;i++)if(bars[i].T-bars[i-1].T!=60000)return null;
  long end=bars[59].T+60000;if(now-end>=120000)return null;
  var half=bars.Skip(30).ToArray();var recent=bars.Skip(50).ToArray();
  double vol=recent.Sum(b=>b.V),net=recent.Sum(b=>b.Net);
  if(vol<=0||half.Sum(b=>b.V)<=0)return null;
  double change=100*(price/bars[50].O-1),c5=100*(price/bars[55].O-1),c30=100*(price/bars[30].O-1);
  double high=half.Max(b=>b.H),low=half.Min(b=>b.L),peak=recent.Max(b=>b.H);

  int score=(Math.Abs(net/vol)>=.1?Math.Sign(net):0)+(Math.Abs(change)>=.08?Math.Sign(change):0)+(Math.Abs(c30)>=.15?Math.Sign(c30):0)+(price>high?1:price<low?-1:0);
  int dir=score>=2?1:score<=-2?-1:0;
  double draw=100*(price/peak-1);
  bool valid=oi!=null&&now>=oi.Item1&&now-oi.Item1<=600000;
  bool unwind=valid&&oi.Item2<=-.5&&change<0;
  bool heavy=net/vol<-.25;
  int danger=(c5<=-.3?2:0)+(price<low?2:0)+(draw<=-.55?1:0)+(heavy?1:0)+(unwind?1:0);
  int risk=danger>=3||c5<=-.8?2:danger>=1?1:0;
  // Mirror the downside price and volume rules. Only count derivatives evidence once.
  double bounce=100*(price/recent.Min(b=>b.L)-1);
  bool cover=change>0&&((valid&&oi.Item2<=-.5)||shortSamples>=3);
  int up=(c5>=.3-1e-10?2:0)+(price>high?2:0)+(bounce>=.55-1e-10?1:0)+(net/vol>.25?1:0)+(cover?1:0);
  int rise=up>=3||c5>=.8-1e-10?2:up>=1?1:0;
  return new ViewData{End=end,Direction=dir,Level=risk,RiseLevel=rise,
    RiseRisk=rise==2?"위험":rise==1?"경계":"신호 약함",
    Trend=dir>0?"상승 우세":dir<0?"하락 우세":"횡보 예상",
    Risk=risk==2?"위험":risk==1?"경계":"신호 약함"};
 }
}
