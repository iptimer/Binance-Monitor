using System;
using System.Linq;
using System.Collections.Generic;

// Independent monitor rules. Live warnings never alter closed-bar %R signals.
public sealed class Lead {
 public int Sign,Steps,PriceSide;
 public bool Watch,Surge;
 public double Value,Gain;
 public string Text{get{
  if(Sign==0)return "거의 변화 없음";
  if(Surge)return Sign>0?"지표 상승 · 매수 동반":"지표 하락 · 매도 동반";
  if(Watch){
   string movement=PriceSide>0?"가격 상승":PriceSide<0?"가격 하락":"가격 횡보";
   return (Sign>0?"지표 상승":"지표 하락")+" · 30초 "+movement;
  }
  return Sign>0?(Steps>=3?"계속 상승 중":"상승 중"):(Steps>=3?"계속 하락 중":"하락 중");
 }}
 public static bool Pressure(Window w,int d){
  return w!=null&&w.Enough(30)&&d*w.Change>=.02-1e-10&&w.FlowSide==d;
 }
 public static Lead Make(double[] history,double value,Window w){
  var r=new Lead{Value=value,PriceSide=w==null?0:w.Dir};
  int n=history.Length-1;
  if(double.IsNaN(value)||double.IsNaN(history[n]))return r;
  double current=value;
  int dir=Math.Sign(value-history[n]);
  for(int j=n;j>=0&&dir!=0;j--){
   if(double.IsNaN(history[j])||dir*(current-history[j])<.05)break;
   r.Steps++;current=history[j];
  }
  if(r.Steps==0)return r;
  r.Sign=dir;r.Gain=dir*(value-current);
  bool build=r.Steps>=3&&dir*(value-history[n-2])>=6&&dir*(value-history[n])>=.5;
  r.Watch=build&&w!=null&&w.Enough(30);
  r.Surge=r.Watch&&Pressure(w,dir);
  return r;
 }
 public static Lead Project(Bar[] closed,RSignal signal,double high,double low,double price,Window w){
  // One provisional update, always seeded from the last CLOSED EMA.
  for(int i=closed.Length-20;i<closed.Length;i++){
   high=Math.Max(high,closed[i].H);low=Math.Min(low,closed[i].L);
  }
  if(high<=low||price>high||price<low)return null;
  double value=signal.Fast+.25*(100*(price-high)/(high-low)-signal.Fast);
  return Make(signal.Recent,value,w);
 }
}

public sealed class ZoneEvent {
 public int Rank,Direction,Role;
 public string Action;
 public string SideName{get{return Role>0?"상단 저항":"하단 지지";}}
 public string Display{get{
  if(Rank==0)return "대기";
  return (Direction>0?"↑ ":Direction<0?"↓ ":"")+Action;
 }}

