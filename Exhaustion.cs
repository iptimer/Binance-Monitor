using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

// Independent C# calculation of the Standard (2 Period) rules from
// %R Trend Exhaustion [upslidedown], v2.3. No intrabar signals.
public sealed class RSignal {
 public int Minutes,Zone,Direction;
 public long End;
 public double Fast,Slow;
 public double[] Recent=new double[9];
 public bool Ready{get{return End>0;}}
 public string Label{get{
  if(!Ready)return "마감 대기";
  if(Direction>0)return "과매도 벗어남";
  if(Direction<0)return "과매수 벗어남";
  if(Zone>0)return "둘 다 과매수";
  if(Zone<0)return "둘 다 과매도";
  if(Fast<=-80&&Slow>=-20||Slow<=-80&&Fast>=-20)return "두 선 반대 극단";
  if(Fast<=-80)return "단기만 과매도";
  if(Slow<=-80)return "장기만 과매도";
  if(Fast>=-20)return "단기만 과매수";
  if(Slow>=-20)return "장기만 과매수";
  if(Fast< -50&&Slow< -50)return "둘 다 -50 아래";
  if(Fast> -50&&Slow> -50)return "둘 다 -50 위";
  if(Fast==-50||Slow==-50)return "중간선 접촉";
  return "두 선 엇갈림";
 }}
 public static string ValueText(double n){
  string s=n.ToString("0.0",Read.Inv);
  foreach(double t in new double[]{-80,-50,-20}){
   if(s==t.ToString("0.0",Read.Inv)&&n!=t)return (n<t?"<":">")+t.ToString("0",Read.Inv);
  }
  return s;
 }
 public string Hint{get{
  if(!Ready)return Minutes+"분봉 · 최근 200개 연속 마감봉 대기";
  string why=Direction>0?"과매도 이탈 · 하락 추세 소진 가능성":
   Direction<0?"과매수 이탈 · 상승 추세 소진 가능성":
   Zone>0?"과매수 구간 · 이탈 전":Zone<0?"과매도 구간 · 이탈 전":Label+" · 두 선 모두 -80 이하면 과매도, -20 이상이면 과매수";
  return "BTCUSDC 선물 "+Minutes+"분봉  "+Read.K(End)+" KST 마감\n"+
    "단기 %R "+Fast.ToString("0.00",Read.Inv)+"   장기 %R "+Slow.ToString("0.00",Read.Inv)+"\n"+why;
 }}
 public static int Region(double fast,double slow){
  return fast>=-20&&slow>=-20?1:fast<=-80&&slow<=-80?-1:0;
 }
 public static int Exit(int oldZone,int zone){
  return oldZone!=0&&oldZone!=zone?-oldZone:0;
 }
 static double Raw(Bar[] bars,int at,int length){
  double low=bars[at].L,high=bars[at].H;
  for(int j=at-1;j>at-length;j--){
   low=Math.Min(low,bars[j].L);high=Math.Max(high,bars[j].H);
  }
  return high>low?100*(bars[at].C-high)/(high-low):double.NaN;
 }
 static double Ema(double last,double value,int period){
  if(double.IsNaN(value))return last;
  return double.IsNaN(last)?value:last+2.0/(period+1)*(value-last);
 }
 public static RSignal Evaluate(Bar[] raw,long now,int minutes){
  var result=new RSignal{Minutes=minutes};
  var a=Structure.Closed(raw,now,minutes,200);
  if(a==null)return result;
  double fast=double.NaN,slow=double.NaN;
  int previous=0,zone=0;
  bool lastValid=false,priorValid=false;
  for(int k=20;k<a.Length;k++){
   double f=Raw(a,k,21),s=k>=111?Raw(a,k,112):double.NaN;
   fast=Ema(fast,f,7);slow=Ema(slow,s,3);
   if(k>=a.Length-result.Recent.Length)result.Recent[k-a.Length+result.Recent.Length]=double.IsNaN(f)?double.NaN:fast;
   priorValid=lastValid;lastValid=!double.IsNaN(f)&&!double.IsNaN(s);
   previous=zone;zone=lastValid?Region(fast,slow):0;
  }
  if(!priorValid||!lastValid)return result;
  result.End=a[a.Length-1].T+minutes*60000L;
  result.Fast=fast;result.Slow=slow;result.Zone=zone;
  result.Direction=Exit(previous,zone);
  return result;
 }
}

// This class reports only closed-bar state. It cannot request audio.
public sealed class RWatch{
 public RSignal Five=new RSignal{Minutes=5},Ten=new RSignal{Minutes=10};
 long lastBucket=-1;
 Bar[] snapshot;
 public void Update(Bar[] raw,long now){
  long bucket=now/300000;
  if(!Object.ReferenceEquals(raw,snapshot)||bucket!=lastBucket){
   Five=RSignal.Evaluate(raw,now,5);Ten=RSignal.Evaluate(raw,now,10);
   snapshot=raw;lastBucket=bucket;
  }
 }
}
