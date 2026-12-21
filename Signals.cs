using System;
using System.Linq;
using System.Collections.Generic;

public class PriceZone{
 public int Count;public double Price;
 public static PriceZone Find(Bar[] a,bool high){
  var best=new PriceZone();int end=a.Length-1;double close=a[end].C,tol=close*.0005;
  double[] edges=a.Select(x=>high?x.H:x.L).ToArray();
  for(int i=end;i>end-36;i--){
   double p=edges[i];int sign=high?1:-1;
   if((p-close)*sign<0||(p-close)*sign>close*.025)continue;
   bool ready=true;int count=0;
   for(int j=end-35;j<=end;j++){
    if(sign*(a[j].C-p)>tol){count=0;ready=false;continue;}
    if(sign*(p-edges[j])>tol){ready=true;continue;}
    if(ready&&Math.Abs(edges[j]-p)<=tol&&sign*(p-a[j].C)>=tol*.3){count++;ready=false;}
   }
   if(count>=2&&(count>best.Count||count==best.Count&&Math.Abs(p-close)<Math.Abs(best.Price-close)))best=new PriceZone{Count=count,Price=p};
  }
  return best;
 }
 public string Show(bool high,double p){
  if(Count<2)return "반복 미확인";
  bool passed=high?p>Price:p<Price;
  return Price.ToString("N1")+" · "+Count+"회 "+(high?"실패":"방어")+(passed?(high?" · 상회":" · 하회"):"");
 }
}
public class Signals{
 public static int[] Periods={10,30,60,180,300};
 public Window[] F=new Window[5],S=new Window[5];
 public string Speed="수집 중",Pair="수집 중",Pressure="수집 중",Flow="수집 중",Zone="자료 대기",Floor="자료 대기",Distance="자료 대기",OI="자료 대기",Meaning="비교 대기",Trend="마감봉 대기",Reason="마감 자료 대기",Anomaly="기준 수집 중",Health,Volatility="기준 수집 중",Spread="대기",Evidence="대기",Comparison="동일 구간 대기",Band="대기",Nwe="대기";
 public int Side,Impact,Alert,PairSide,SpeedSide;public bool Delayed,Wide,Spike;public double Adx,PrevAdx;
 public static string Direction(Window s,Window f){
  if(s==null||f==null)return "수집 중";
  if(f.Dir==0)return s.Dir>0?"현물 주도 상승":s.Dir<0?"현물 주도 하락":"동반 횡보";
  string d=f.Dir>0?"상승":"하락";
  return f.Dir==s.Dir?"동반 "+d:s.Dir==0?"선물 주도 "+d:"선물 단독 "+d+" 주의";
 }
 public static string Response(Window w,out int side){
  var result=Reaction.Assess(w,30,false);side=result.Side;return result.Text;
 }
 public Samples Futures=new Samples(),Cash=new Samples();
 public static double[] Wilder(Bar[] a){
  const int n=14;double tr=0,plus=0,minus=0,adx=0,prev=0;
  for(int i=1;i<a.Length;i++){
   Bar b=a[i],c=a[i-1];double up=b.H-c.H,dn=c.L-b.L;
   if(i>n){tr-=tr/n;plus-=plus/n;minus-=minus/n;}
   tr+=Math.Max(b.H,c.C)-Math.Min(b.L,c.C);plus+=up>dn&&up>0?up:0;minus+=dn>up&&dn>0?dn:0;
   if(i<n)continue;
   double dx=plus+minus>0?100*Math.Abs(plus-minus)/(plus+minus):0;
   prev=adx;adx=i<2*n?adx+dx/n:adx+(dx-adx)/n;
  }
  return new[]{adx,prev,tr>0?100*(plus-minus)/tr:0};
 }
 static double Width(Bar[] a,int end){
  var q=a.Skip(end-19).Take(20);double mean=q.Average(x=>x.C);
  return 4*Math.Sqrt(q.Average(x=>(x.C-mean)*(x.C-mean)))/mean;
 }
 public string RiskSide {get{return Alert==1?"숏 위험":Alert==-1?"롱 위험":"";}}
 public string TrendHint(int frame){
  string head="선물 "+frame+"분 마감봉과 최근 현물·선물 체결 기준\n";
  if(Alert==1)return head+"상승세가 강해 가격 하락을 기대하는 숏 포지션에 불리합니다.";
  if(Alert==-1)return head+"하락세가 강해 가격 반등을 기대하는 롱 포지션에 불리합니다.";
  if(Alert==2)return head+Trend+" · 강한 추세 경고 조건은 충족하지 않았습니다.";
  if(Trend=="추세 약함"||Trend=="방향 불분명")return head+Trend+" · 반전이나 진입 안전을 의미하지 않습니다.";
  return head+Trend+" · 데이터가 충분해질 때까지 판단을 보류합니다.";
 }
 public void Evaluate(Bar[] bars,double h,int frame,bool valid){
  Alert=0;Trend="마감봉 대기";
  if(bars==null)return;
  int n=bars.Length-1;var last=bars[n];var d=Wilder(bars);Adx=d[0];PrevAdx=d[1];
  double slope=100*(Structure.Center(bars,n,h)/Structure.Center(bars,n-3,h)-1);
  double width=Width(bars,n),before=Width(bars,n-3);
  bool expanding=width>before*1.1&&width>0;
  bool volume=last.V>0&&last.V>=bars.Skip(n-20).Take(20).Average(x=>x.V)*1.5;
  int dir=Math.Sign(d[2]);
  bool steep=dir*slope>.03;
  bool seq=dir>0?last.H>bars[n-1].H&&bars[n-1].H>bars[n-2].H:last.L<bars[n-1].L&&bars[n-1].L<bars[n-2].L;
  int agree=0,available=0;
  for(int i=1;i<=3;i++){
   var s=S[i];var f=F[i];int sec=Periods[i];
   if(s==null||f==null||!s.Enough(sec,true)||!f.Enough(sec))continue;
   available++;
   if(s.Dir==dir&&f.Dir==dir&&s.FlowSide==dir&&f.FlowSide==dir)agree++;
  }
  bool rising=Adx>=20&&Adx>PrevAdx;
  int votes=(rising?1:0)+(steep?1:0)+(expanding?1:0)+(seq?1:0)+(agree>0?1:0)+(volume?1:0);
  Reason=frame+"분 ADX "+PrevAdx.ToString("N1")+" → "+Adx.ToString("N1")+" · NWE "+Read.Signed(slope)+"%";
  Band="BB 폭 "+(before>0?(width/before).ToString("N2")+"배":"대기")+" · "+(seq?dir>0?"고점 상승":"저점 하락":"갱신 약함")+" · "+(volume?"거래량 급증":"보통");
  Comparison="가격·수급 동행 "+agree+"/"+available+"구간 · 조건 "+votes+"/6";
  if(!valid||available==0||F[1]==null||S[1]==null||!F[1].Enough(30)||!S[1].Enough(30,true)){Trend=valid?"체결량 확인 중":"체결 자료 대기";Alert=0;return;}
  if(dir!=0&&Adx>=25&&steep&&votes>=4&&(rising||Adx>=35)&&(seq||agree>0)){
   Alert=dir;Trend=dir<0?"강한 하락":"강한 상승";
  }else if(rising||votes>=3){Alert=2;Trend=steep?(dir>0?"상승 신호 우세":"하락 신호 우세"):"방향 확인 중";}
  else Trend=Adx>=25?"방향 불분명":"추세 약함";
 }
 public void Interest(PositionChange p,Bar[] hist,long now){
  if(p==null||double.IsNaN(p.Delta)||now<p.End||now-p.End>600000||hist==null)return;
  OI=Read.Signed(p.Delta)+"% · "+Read.K(p.End);
  var a=hist.FirstOrDefault(b=>b.T==p.End-300000);
  var b0=hist.FirstOrDefault(b=>b.T==p.End-600000);
  if(a==null||b0==null)return;
  double change=100*(a.C/b0.C-1);
  if(Math.Abs(change)<.02||Math.Abs(p.Delta)<.01||a.V<=0)Meaning="변화 미미";
  else if(a.Net*change<=0)Meaning="가격·수급 엇갈림";
  else Meaning=p.Delta>0?(change>0?"상승 · 미결제 증가":"하락 · 미결제 증가"):(change>0?"숏 정리 가능성":"롱 정리 가능성");
  Meaning="가격 "+Read.Signed(change)+"% · "+Meaning;
 }
 public void Movement(Window current,Window previous){
  if(current==null||!current.Enough(30)){Flow=current==null?"30초 수집 중":"거래량 부족";return;}
  Side=current.Share>50?1:current.Share<50?-1:0;
  double delta=previous!=null&&previous.Enough(30)?current.Share-previous.Share:0;
  Flow=(Side>0?"매수 ":Side<0?"매도 ":"균형 ")+Math.Max(current.Share,100-current.Share).ToString("N1")+"%"+(Math.Abs(delta)<1||Side==0?"":delta*Side>0?" ↑":" ↓");
  Speed="전환 미확인";
  if(F[0]==null||F[2]==null||!F[0].Enough(10)||!F[2].Enough(60)){Speed="10초·1분 대기";return;}
  double old=F[2].Share,recent=F[0].Share;
  if(old-recent>=15&&recent<=40&&current.Share<old){SpeedSide=-1;Speed=old>=50?"매수 급감 · 매도 전환":"매도세 강화";}
  if(recent-old>=15&&recent>=60&&current.Share>old){SpeedSide=1;Speed=old<=50?"매도 급감 · 매수 전환":"매수세 강화";}
 }
 public void Abnormal(Bar[] mins,long now,double spread){
  Wide=spread>=2.5;
  Spread=spread<0?"수신 지연":spread==0?"기준 수집 중":spread.ToString("N1")+"배"+(Wide?" · 간격 확대":"");
  if(mins==null||F[2]==null)return;
  long end=(now/1000-60)/60*60000;
  var baseline=mins.Where(b=>b.T>=end-30*60000&&b.T<end).ToArray();
  if(baseline.Length!=30)return;
  for(int i=0;i<30;i++)if(baseline[i].T!=end-1800000+i*60000)return;
  var f=F[2];double bAvg=baseline.Average(b=>b.B),sAvg=baseline.Average(b=>b.V-b.B),range=baseline.Average(b=>(b.H-b.L)/b.O);
  if(bAvg<=0||sAvg<=0||range<=0||f.Open<=0)return;
  double buy=f.Buy/bAvg,sell=f.Sell/sAvg,vol=(f.High-f.Low)/f.Open/range;
  Spike=buy>=2.5||sell>=2.5||vol>=2.5;
  Anomaly="매수 "+buy.ToString("N1")+"배   매도 "+sell.ToString("N1")+"배";
  Volatility=vol.ToString("N1")+"배"+(vol>=2.5?" · 변동 확대":"");
 }
 public static Signals Build(Streams data,long now){
  var x=new Signals();
  x.Futures=data.Wall.Future.Snapshot(now);x.Cash=data.Wall.Spot.Snapshot(now);
  x.F=x.Futures.Rows;x.S=x.Cash.Rows;
  x.Delayed=!x.Futures.Fresh||!x.Cash.Fresh;
  x.Evaluate(Structure.Closed(data.History.Value,now,5),8,5,!x.Delayed&&x.F[1]!=null&&x.S[1]!=null);
  return x;
 }
}