 public string Text,Key;
 public double Distance,Level,Edge,Width;
 public long Rejected; public bool Witnessed;
 public string Caption{get{return Level.ToString("N1",Read.Inv)+"  "+Text;}}
}
public sealed class PriceBox {
 public double Low,High;
 public int Role,Original;
 public long Known,Flipped,Failed;
 public bool Contact,Prior;
 bool seenLive,liveReaction;
 public void ForgetReaction(){seenLive=liveReaction=false;}
 double farthest;
 public int Count;
 public double Width{get{return High-Low;}}
 public double Edge{get{return Role>0?Low:High;}}
 public PriceBox(int sign,double edge,double width,long known){
  Role=Original=sign;Low=sign>0?edge:edge-width;High=Low+width;Known=known;
 }
 public double Progress(double price){return Role*(price-Edge)/Width;}
 void Enter(){
  if(Contact)return;
  Contact=true;Count++;Prior=Failed>0;Failed=0;
 }
 void Reject(long t,double p){liveReaction=seenLive;seenLive=false;Contact=false;Failed=t;farthest=p;}
 public void Closed(Bar bar,long end){
  double near=Progress(Role>0?bar.L:bar.H);
  double far=Progress(Role>0?bar.H:bar.L);
  if(near>1){
   ForgetReaction();Role=-Role;Flipped=end;Failed=0;Count=0;Prior=Contact=false;
  }else if(far>=0){
   Enter();
   if(Progress(bar.C)<=-.18)Reject(end,Progress(bar.C));
  }else if(Contact)Reject(end,Progress(bar.C));
  else if(Failed>0)farthest=Math.Min(farthest,Progress(bar.C));
 }
 public ZoneEvent Inspect(double price,double extremum,Window w,long now,long start,long duration,bool first){
  bool initial=first&&Progress(extremum)>=0;
  double p=Progress(price);
  if(p>=0)seenLive=true;
  if(p>=0||initial)Enter();
  if(Contact&&p<=-.18)Reject(now,p);
  if(Failed>0)farthest=Math.Min(farthest,p);
  int d=Role;
  bool up=d>0;
  string name=up?"저항":"지지";
  bool flip=Original!=Role;
  bool toward=w!=null&&w.Enough(30)&&w.Dir==d;
  bool active=Failed>0&&now-Failed<=duration;
  string key=Original+"."+Known+"."+d+".";
  var r=new ZoneEvent{Role=d,Edge=Edge,Width=Width,Rejected=Failed,Witnessed=liveReaction,Level=Edge,Distance=Math.Abs(p)*Width,Text=name,Key=key+"far"};
  if(Contact&&p>1){
   r.Rank=7;r.Direction=d;r.Text=up?"돌파 중 · 미확정":"이탈 중 · 미확정";
   r.Level=up?High:Low;r.Key=key+"pass";
  }else if(Contact){
   r.Rank=Prior||flip?7:5;r.Direction=d;
   r.Text=flip&&!Prior?(up?"옛 지지 재시험":"옛 저항 재시험"):Prior?name+" 재시도":name+" 시험 중";
   r.Key=key+(Prior?"retry":flip?"retest":"touch");
  }else if(p>=-.32&&toward&&(Failed==0||p-farthest>=.08)){
   r.Rank=Failed>0||flip?6:3;r.Direction=d;
   r.Text=Failed>0?name+" 재시도":flip?name+" 재시험":name+" 접근";
   r.Key=key+(Failed>0?"retry":"approach");
  }else if(active){
   bool strong=now-Failed<=90000&&p<=-.40&&Lead.Pressure(w,-d);
   r.Direction=-d;r.Rank=strong?10:6;
   r.Text=strong?(up?"저항에 막힘 · 급락 주의":"지지선 반등 · 급등 주의"):
    flip?(up?"옛 지지서 반락":"옛 저항서 반등"):(up?"저항 돌파 실패 ↓":"지지 이탈 실패 ↑");
   r.Key=key+(strong?"strong":"reject");
  }else if(Flipped>0&&Flipped==start){
   r.Rank=4;r.Direction=-d;r.Text=up?"지지 이탈 확정":"저항 돌파 확정";
   r.Key=key+"flip";
  }
  // Show the next boundary in the direction of the test, not an edge already crossed.
  if(Contact&&p>=0)r.Level=up?High:Low;
  if(r.Rank==10)r.Action=up?"저항에 막힘 · 급락 주의":"지지선 반등 · 급등 주의";
  else if(r.Rank==4)r.Action=up?"지지선 아래로 내려감":"저항선 위로 올라섬";
  else if(r.Direction==-d)r.Action=up?"저항에 막혀 하락":"지지선에서 반등";
  else if(r.Key==key+"pass")r.Action=up?"상향 돌파 중 · 미확정":"하향 이탈 중 · 미확정";
  else if(Contact&&!toward){
   r.Direction=0;
   r.Action=Prior?(up?"저항 재접촉":"지지 재접촉"):(up?"저항 접촉":"지지 접촉");
  }
  else if(r.Key==key+"retry")r.Action=up?"다시 위로 돌파 시도":"다시 아래로 이탈 시도";
  else if(r.Key==key+"retest")r.Action=up?"깨진 지지선 회복 시도":"넘었던 저항선까지 하락";
  else if(r.Key==key+"approach")r.Action=up?"위쪽으로 접근":"아래쪽으로 접근";
  else if(r.Rank>0)r.Action=up?"상향 돌파 시도":"하향 이탈 시도";
  return r;
 }
 public string Explain(ZoneEvent e){
  return (Role>0?"저항 ":"지지 ")+Low.ToString("N1",Read.Inv)+" ~ "+High.ToString("N1",Read.Inv)+
   (Original!=Role?(Role>0?" (전에는 지지선)":" (전에는 저항선)"):"")+" · "+e.Display;
 }
}

