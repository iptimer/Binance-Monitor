using System;
using System.IO;
using System.Globalization;
using System.Linq;

// Prices use the monitor's 0.1 USDC display grid. No order submission.
public sealed class Assumptions {
 public decimal Quantity=.01m,FeeIn=.05m,FeeOut=.05m;
 public int Minutes=15;
 public string Device="";
 static string PathName{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BTC_Market_Monitor","simulation.txt");}}
 public bool Valid{get{return Quantity>=.001m&&Quantity<=1000m&&FeeIn>=0&&FeeIn<=1&&FeeOut>=0&&FeeOut<=1&&Minutes>=1&&Minutes<=60;}}
 public bool Save(){
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(PathName));
   File.WriteAllLines(PathName,new[]{Quantity.ToString(Read.Inv),FeeIn.ToString(Read.Inv),FeeOut.ToString(Read.Inv),Minutes.ToString(),Device});
   return true;
  }catch(Exception){return false;}
 }
 public static Assumptions Load(){
  try{
   var a=File.ReadAllLines(PathName);
   var c=new Assumptions{Quantity=decimal.Parse(a[0],Read.Inv),FeeIn=decimal.Parse(a[1],Read.Inv),FeeOut=decimal.Parse(a[2],Read.Inv),Minutes=int.Parse(a[3]),Device=a[4]};
   if(c.Valid)return c;
  }catch(Exception){}
  return new Assumptions();
 }
 public decimal Net(int d,decimal entry,decimal exit){
  return Quantity*(d*(exit-entry)-(entry*FeeIn+exit*FeeOut)/100m);
 }
}
public sealed class Projection {
 public int Side,Frame;
 public decimal Entry,Target,Stop,Profit,Loss;
 public long Started,Until;
 public string Status="자료 대기",Reason="실시간 체결 확인 중";
 public bool Ready,Running,Finished;
 public decimal Ratio{get{return Loss<0?Profit/(-Loss):0;}}
 public string Name{get{return Side>0?"롱":"숏";}}
 public string Hold(long now,Assumptions c){
  if(Finished)return "종료";
  if(!Running)return "최대 "+c.Minutes+"분";
  var t=TimeSpan.FromSeconds(Math.Ceiling(Math.Max(0,Until-now)/1000.0));
  return "남은 "+((int)t.TotalMinutes).ToString("00")+":"+t.Seconds.ToString("00");
 }
 public string Hint(Assumptions c){
  return Name+" 모의 시나리오 · "+Status+"\n"+Reason+
   (Entry>0?"\n"+Frame+"분 구간 · 비용 반영 손익비 "+Ratio.ToString("0.00",Read.Inv)+"배":"")+
   (Started>0?"\n시작 "+Read.K(Started)+" · 시간 종료 "+Read.K(Until)+" KST":"")+
   "\n가정 수량 "+c.Quantity+" BTC · 진입 "+c.FeeIn+"% / 청산 "+c.FeeOut+"%"+
   "\n목표·손절가에 체결된다는 가정입니다. 실제 체결 차이와 펀딩은 제외합니다.";
 }
}
// Process every accepted aggregate trade between screen refreshes in arrival order.
public sealed class ExitWatch {
 public int Side,Hit;
 public long Until;
 public double Target,Stop,Last;
 public bool Gap;
 public void Observe(long t,double p){
  if(Hit!=0||Gap)return;
  Last=p;
  if(t>=Until)Hit=2;
  else if(Side*(p-Stop)<=0)Hit=-1;
  else if(Side*(p-Target)>=0)Hit=1;
 }
}
public partial class Tape {
 ExitWatch tracker;
 public bool Arm(long id,Projection p){
  lock(ring){
   if(seq!=id||id==0)return false;
   tracker=new ExitWatch{Side=p.Side,Target=(double)p.Target,Stop=(double)p.Stop,Until=p.Until};
   return true;
  }
 }
 public int Result(long now){
  lock(ring){
   if(tracker==null)return -2;
   if(tracker.Hit!=0)return tracker.Hit;
   if(tracker.Gap||!Fresh(now))return -2;
   return now>=tracker.Until?2:0;
  }
 }
 public void Disarm(){lock(ring)tracker=null;}
}
public sealed class Simulator {
 public Assumptions Cost;
 public Projection Long=new Projection{Side=1},Short=new Projection{Side=-1};
 Projection running,ended;
 long endedAt,lastUpdate,stableSince,quietUntil,first;
 int pending;
 string identity;
 public Simulator(Assumptions cost){Cost=cost;}
 static decimal Round(decimal price){return Math.Round(price,1,MidpointRounding.AwayFromZero);}
 static bool Valid(ZoneEvent z){return z!=null&&z.Width>0&&z.Edge>0;}
 static ZoneEvent Boundary(LiveGuide g,int d){return d>0?g.Support:g.Resistance;}
 static bool Bounced(ZoneEvent z,int d,long now){
  return Valid(z)&&z.Witnessed&&z.Role==-d&&z.Direction==d&&(z.Rank==6||z.Rank==10)&&z.Rejected>0&&z.Rejected<=now&&now-z.Rejected<=90000;
 }
 public static Projection Levels(int d,int frame,ZoneEvent z,decimal entry,decimal ceiling,Assumptions c){
  decimal w=(decimal)z.Width;
  decimal stop=Round((decimal)z.Edge-d*1.10m*w);
  decimal risk=d*(entry-stop);
  decimal room=2.5m*risk;
  if(ceiling>0)room=Math.Min(room,d*(ceiling-entry)-.05m*w);
  decimal target=Round(entry+d*room);
  var p=new Projection{Side=d,Frame=frame};
  if(stop<=0||target<=0||risk<=0||d*(target-entry)<=0){p.Status="보류";p.Reason="목표까지 공간 부족";return p;}
  p.Entry=entry;p.Target=target;p.Stop=stop;p.Profit=c.Net(d,entry,target);p.Loss=c.Net(d,entry,stop);
  return p;
 }
 static Projection Hold(Projection p,string why,string state="대기"){p.Status=state;p.Reason=why;return p;}
 public static Projection Evaluate(int d,long now,Signals s,ViewData spot,LiveGuide a,LiveGuide b,RWatch r,Assumptions c,int urgent){
  var t=s.Futures;
  var p=new Projection{Side=d};
  if(!t.Fresh||t.Last<=0||t.LastTime>now+1500||now-t.LastTime>4000||now-t.End>3000||t.End>now)
   return Hold(p,"선물 체결 확인 중");
  if(a.Fast==null||b.Fast==null||!r.Five.Ready||!r.Ten.Ready||r.Five.End!=now/300000*300000||r.Ten.End!=now/600000*600000)
   return Hold(p,"5분·10분 자료 대기");
  ZoneEvent z=null;int frame=0;decimal cap=0;
  double price=t.Last;
  foreach(var g in new[]{a,b}){
   var e=Boundary(g,d);var o=Boundary(g,-d);
   if(Valid(o)&&o.Role==d){
    decimal level=(decimal)o.Edge;
    if(cap==0||d*(level-cap)<0)cap=level;
   }
   if(!Valid(e)||e.Role!=-d||d*(price-e.Edge)<-e.Width)continue;
   if(z==null||Bounced(e,d,now)&&!Bounced(z,d,now)||
      Bounced(e,d,now)==Bounced(z,d,now)&&Math.Abs(price-e.Edge)<Math.Abs(price-z.Edge)){z=e;frame=g.Minutes;}
  }
  if(z==null)return Hold(p,d>0?"유효 지지선 없음":"유효 저항선 없음");
  bool reaction=Bounced(z,d,now);
  double dist=d*(price-z.Edge)/z.Width;
  bool near=reaction&&dist>=.18-1e-8&&dist<=.65;
  decimal entry=near?Round((decimal)price):Round((decimal)z.Edge+d*.18m*(decimal)z.Width);
  p=Levels(d,frame,z,entry,cap,c);
  if(p.Entry==0)return p;
  if(urgent!=0)return Hold(p,"급변 중 · 관망","보류");
  if(s.Delayed||spot==null||!s.Cash.Fresh||s.F[1]==null||s.S[1]==null||s.F[2]==null||!s.F[1].Enough(30)||!s.S[1].Enough(30,true)||!s.F[2].Enough(60))
   return Hold(p,"현물·선물 수급 확인 중");
  if(s.Alert==-d||spot.Direction==-d||(d>0?spot.Level:spot.RiseLevel)>=2)
   return Hold(p,"반대 추세 또는 급변 위험","보류");
  if(p.Profit<=0||p.Ratio<1.3m)return Hold(p,"비용 반영 손익비 부족","보류");
  if(!reaction)return Hold(p,frame+(d>0?"분 지지 후 반등 대기":"분 저항 후 하락 대기"));
  if(!near)return Hold(p,dist>.65?"가격 멀어짐 · 추격 보류":"반응 확인 중","보류");
  if(a.Fast.Sign!=d||b.Fast.Sign==-d||r.Five.Direction==-d||r.Ten.Direction==-d)
   return Hold(p,"단기 지표 방향 확인 중");
  var w=s.F[1];var m=s.F[2];
  if(w.Dir!=d||(w.FlowSide!=d&&!(w.FlowSide==-d&&m.Dir==d))||m.Dir==-d||s.S[1].Dir==-d)
   return Hold(p,"체결과 가격 확인 중");
  p.Ready=true;p.Status="확인 중";p.Reason=frame+(d>0?"분 지지 반등":"분 저항 반락")+(w.FlowSide==d?" · 체결 동행":" · 흡수 추정");
  return p;
 }
 public void Reset(Tape feed){
  feed.Disarm();running=ended=null;pending=0;first=0;lastUpdate=0;quietUntil=0;
  Long=new Projection{Side=1};Short=new Projection{Side=-1};
 }
 public void Update(long now,Signals s,ViewData v,LiveGuide a,LiveGuide b,RWatch r,int urgent,Tape feed){
  if(first==0||now-lastUpdate>2000||now<lastUpdate||!s.Futures.Fresh){first=now;pending=0;}
  lastUpdate=now;
  if(running!=null){
   int hit=feed.Result(now);
   if(hit==0)return;
   running.Finished=true;running.Running=false;
   running.Status=hit==1?"목표 도달":hit==-1?"손절 도달":hit==2?"시간 종료":"추적 중단";
   running.Reason=hit==-2?"체결 공백 · 결과 미확인":"모의 종료 · "+Read.K(now)+" KST";
   ended=running;running=null;endedAt=now;quietUntil=now+90000;feed.Disarm();
  }
  if(ended!=null&&now-endedAt<15000)return;
  ended=null;
  Long=Evaluate(1,now,s,v,a,b,r,Cost,urgent);
  Short=Evaluate(-1,now,s,v,a,b,r,Cost,urgent);
  var q=Long.Ready?Long:Short.Ready?Short:null;
  if(q==null){pending=0;return;}
  if(Long.Ready&&Short.Ready){Hold(Long,"양방향 충돌","보류");Hold(Short,"양방향 충돌","보류");pending=0;return;}
  if(now-first<30000||now<quietUntil){pending=0;Hold(q,now<quietUntil?"재진입 대기":"실시간 확인 중");return;}
  string key=q.Frame+"."+q.Stop.ToString(Read.Inv);
  if(pending!=q.Side||identity!=key){pending=q.Side;identity=key;stableSince=now;}
  if(now-stableSince<3000)return;
  q.Until=now+60000L*Cost.Minutes;
  if(!feed.Arm(s.Futures.LastId,q))return;
  running=q;pending=0;q.Running=true;q.Started=now;q.Status="조건 충족 · 모의 진입";
  if(q.Side==1)Short=new Projection{Side=-1};else Long=new Projection{Side=1};
  Hold(q.Side==1?Short:Long,"반대 방향 모의 추적 중","보류");
 }
}
