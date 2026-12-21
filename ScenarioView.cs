using System;
using System.Drawing;
public sealed partial class PressurePanel{
 public static readonly Rectangle Settings=new Rectangle(365,282,119,32);
 public static readonly Rectangle TrySound=new Rectangle(271,282,89,32);
 static string Amount(decimal value){
  if(value!=0&&Math.Abs(value)<.005m)return value>0?"<+0.005":">-0.005";
  return value.ToString("+#,##0.00;-#,##0.00;0.00",Read.Inv);
 }
 void Field(int x,int y,string title,string value,Color color){
  Label(title,x+12,y,85,24,15,muted);
  Label(value,x+98,y,121,24,17,color,true);
 }
 void Card(int x,Projection p,long now,Assumptions c){
  const int y=320;
  bool active=p.Running,available=p.Entry>0;
  Color accent=Side(p.Side);
  Color rim=active?accent:p.Side>0?Hex(0x317869):Hex(0x87485B);
  Color fill=p.Side>0?Hex(0x10282B):Hex(0x2C1D2A);
  Box(rim,x,y,231,209);
  int border=active?3:1;
  Box(fill,x+border,y+border,231-border*2,209-border*2);
  Label(p.Name,x+12,y+3,52,30,21,accent);
  Label(p.Status,x+65,y+3,154,30,17,active?accent:p.Finished||p.Status=="보류"?gold:ink,true);
  Label(p.Reason,x+12,y+33,207,24,14,muted);
  Box(p.Side>0?Hex(0x175047):Hex(0x5D2D40),x+8,y+60,215,32);
  Label(p.Started>0?"모의 진입가":"진입 후보가",x+13,y+60,94,32,15,ink);
  Label(available?p.Entry.ToString("N1",Read.Inv):"—",x+105,y+60,113,32,20,Color.White,true);
  Field(x,y+94,"익절가",available?p.Target.ToString("N1",Read.Inv):"—",ink);
  Field(x,y+118,"손절가",available?p.Stop.ToString("N1",Read.Inv):"—",ink);
  Label("목표 / 손절",x+12,y+144,80,24,14,muted);
  Label(available?Amount(p.Profit):"—",x+92,y+144,60,24,16,p.Profit>0?up:down,true);
  Label("/",x+155,y+144,10,24,14,muted);
  Label(available?Amount(p.Loss):"—",x+165,y+144,54,24,16,down,true);
  Box(rim,x+12,y+171,207,1);
  Field(x,y+175,"보유 시간",p.Hold(now,c),ink);
 }
 void Plans(Simulator sim,long now,string feedback){
  if(sim==null)return;
  var c=sim.Cost;
  Label(string.IsNullOrEmpty(feedback)?"모의 손익 · "+c.Quantity.ToString("0.###",Read.Inv)+" BTC · USDC":feedback,15,282,250,32,15,string.IsNullOrEmpty(feedback)?muted:gold);
  Box(card,TrySound.X,282,TrySound.Width,32);
  Centered("소리 테스트",TrySound.X,282,TrySound.Width,32,14,blue);
  Box(card,Settings.X,282,Settings.Width,32);
  Centered("수량·비용·장치",Settings.X,282,Settings.Width,32,14,blue);
  Card(14,sim.Long,now,c);
  Card(253,sim.Short,now,c);
 }
}
