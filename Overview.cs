using System;
using System.Drawing;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Linq;
using Map=System.Collections.Generic.Dictionary<string,object>;

public sealed class QuickRead {
 public string Title,Note;
 public int Tone;
 public bool Watch;
 public static QuickRead Make(Samples frame,int i){
  var w=frame.Rows[i];int sec=Signals.Periods[i];
  if(!frame.Fresh||w==null){
   string text=frame.Fresh?(frame.Seconds<sec?"수집 중 · "+(sec-frame.Seconds)+"초 남음":"체결 대기"):frame.Status;
   return new QuickRead{Title=text,Note="선물 체결이 모이면 가격 반응을 표시합니다."};
  }
  if(!w.Enough(sec))return new QuickRead{Title="거래량 부족",Note="체결이 적어 방향 판단을 보류합니다."};
  int flow=w.FlowSide,d=w.Dir;
  string movement=d>0?"상승":d<0?"하락":"횡보";
  string title;
  if(flow==0)title="수급 혼재 · 가격 "+movement;
  else if(flow==d)title=(d>0?"매수":"매도")+" 우세 · 가격 "+movement;
  else title=(flow>0?"매수":"매도")+" 우세에도 "+movement;
  string note;
  if(flow==0)note="매수·매도 모두 55% 미만";
  else if(d==0)note=flow>0?"매수 물량 흡수 가능성":"매도 물량 흡수 가능성";
  else if(d!=flow)note=d>0?"매수 측이 상대적으로 강할 가능성":"매도 측이 상대적으로 강할 가능성";
  else note=(d>0?"순매수 ":"순매도 ")+Math.Abs(w.Net).ToString("N3",Read.Inv)+" BTC";
  return new QuickRead{Title=title,Note=note,Watch=flow!=0&&flow!=d,Tone=d};
 }
}
public sealed partial class PressurePanel {
 public static int OverviewHit(int x,int y){
  if(x<14||x>=484||y<238||y>=274)return 0;
  int col=(x-14)/119;
  return (x-14)%119<113?1+col:0;
 }
 void Centered(string text,int x,int y,int w,int h,int size,Color c){
  fmt.Alignment=StringAlignment.Center;
  while(size>11&&g.MeasureString(text,Face(size),1000,fmt).Width>w-3)size--;
  using(var brush=new SolidBrush(c))g.DrawString(text,Face(size),brush,new RectangleF(x,y,w,h),fmt);
 }
 static string DisplayChange(Window w){
  if(w==null)return "—";
  if(w.Dir==0&&Math.Abs(w.Change)>=.0195)return w.Change>0?"<+0.020%":">-0.020%";
  if(Math.Abs(w.Change)>1e-10&&Math.Abs(w.Change)<.0005)return w.Change>0?"<+0.001%":">-0.001%";
  return Signed(w.Change)+"%";
 }
 // Compute one scale for the entire strip. The right label complements the
 // rounded left label, so it cannot round independently to a total over 100%.
 public static int BuyTenths(Window w){
  if(w==null||w.Volume<=0||w.Buy<0||w.Sell<0)return -1;
  return (int)Math.Round(1000m*(decimal)w.Buy/((decimal)w.Buy+(decimal)w.Sell),0,MidpointRounding.AwayFromZero);
 }
 void TradeStrip(Window w,int seconds){
  int tenths=BuyTenths(w);
  bool present=tenths>=0,valid=present&&w.Enough(seconds);
  Color left=valid?up:present?Hex(0x599E90):edge;
  Color right=valid?down:present?Hex(0xAD7180):edge;
  string buy=present?(tenths/10.0).ToString("0.0",Read.Inv)+"%":"—";
  string sell=present?((1000-tenths)/10.0).ToString("0.0",Read.Inv)+"%":"—";
  Label("매수 "+buy,27,102,126,39,22,valid?up:muted);
  Label("매도 "+sell,345,102,126,39,22,valid?down:muted,true);
  const int width=186;
  Box(right,156,116,width,11);
  if(present){
   Box(left,156,116,(int)Math.Round(width*w.Share/100.0),11);
   Box(ink,248,113,2,17);
  }
 }
 void FlowSummary(Samples s,int i,int urgent){
  var w=s.Fresh?s.Rows[i]:null;
  var q=QuickRead.Make(s,i);
  Box(card,14,61,470,213);
  Label("선물 체결   ·   최근 "+SpanName(i),28,66,239,34,19,muted);
  if(urgent!=0&&s.Fresh&&s.Rows[1]!=null){
   Box(urgent>0?Hex(0x123E37):Hex(0x522332),252,67,220,32);
   Centered((urgent>0?"30초 급등 ":"30초 급락 ")+Signed(s.Rows[1].Change)+"%",252,67,220,32,18,Side(urgent));
  }else if(w!=null&&s.End>0)Label(Clock(s.End)+" 기준",270,66,200,34,17,muted,true);
  TradeStrip(w,Signals.Periods[i]);
  Box(edge,28,146,442,1);
  Label(q.Title,27,147,443,49,31,q.Tone==0?ink:Side(q.Tone));
  Label(q.Note,29,192,441,39,19,q.Watch?gold:muted);
  for(int j=1;j<=4;j++){
   int x=14+(j-1)*119;
   bool focus=j==i;
   var v=s.Fresh?s.Rows[j]:null;
   if(focus){Box(Hex(0x203954),x,238,113,36);Box(blue,x,271,113,3);}
   Label(SpanName(j),x+5,238,34,34,14,focus?blue:muted);
   Label(DisplayChange(v),x+37,238,73,34,15,v==null?muted:v.Dir==0?ink:Side(v.Dir),true);
  }
 }
 public const int Width=498,Height=974;
 public const int FiveY=653,TenY=811;
 public static Rectangle Audio=new Rectangle(452,13,32,32);
 void Stat(int x,int w,string name,string value,Color color){
  Centered(name,x,542,w,23,15,muted);
  Centered(value,x,563,w,32,20,color);
 }
 Color Strength(int n,bool rise){
  return n>=2?(rise?up:down):n==1?gold:muted;
 }
 void Outlook(Signals signals,ViewData v){
  Box(card,14,538,470,105);
  Stat(14,150,"급락 위험",v==null?"대기":v.Risk,Strength(v==null?-1:v.Level,false));
  Stat(165,151,"급등 위험",v==null?"대기":v.RiseRisk,Strength(v==null?-1:v.RiseLevel,true));
  Stat(317,167,"현물 30분 전망",v==null?"대기":v.Trend,v==null?muted:v.Direction==0?ink:Side(v.Direction));
  Box(edge,164,551,1,36);Box(edge,316,551,1,36);
  Box(edge,28,599,442,1);
  Label("선물 추세  ·  5분",28,600,165,42,17,muted);
  if(signals.RiskSide.Length==0)
   Label(signals.Trend,198,600,270,42,20,signals.Alert==2?gold:ink,true);
  else{
   Label(signals.Trend,188,600,175,42,20,Side(signals.Alert),true);
   Box(Hex(0x59303C),376,606,94,30);
   Centered(signals.RiskSide,376,606,94,30,18,Hex(0xFFB6BC));
  }
 }
 void ZoneRow(int y,ZoneEvent e,int role,bool ready){
  bool active=e!=null&&e.Rank>0;
  if(active&&e.Rank==10)Box(e.Direction>0?Hex(0x123E37):Hex(0x522332),15,y,468,37);
  Label(role>0?"상단 저항":"하단 지지",28,y,90,37,16,active?ink:muted);
  Label(e==null?"—":e.Level.ToString("N1",Read.Inv),119,y,111,37,18,active?ink:muted,true);
  Color c=!active?muted:e.Rank==10||e.Rank==4?Side(e.Direction):e.Direction==0?ink:gold;
  Label(e==null?(ready?"미확인":"자료 대기"):e.Display,239,y,231,37,active?18:15,c,true);
 }
 void Speaker(bool on){
  var saved=g.Save();
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  g.TranslateTransform(Audio.X,Audio.Y);
  Color color=on?blue:muted;
  using(var pen=new Pen(color,1.8f))
  using(var brush=new SolidBrush(color)){
   g.FillPolygon(brush,new Point[]{new Point(5,12),new Point(10,12),new Point(16,7),new Point(16,25),new Point(10,20),new Point(5,20)});
   if(on){g.DrawArc(pen,10,10,12,12,-55,110);g.DrawArc(pen,6,6,20,20,-54,108);}
   else{g.DrawLine(pen,20,12,27,20);g.DrawLine(pen,27,12,20,20);}
  }
  g.Restore(saved);
 }
 void Period(int y,LiveGuide guide,RSignal closed){
  Box(card,14,y,470,148);
  Box(Hex(0x1C2B40),14,y,470,38);
  Label(guide.Minutes+"분",26,y,48,38,19,blue);
  var f=guide.Fast;
  Label("단기 %R",82,y,75,38,16,muted);
  Label(f==null?"—":RSignal.ValueText(f.Value),156,y,67,38,17,ink,true);
  Color trend=f==null||f.Sign==0?muted:f.Watch&&f.PriceSide!=f.Sign?gold:Side(f.Sign);
  Label(f==null?guide.Status:f.Text,232,y,238,38,18,trend,true);
  Label("마감 %R",27,y+38,79,32,15,muted);
  string levels=closed.Ready?"단기 "+RSignal.ValueText(closed.Fast)+"   장기 "+RSignal.ValueText(closed.Slow):"—";
  Label(levels,113,y+38,200,32,15,muted);
  Color color=closed.Direction!=0?Side(closed.Direction):closed.Zone!=0?gold:!closed.Ready?muted:
    closed.Fast<=-80||closed.Slow<=-80?blue:closed.Fast>=-20||closed.Slow>=-20?gold:ink;
  Label(closed.Label,316,y+38,154,32,16,color,true);
  Box(edge,28,y+70,442,1);
  ZoneRow(y+71,guide.Resistance,1,guide.Best!=null||guide.Fast!=null);
  Box(edge,28,y+108,442,1);
  ZoneRow(y+109,guide.Support,-1,guide.Best!=null||guide.Fast!=null);
 }
 public void Draw(Graphics canvas,long now,Signals signals,int selected,double[] fallback,
                  ViewData v,LiveGuide five,LiveGuide ten,RWatch watch,bool audible,int urgent=0,Simulator sim=null,string feedback=""){
  var state=canvas.Save();g=canvas;
  try{
   g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
   g.Clear(bg);
   var s=signals.Futures;
   string price=s.Fresh&&s.Last>0?s.Last.ToString("N2",Read.Inv):fallback==null?"—":fallback[0].ToString("N2",Read.Inv);
   Label("BTCUSDC",15,5,114,48,22,ink);
   Label("선물",134,5,40,48,15,blue);
   Label(price,176,4,164,50,28,ink,true);
   Label(Clock(now),349,5,94,48,17,muted,true);
   Speaker(audible);
   FlowSummary(s,selected,urgent);
   Plans(sim,now,feedback);
   Outlook(signals,v);
   Period(FiveY,five,watch.Five);
   Period(TenY,ten,watch.Ten);
  }finally{canvas.Restore(state);g=null;}
 }
}
