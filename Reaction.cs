using System;
using System.Linq;
using System.Collections.Generic;

// One immutable-by-convention frame per market. No candle or ticker enters these windows.
public class Samples {
 public Window[] Rows=new Window[5];
 public Window[] Before=new Window[5];
 public Window Prior;
 public int Seconds;
 public bool Fresh;
 public long End;
 public string Status="연결 대기";
 public double Last,LiveHigh,LiveLow; public long LastTime,LastId;
}
public partial class Tape {
 public Samples Snapshot(long now) {
  lock(ring) {
   var r=new Samples{Status=Status(now)};
   if(!Fresh(now))return r;
   // Exclude the in-progress exchange second and allow one second for transport.
   int lag=1;
   r.End=(now/1000-lag)*1000;
   r.Seconds=(int)Math.Min(300,Math.Max(0,(r.End-first)/1000));
   r.Fresh=true;
   r.Last=ring[(last/1000)%ring.Length].C;
   r.LastId=seq;r.LastTime=last;r.LiveLow=r.LiveHigh=r.Last;
   for(long sec=last/300000*300;sec<=last/1000;sec++){
    var c=ring[sec%ring.Length];if(c==null||c.Sec!=sec)continue;
    r.LiveLow=Math.Min(r.LiveLow,c.L);r.LiveHigh=Math.Max(r.LiveHigh,c.H);
   }
   for(int i=0;i<5;i++)r.Rows[i]=Get(now,Signals.Periods[i],lag,true);
   for(int i=1;i<5;i++)r.Before[i]=Get(now,Signals.Periods[i],Signals.Periods[i]+lag);
   r.Prior=r.Before[1];
   return r;
  }
 }
}
public sealed class Reaction {
 public string Text,Note;
 public int Side;
 public bool Watch;
 public static string ThinMove(Window w,Window before,int sec,bool spot){
  if(before==null||w==null||!w.Enough(sec,spot)||!before.Enough(sec,spot))return null;
  if(Math.Abs(w.Change)<Math.Max(.04,2*Math.Abs(before.Change)))return null;
  bool up=w.Change>0;
  double prior=up?before.Buy:before.Sell,current=up?w.Buy:w.Sell;
  if(prior<=0||current<=0||current>prior*.7)return null;
  return "직전 구간 대비 "+(up?"매수량 ":"매도량 ")+(100*current/prior).ToString("0")+"%로 "+(up?"큰 상승 · 저항 약화 가능성":"큰 하락 · 지지 약화 가능성");
 }
 public static Reaction Assess(Window w,int sec,bool spot) {
  var r=new Reaction();
  if(w==null){r.Text="수집 중";r.Note="구간 전체가 채워지면 비교합니다.";return r;}
  if(!w.Enough(sec,spot)){
   r.Text="거래량 부족";r.Note="최소 "+(sec*(spot?.002:.02)).ToString("0.###")+" BTC · 체결 발생 "+Math.Min(4,sec/3)+"초 이상 필요";return r;
  }
  int flow=w.FlowSide,dir=w.Dir;
  if(flow==0){
   r.Text="압력 혼재";
   r.Note="매수와 매도 모두 55% 미만입니다.";return r;
  }
  bool buy=flow>0;
  r.Watch=dir!=flow;
  r.Side=dir==0?-flow:dir;
  if(dir==0){
   r.Text=buy?"매수 물량 흡수?":"매도 물량 흡수?";
   r.Note=buy?"횡보 · 매도 측이 매수 물량을 받아냈을 가능성":"횡보 · 매수 측이 매도 물량을 받아냈을 가능성";
  }else if(dir==flow){
   r.Text=buy?"매수 압력 유효":"매도 압력 유효";
   r.Note=buy?"매수 우세와 가격 상승이 함께 나타납니다.":"매도 우세와 가격 하락이 함께 나타납니다.";
  }else{
   r.Text=buy?"매도 측 강세?":"매수 측 강세?";
   r.Note=buy?"매수 우세에도 하락 · 매도 측이 상대적으로 강할 가능성":"매도 우세에도 상승 · 매수 측이 상대적으로 강할 가능성";
  }
  return r;
 }
}

