using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;

// Fixed pixel coordinates match the compact 498 x 974 main window.
public sealed partial class PressurePanel : IDisposable {
 static readonly Color ink=Hex(0xF1F6FF),muted=Hex(0xAEC1D7),card=Hex(0x172030),edge=Hex(0x314158),
  up=Hex(0x38DDA7),down=Hex(0xFF8192),gold=Hex(0xFFCE7B),blue=Hex(0x83C3FF),bg=Hex(0x0B101A);
 static Color Hex(int x){return Color.FromArgb(255,(x>>16)&255,(x>>8)&255,x&255);}
 static Color Side(int d){return d>0?up:d<0?down:muted;}
 static string SpanName(int i){return i==1?"30초":Signals.Periods[i]/60+"분";}
 static string Clock(long ms){return DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(9)).ToString("HH:mm:ss");}
 static string Signed(double value){return value.ToString("+#,##0.000;-#,##0.000;0.000",Read.Inv);}
 static string Qty(double value,bool spot){return value.ToString(spot?"#,##0.00000":"#,##0.000",Read.Inv);}
 readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
 readonly StringFormat fmt=new StringFormat(StringFormat.GenericTypographic){LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
 readonly string family;
 Graphics g;
 public PressurePanel(string name="Malgun Gothic"){family=name;}
 public void Dispose(){foreach(var f in fonts.Values)f.Dispose();fmt.Dispose();}
 Font Face(int size){
  if(!fonts.ContainsKey(size))fonts[size]=new Font(family,size,FontStyle.Bold,GraphicsUnit.Pixel);
  return fonts[size];
 }
 void Label(string text,int x,int y,int w,int h,int px,Color c,bool right=false){
  fmt.Alignment=right?StringAlignment.Far:StringAlignment.Near;
  while(px>11&&g.MeasureString(text,Face(px),1000,fmt).Width>w-2)px--;
  using(var b=new SolidBrush(c))g.DrawString(text,Face(px),b,new RectangleF(x,y,w,h),fmt);
 }
 void Box(Color c,int x,int y,int w,int h){if(w>0)using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
}