public sealed class ZoneBook {
 public PriceBox Upper,Lower;
 public Bar[] Bars;
 public long End;
 // ChartPrime High Volume Boxes, default settings. Reconstructed from OHLCV.
 public static ZoneBook Build(Bar[] raw,long now,int min){
  if(raw==null||raw.Length<420)return null;
  long step=min*60000L,end=now/step*step;
  int count=(int)Math.Min(min==5?960:480,(end-raw[0].T)/step);
  if(count<210)return null;
  var a=Structure.Closed(raw,now,min,count);if(a==null)return null;
  var book=new ZoneBook{Bars=a,End=end};
  double atr=0,prevVol=0;int sign=1;
  for(int i=0;i<a.Length;i++){
   var b=a[i];long t=b.T+step;
   double tr=b.H-b.L;
   if(i>0)tr=Math.Max(tr,Math.Max(Math.Abs(b.H-a[i-1].C),Math.Abs(b.L-a[i-1].C)));
   atr=i<200?atr+tr/200:atr+(tr-atr)/200;
   if(b.C!=b.O)sign=b.C>b.O?1:-1;
   double v=b.V*sign;
   if(i>=199&&atr>0){
    if(book.Upper!=null)book.Upper.Closed(b,t);
    if(book.Lower!=null)book.Lower.Closed(b,t);
    int pivot=i-20;
    double level=a[pivot].C;
    bool top=v<Math.Min(v,prevVol)/2.5,bottom=v>Math.Max(v,prevVol)/2.5;
    for(int j=i-40;j<=i&&(top||bottom);j++){
     if(j==pivot)continue;
     if(a[j].C>level||j>pivot&&a[j].C==level)top=false;
     if(a[j].C<level||j>pivot&&a[j].C==level)bottom=false;
    }
    if(top)book.Upper=new PriceBox(1,level,atr,t);
    if(bottom)book.Lower=new PriceBox(-1,level,atr,t);
   }
   prevVol=v;
  }
  return book;
 }
}

public sealed class LiveGuide {
 public int Minutes;
 public Lead Fast;
 public ZoneEvent Best,Resistance,Support;
 static ZoneEvent Prefer(ZoneEvent old,ZoneEvent e){
  return old==null||e.Rank>old.Rank||e.Rank==old.Rank&&e.Distance<old.Distance?e:old;
 }
 public void Include(ZoneEvent e){
  if(e.Role>0)Resistance=Prefer(Resistance,e);else Support=Prefer(Support,e);
  Best=Prefer(Best,e);
 }
 public string Status="수집 중",Hint="";
 public ZoneBook Book;

 Bar[] lastRaw;long bucket=-1;
 bool initial=true;
 double previousHigh,previousLow;
 public LiveGuide(int min){Minutes=min;}
 public void Clear(){
  if(Book!=null){if(Book.Upper!=null)Book.Upper.ForgetReaction();if(Book.Lower!=null)Book.Lower.ForgetReaction();}
  Fast=null;Best=Resistance=Support=null;Status="자료 대기";Hint="실시간 자료 대기";initial=true;
 }
 public void Update(Bar[] raw,Bar partial,Samples tape,RSignal basis,long t){
  long span=Minutes*60000L,at=t/span*span,at5=t/300000*300000;
  if(bucket!=at||!Object.ReferenceEquals(raw,lastRaw)){
   if(bucket!=at||Book==null||raw==null){
    Book=ZoneBook.Build(raw,t,Minutes);initial=true;
   }
   bucket=at;lastRaw=raw;
  }
  if(Book==null||basis.End!=at||partial==null||partial.T!=at5||!tape.Fresh||tape.LastTime<at5||tape.LastTime>=at5+300000||tape.Last<=0){
   Clear();Status=!tape.Fresh?tape.Status:"봉 대기";
   return;
  }
  double price=tape.Last;
  double high=Math.Max(partial.H,tape.LiveHigh),low=Math.Min(partial.L,tape.LiveLow);
  if(Minutes==10&&at!=at5){
   Bar half=raw.LastOrDefault(c=>c.T==at);
   if(half==null){Clear();return;}
   high=Math.Max(half.H,high);low=Math.Min(half.L,low);
  }
  Window w=tape.Rows[1];
  Fast=Lead.Project(Book.Bars,basis,high,low,price,w);
  string notes=Minutes+"분 진행봉 · 마감 전 변경 가능";
  if(Fast!=null)notes+="\n단기 %R "+basis.Fast.ToString("0.00",Read.Inv)+" → "+Fast.Value.ToString("0.00",Read.Inv)+" · "+Fast.Text;
  if(Fast!=null&&Fast.Steps>0)notes+="\n단기선이 "+Fast.Steps+(Fast.Steps==9?"회 이상":"회")+" 연속 "+(Fast.Sign>0?"상승":"하락")+" · 진행 중인 봉 포함";
  if(Fast!=null&&Fast.Watch)notes+=Fast.Surge?"\n최근 30초 가격과 체결도 같은 방향입니다. 급변에 주의하세요.":"\n연속 변화는 지표 기준입니다. 최근 30초 가격과 체결의 동행은 확인되지 않았습니다.";
  Best=Resistance=Support=null;
  foreach(var box in new[]{Book.Upper,Book.Lower}){
   if(box==null)continue;
   bool newExtreme=box.Role==1?high>previousHigh:low<previousLow;
   var e=box.Inspect(price,box.Role==1?high:low,w,t,at,span,initial||newExtreme);
   notes+="\n"+box.Explain(e);
   Include(e);
  }
  previousHigh=high;previousLow=low;initial=false;Status="확인 중";
  if(Best==null)notes+="\n확인된 지지·저항 없음";
  Hint=notes;
 }
}
