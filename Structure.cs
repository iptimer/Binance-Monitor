using System;
using System.Linq;
using System.Collections.Generic;
public sealed class Structure{
 public string Summary,Central,BB,Peaks,Lows,Tests,Delta,Supply,Candles,Warning,Interest,Recovery,Resistance,Side;
 public int Bias; public bool Absorb,Following,Compression,Support,Lower,Upper,Slowing;
 public long End;public int Reject,LowTrend,HighTrend;
 public double Nwe,Basis,LastClose;
 public int LineSide{get{return Nwe<=0||LastClose<=0||Math.Abs(LastClose-Nwe)<=Nwe*1e-12?0:LastClose>Nwe?1:-1;}}
 public string LineRead{
  get{
   if(Nwe<=0||LastClose<=0)return "마감봉 대기";
   if(LineSide==0)return "중앙선과 일치";
   if(LineSide>0&&Defend>=2)return "중앙선 위 · 지지 "+Defend+"회";
   if(LineSide<0&&Reject>=2)return "중앙선 아래 · 저항 "+Reject+"회";
   if(LineSide>0&&Support)return "중앙선 돌파 후 지지";
   if(LineSide<0&&DownRetest)return "중앙선 이탈 후 저항";
   double distance=Math.Abs(LastClose/Nwe-1)*100;
   string gap=distance<.01?"0.01% 미만":distance.ToString("0.00",Read.Inv)+"%";
   return "중앙선보다 "+gap+(LineSide>0?" 위":" 아래");
  }
 }
 public string LineHint(int frame){
  return Read.K(End)+" 마감 · 선물 "+frame+"분봉 종가 "+LastClose.ToString("N2",Read.Inv)+
    "\nNWE 중앙선 "+Nwe.ToString("N2",Read.Inv)+" · 최근 12봉에서 연속 접촉은 한 번만 계산합니다."+
    "\n중앙선 위에서 하락이 멈추면 지지, 아래에서 상승이 막히면 저항으로 봅니다."+
    "\n세부 분석  ·  "+Summary;
 }
 public static Bar[] Decode(string text){return ((object[])Read.Json(text)).Cast<object[]>().Select(x=>new Bar(x,300000)).OrderBy(x=>x.T).ToArray();}
 public static Bar[] Closed(Bar[] a,long now,int min,int count=100){
  if(a==null||(min!=5&&min!=10))return null;
  long step=min*60000L,end=now/step*step;
  var input=a.Where(x=>x.T<end).ToArray();
  if(input.Length<min/5*count)return null;
  var data=input.Skip(input.Length-min/5*count).ToArray();
  for(int i=0;i<data.Length;i++)if(data[i].T!=end-(data.Length-i)*300000L)return null;
  if(min==5)return data;
  var list=new List<Bar>();
  for(int i=0;i<data.Length;i+=2){
   var b=data[i];var c=data[i+1];
   list.Add(new Bar(new object[]{b.T,b.O,Math.Max(b.H,c.H),Math.Min(b.L,c.L),c.C,b.V+c.V,b.T+599999,0,0,b.B+c.B},600000));
  }
  return list.ToArray();
 }
 public static double Center(Bar[] a,int i,double h){
  double den=0,num=0;
  for(int j=0;j<=i;j++){double w=Math.Exp(-.5*j*j/(h*h));den+=w;num+=w*a[i-j].C;}
  return num/den;
 }
 static int Compare(double a,double b,double t){return a>b+t?1:a<b-t?-1:0;}
 static string Trend(int n){return n==1?"상승":n==-1?"하락":n==0?"유지":"혼조";}
 static int Seq(double[] x,double tol){
  int a=Compare(x[1],x[0],tol),b=Compare(x[2],x[1],tol);
  return a==b?a:2;
 }
 static string Path(double[] a,int d){return string.Join(" › ",a.Select(x=>x.ToString("N1")))+"  "+Trend(d);}
 public int Defend,UpperWicks,LowerWicks;
 public bool SellAbsorb,DownCompression,DownRetest,UpFollowing,UpSlowing;
 public string SupportTests,Floor;
 // A positive sign examines support from above. A negative sign examines resistance from below.
 class Contacts{
  public int Count,Wicks;
  public bool Retest;
  public Contacts(Bar[] a,double[] mid,int sign){
   bool ready=true;int crossed=-1;
   for(int i=a.Length-12;i<a.Length;i++){
    Bar b=a[i];double m=mid[i],t=m*.0003;
    double close=sign*(b.C-m),prior=sign*(a[i-1].C-mid[i-1]);
    if(close< -m*1e-12){Count=0;ready=true;crossed=-1;Retest=false;continue;}
    if(close<=m*1e-12)continue;
    double edge=sign>0?b.L-m:m-b.H;
    if(close>t&&crossed<0&&(prior<=m*1e-12||sign*(a[i-2].C-mid[i-2])<=m*1e-12))crossed=i;
    if(crossed>=0&&i>crossed&&edge<=t&&edge>=-2*t)Retest=true;
    if(edge>t){ready=true;continue;}
    double wick=sign>0?Math.Min(b.O,b.C)-b.L:b.H-Math.Max(b.O,b.C);
    if(sign*(b.O-m)>=0&&wick>0&&wick>=.35*(b.H-b.L))Wicks++;
    if(ready&&prior>m*1e-12){Count++;ready=false;}
   }
  }
 }
 static bool Nearby(WallState w,double m,long now){
  return w!=null&&w.Price>0&&Math.Abs(w.Price/m-1)<=.001&&now-w.Time<=3000&&w.Time<=now+2000;
 }
 public static Structure Get(Bar[] raw,long now,int min,double h,Tuple<long,double> oi,WallState wall,WallState bid=null){
  var a=Closed(raw,now,min);if(a==null||h<1||h>12)return null;
  var z=new Structure();int n=a.Length-1;var last=a[n];z.End=last.T+min*60000L;
  var mid=new double[a.Length];for(int i=n-14;i<=n;i++)mid[i]=Center(a,i,h);
  double m=mid[n],price=last.C,tol=price*.0003,bb=a.Skip(n-19).Average(x=>x.C);
  z.Nwe=m;z.Basis=bb;z.LastClose=price;
  double slope=(m/mid[n-3]-1)*100,prior=(mid[n-3]/mid[n-6]-1)*100;
  z.Slowing=prior<-.03&&slope<0&&slope>prior+.02;
  z.UpSlowing=prior>.03&&slope>0&&slope<prior-.02;
  z.Central=m.ToString("N2")+"  "+(slope<-.03?"우하향":slope>.03?"우상향":"수평")+(z.Slowing?" · 하락 둔화":z.UpSlowing?" · 상승 둔화":"");
  z.Side=price>m?"종가 위":"종가 아래";if(price==m)z.Side="일치";
  double[] hi=new double[3],lo=new double[3];
  for(int j=0;j<3;j++){
   var chunk=a.Skip(n-8+3*j).Take(3);
   hi[j]=chunk.Max(x=>x.H);lo[j]=chunk.Min(x=>x.L);
  }
  z.LowTrend=Seq(lo,tol);z.HighTrend=Seq(hi,tol);
  z.Lows=Path(lo,z.LowTrend);z.Peaks=Path(hi,z.HighTrend);
  z.Lower=z.LowTrend==-1&&z.HighTrend==-1;
  z.Upper=z.LowTrend==1&&z.HighTrend==1;
  var below=new Contacts(a,mid,-1);var above=new Contacts(a,mid,1);
  z.Reject=below.Count;z.Defend=above.Count;z.UpperWicks=below.Wicks;z.LowerWicks=above.Wicks;
  bool resist=z.Reject>=2&&price<m,defend=z.Defend>=2&&price>m;
  z.Support=above.Retest&&price>m;z.DownRetest=below.Retest&&price<m;
  z.Tests=z.Reject+"회 저항  ·  윗꼬리 "+below.Wicks+"개";
  z.SupportTests=z.Defend+"회 지지  ·  아랫꼬리 "+above.Wicks+"개";
  bool far=true;
  for(int i=n-2;i<=n;i++){
   double basis=a.Skip(i-19).Take(20).Average(x=>x.C);
   if(bb>m?a[i].H>=basis-tol:a[i].L<=basis+tol)far=false;
  }
  z.BB=bb.ToString("N2")+(bb>m?" · NWE 위":bb<m?" · NWE 아래":" · 일치")+(far?" · 3봉 미접근":"");
  var r=a.Skip(n-2);double vol=r.Sum(x=>x.V),net=r.Sum(x=>x.Net),prev=a.Skip(n-5).Take(3).Sum(x=>x.V);
  double move=100*(price/a[n-2].O-1),avg=a.Skip(n-20).Take(20).Average(x=>x.V);
  bool small=last.H>last.L&&Math.Abs(price-last.O)<=.25*(last.H-last.L);
  bool burst=avg>0&&last.V>=avg*1.5&&small;
  bool risingVol=prev>0&&vol>prev*1.2;
  z.Delta=vol<=0?"거래 없음":Read.Signed(net)+" BTC  ·  가격 "+Read.Signed(move)+"%";
  bool stalled=vol>0&&net/vol>=.1&&move<=.05;
  bool held=vol>0&&net/vol<=-.1&&move>=-.05;
  bool askNear=Nearby(wall,m,now),bidNear=Nearby(bid,m,now);
  z.Absorb=stalled&&(below.Wicks>=2||burst&&price>last.O||resist||askNear&&wall.Refills>=2);
  z.SellAbsorb=held&&(above.Wicks>=2||burst&&price<last.O||defend||bidNear&&bid.Refills>=2);
  z.Supply=(vol<=0?"거래 없음":(net<0?"매도 ":"매수 ")+(50*(1+Math.Abs(net)/vol)).ToString("N1")+"%")+
    (z.Absorb?" · 상단 매수 물량 흡수?":z.SellAbsorb?" · 하단 매도 물량 흡수?":stalled?" · 상승 제한":held?" · 하락 제한":"");
  z.Candles=(avg>0?(last.V/avg).ToString("N2")+"배":"비교 불가")+(burst?(price>last.O?" · 짧은 양봉":price<last.O?" · 짧은 음봉":" · 도지"):"")+(risingVol?" · 3봉 거래량 증가":"");
  bool ok=oi!=null&&now>=oi.Item1&&now-oi.Item1<=600000;
  z.Interest=ok?Read.Signed(oi.Item2)+"%   "+Read.K(oi.Item1):"확인 불가";
  bool pressure=risingVol||ok&&oi.Item2>0;
  z.Compression=resist&&z.LowTrend==1&&(pressure||z.Slowing||askNear&&wall.Faded);
  z.DownCompression=defend&&z.HighTrend==-1&&(pressure||z.UpSlowing||bidNear&&bid.Faded);
  z.Following=price<=a[n-3].C&&mid[n-3]>a[n-3].C&&m<mid[n-3]&&Math.Abs(m-price)<.6*(mid[n-3]-a[n-3].C);
  z.UpFollowing=price>=a[n-3].C&&mid[n-3]<a[n-3].C&&m>mid[n-3]&&Math.Abs(m-price)<.6*(a[n-3].C-mid[n-3]);
  int pivot=-1,trough=-1;
  for(int i=n-2;i>=n-12;i--){
   if(pivot<0&&a[i].H>a[i-1].H&&a[i].H>=a[i+1].H)pivot=i;
   if(trough<0&&a[i].L<a[i-1].L&&a[i].L<=a[i+1].L)trough=i;
  }
  bool crossed=pivot>=0&&price>a[pivot].H,broken=trough>=0&&price<a[trough].L;
  z.Resistance=pivot<0?"미확인":a[pivot].H.ToString("N2")+(crossed?" · 종가 돌파":" · 미돌파");
  z.Floor=trough<0?"미확인":a[trough].L.ToString("N2")+(broken?" · 종가 이탈":" · 미이탈");
  z.Recovery=z.Following?"중앙선 하락으로 간격 축소":z.UpFollowing?"중앙선 상승으로 간격 축소":z.Support?"상향 돌파 후 지지":z.DownRetest?"하향 이탈 후 저항":z.Side;
  if(z.Compression)z.Warning="저점 상승 · 상방 돌파 경계";
  else if(z.DownCompression)z.Warning="고점 하락 · 하방 이탈 경계";
  else if(resist)z.Warning="저항 반복 · 저점 "+Trend(z.LowTrend);
  else if(defend)z.Warning="지지 반복 · 고점 "+Trend(z.HighTrend);
  else if(z.Support)z.Warning=crossed?"상향 돌파 후 지지 · 반등 고점 돌파":"상향 돌파 후 지지";
  else if(z.DownRetest)z.Warning=broken?"하향 이탈 후 저항 · 직전 저점 이탈":"하향 이탈 후 저항";
  else z.Warning=z.Lower?"고점·저점 하락":z.Upper?"고점·저점 상승":"방향 혼재";
  z.Summary=z.Warning;
  if(!z.Compression&&!z.DownCompression){
   if(z.Absorb)z.Summary=resist?"반복 저항 · 매수 물량 흡수?":"상단 매수 물량 흡수?";
   else if(z.SellAbsorb)z.Summary=defend?"반복 지지 · 매도 물량 흡수?":"하단 매도 물량 흡수?";
   else if(!defend&&!resist&&z.Following)z.Summary="중앙선 하락 접근";
   else if(!defend&&!resist&&z.UpFollowing)z.Summary="중앙선 상승 접근";
   else if(!defend&&!resist&&!z.Support&&!z.DownRetest){
    if(price>m&&bidNear&&bid.Refills>=2)z.Summary="매수벽 반복 재보충";
    if(price<m&&askNear&&wall.Refills>=2)z.Summary="매도벽 반복 재보충";
   }
  }
  z.Bias=z.Compression||z.DownCompression||z.Absorb||z.SellAbsorb||z.UpFollowing||z.Following?2:defend||z.Support?1:resist||z.DownRetest?-1:z.Lower?-1:z.Upper?1:0;
  return z;
 }
}