// Closed futures bars only. Both bands use past and current closes, never future bars.
public class BandReview {
 public string Location="마감봉 대기", Detail="연속 100봉 필요";
 public int Direction;
 public long End;
 public double Level;
 public bool Returned,Confirmed;
 struct Envelope {
  public double Top,Bottom;
  public Envelope(double mid,double width){Top=mid+width;Bottom=mid-width;}
  public bool Inside(double p){return p>Bottom&&p<Top;}
  public bool Touch(Bar b,int side){return side>0?b.L<=Bottom:b.H>=Top;}
 }
 static Envelope Bounds(Bar[] bars,int n,double h,bool nwe){
  if(nwe){
   double mae=0;
   for(int i=n-39;i<=n;i++)mae+=Math.Abs(bars[i].C-Structure.Center(bars,i,h));
   return new Envelope(Structure.Center(bars,n,h),3*mae/40);
  }
  var x=bars.Skip(n-19).Take(20);
  double avg=x.Average(b=>b.C);
  return new Envelope(avg,2*Math.Sqrt(x.Average(b=>(b.C-avg)*(b.C-avg))));
 }
 public static BandReview Inspect(Bar[] bars,long now,int minutes,double h){
  var a=Structure.Closed(bars,now,minutes);
  var result=new BandReview();if(a==null)return result;
  int n=a.Length-1;
  result.End=a[n].T+minutes*60000L;
  var recent=a.Skip(n-2).ToArray();
  bool volume=recent.All(b=>b.V>=minutes*60*.02);
  int cvd=recent.All(b=>b.Net<0)?-1:recent.All(b=>b.Net>0)?1:0;
  string delta=volume?(cvd<0?"CVD ↓":cvd>0?"CVD ↑":"CVD 혼조"):"거래량 부족";
  result.Detail=delta;
  var nw=new Envelope[3];var bb=new Envelope[3];
  for(int k=0;k<3;k++){nw[k]=Bounds(a,n-2+k,h,true);bb[k]=Bounds(a,n-2+k,h,false);}
  for(int k=2;k>=0;k--){
   var b=recent[k];
   bool low=nw[k].Touch(b,1)||bb[k].Touch(b,1),high=nw[k].Touch(b,-1)||bb[k].Touch(b,-1);
   if(!low&&!high)continue;
   if(low&&high){result.Location="양쪽 접촉";return result;}
   int d=low?1:-1;
   bool touchN=nw[k].Touch(b,d),touchB=bb[k].Touch(b,d);
   string name=touchN&&touchB?"둘 다":touchN?"NWE":"BB";
   result.Level=low?b.L:b.H;
   result.Returned=(!touchN||nw[2].Inside(a[n].C))&&(!touchB||bb[2].Inside(a[n].C));
   result.Location=name+(low?" 하단":" 상단")+(result.Returned?" 복귀":" 접촉");
   bool rising=low?recent[2].L>recent[1].L&&recent[1].L>=recent[0].L:
                   recent[2].H<recent[1].H&&recent[1].H<=recent[0].H;
   double[] qty=recent.Select(v=>low?v.V-v.B:v.B).ToArray();
   bool stronger=qty[2]>qty[1]&&qty[1]>qty[0];
   result.Confirmed=volume&&cvd==-d&&rising&&stronger&&result.Returned;
   if(result.Confirmed)result.Direction=d;
   result.Detail=delta+" · "+(result.Confirmed?(low?"반등 후보":"반락 후보"):rising?(low?"저점 상승":"고점 하락"):"추가 확인");
   return result;
  }
  result.Location="접촉 없음";
  return result;
 }
}
