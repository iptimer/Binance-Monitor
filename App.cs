using System;
using System.Drawing;
using System.Windows.Forms;
using System.Net;
using System.Reflection;
[assembly: AssemblyVersion("2.9.0.0")]
[assembly: AssemblyFileVersion("2.9.0.0")]
sealed class MonitorWindow:Form{
 readonly Simulator sim=new Simulator(Assumptions.Load());
 string feedback="";
 long feedbackUntil;
 void DisplayFeedback(string msg){
  feedback=msg;feedbackUntil=Read.Now+7000;Invalidate();
 }
 void PlayChime(){
  DisplayFeedback("알림음 전송 중");
  Output.Play(sim.Cost.Device,status=>{
   try{BeginInvoke((Action)(()=>{if(!IsDisposed)DisplayFeedback(status);}));}catch(InvalidOperationException){}
  });
 }
 void Setup(){
  using(var dlg=new Options(sim.Cost)){
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   var c=dlg.Value;var old=sim.Cost;
   if(data!=null&&(c.Quantity!=old.Quantity||c.FeeIn!=old.FeeIn||c.FeeOut!=old.FeeOut||c.Minutes!=old.Minutes))
    sim.Reset(data.Wall.Future);
   sim.Cost=c;
   DisplayFeedback(c.Save()?"설정 저장 완료":"저장 실패 · 이번 실행만 적용");
  }
 }
 readonly PressurePanel view=new PressurePanel();
 readonly Timer timer=new Timer{Interval=500};
 readonly ToolTip hint=new ToolTip{InitialDelay=280,ReshowDelay=80,AutoPopDelay=12000};
 readonly LiveGuide five=new LiveGuide(5),ten=new LiveGuide(10);
 readonly Emergency emergency=new Emergency();
 readonly RWatch watch=new RWatch();
 readonly Bitmap surface=new Bitmap(PressurePanel.Width,PressurePanel.Height);
 Streams data;
 Signals sig=new Signals();
 ViewData outlook;
 double[] fallback;
 bool sound=Chime.Enabled();
 int selected=2;
 string hovered="";
 [STAThread]static void Main(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  ServicePointManager.DefaultConnectionLimit=12;
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  try{Application.Run(new MonitorWindow());}catch(Exception ex){MessageBox.Show(ex.Message,"BTC Monitor");}
 }
 MonitorWindow(){
  Text="BTCUSDC   ·   Binance Monitor   v2.9.0";
  BackColor=Color.FromArgb(11,16,26);
  DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  ClientSize=surface.Size;StartPosition=FormStartPosition.CenterScreen;
  Load+=(s,e)=>Fit();ResizeEnd+=(s,e)=>Fit();
  Scroll+=(s,e)=>Invalidate();
  Shown+=(s,e)=>{data=new Streams();Tick();timer.Start();};
  timer.Tick+=(s,e)=>Tick();
  FormClosed+=(s,e)=>{timer.Stop();timer.Dispose();if(data!=null)data.End();hint.Dispose();view.Dispose();surface.Dispose();};
  KeyPreview=true;
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F8){e.SuppressKeyPress=true;PlayChime();}};
  MouseDown+=(s,e)=>{
   if(e.Button!=MouseButtons.Left)return;
   int y=e.Y-AutoScrollPosition.Y;
   int i=PressurePanel.OverviewHit(e.X,y);
   if(PressurePanel.Settings.Contains(e.X,y)){BeginInvoke((Action)Setup);return;}
   if(PressurePanel.TrySound.Contains(e.X,y)){PlayChime();return;}
   if(i>0)selected=i;
   else if(PressurePanel.Audio.Contains(e.X,y)){sound=!sound;Chime.Remember(sound);hovered="";hint.SetToolTip(this,"");}
   Invalidate();
  };
  MouseMove+=(s,e)=>{
   int x=e.X,y=e.Y-AutoScrollPosition.Y;
   bool audio=PressurePanel.Audio.Contains(x,y);
   Cursor=audio||PressurePanel.Settings.Contains(x,y)||PressurePanel.TrySound.Contains(x,y)||PressurePanel.OverviewHit(x,y)>0?Cursors.Hand:Cursors.Default;
   string tip=audio?(sound?"긴급 알림 켜짐 · 클릭하면 음소거":"긴급 알림 꺼짐 · 클릭하면 소리 켜기")+"\n30초 등락 0.20% 이상과 같은 방향 체결 65% 이상이 3초간 지속될 때만 울립니다. 최소 간격 5분.":"";
   if(x>=14&&x<484){
    if(PressurePanel.Settings.Contains(x,y))tip="모의 수량, 수수료, 최대 보유 시간, 소리 출력 장치 변경";
    else if(PressurePanel.TrySound.Contains(x,y))tip="F8 · 음소거 중에도 직접 재생합니다. 자동 경보와 별개입니다.";
    else if(y>=320&&y<529)tip=(x<249?sim.Long:sim.Short).Hint(sim.Cost);
    else if(y>=282&&y<315)tip="금액은 목표·손절 시 수수료를 뺀 가정 손익(USDC)입니다. 실제 주문은 전송하지 않습니다.";
    else if(y>=600&&y<643)tip=sig.TrendHint(5);
    else if(y>=538&&y<600)tip="최근 현물 가격·거래량과 선물 미결제약정 등의 조건을 비교합니다.\n경계·위험은 조건 충족 단계이며 발생 확률이 아닙니다.";
    else if(y>=PressurePanel.FiveY&&y<PressurePanel.FiveY+148)tip=five.Hint+"\n"+watch.Five.Hint;
    else if(y>=PressurePanel.TenY&&y<PressurePanel.TenY+148)tip=ten.Hint+"\n"+watch.Ten.Hint;
    else if(y>=61&&y<238)tip="같은 시간대의 공격적 매수·매도와 가격 변화를 비교합니다.\n우세 55% 이상 · 횡보 ±0.02% 미만 · 흡수는 추정입니다.";
   }
   if(hovered!=tip){hovered=tip;hint.SetToolTip(this,tip);}
  };
 }
 void Fit(){
  var area=Screen.FromControl(this).WorkingArea;
  int h=Math.Min(surface.Height,Math.Max(240,area.Height-(Height-ClientSize.Height)-4));
  bool scroll=h<surface.Height;
  if(scroll!=AutoScroll||h!=ClientSize.Height){
   AutoScrollPosition=Point.Empty;AutoScrollMinSize=Size.Empty;AutoScroll=false;
   ClientSize=new Size(surface.Width+(scroll?SystemInformation.VerticalScrollBarWidth:0),h);
   if(scroll){AutoScroll=true;AutoScrollMinSize=new Size(0,surface.Height);}
  }
  if(Top<area.Top||Bottom>area.Bottom)Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-Height));
 }
 void Tick(){
  long now=Read.Now;
  fallback=data.Contract.Value;
  try{sig=Signals.Build(data,now);}catch(Exception){sig=new Signals();}
  try{
   var p=data.Prices.Value;var a=data.Spot.Value;
   outlook=a==null||p==null?null:ViewData.Analyze(a,now,p[0],data.OI.Value,data.Shorts(now));
  }catch(Exception){outlook=null;}
  try{
   var raw=data.History.Value;
   watch.Update(raw,now);
   var partial=data.Five.Value==null?null:data.PartialFive;
   five.Update(raw,partial,sig.Futures,watch.Five,now);
   ten.Update(raw,partial,sig.Futures,watch.Ten,now);
  }catch(Exception){five.Clear();ten.Clear();watch.Update(null,now);}
  if(emergency.Update(sig.Futures,now,sound))PlayChime();
  try{sim.Update(now,sig,outlook,five,ten,watch,emergency.Active,data.Wall.Future);}
  catch(Exception){sim.Reset(data.Wall.Future);sim.Long.Reason=sim.Short.Reason="모의 계산 오류";}
  if(WindowState!=FormWindowState.Minimized)Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  using(var g=Graphics.FromImage(surface))
   view.Draw(g,Read.Now,sig,selected,fallback,outlook,five,ten,watch,sound,emergency.Active,sim,Read.Now<feedbackUntil?feedback:"");
  e.Graphics.DrawImageUnscaled(surface,0,AutoScrollPosition.Y);
 }
}
