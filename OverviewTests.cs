using System;
using System.Linq;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class Tests {
 static void OverviewTests(){
  Assert(PressurePanel.BuyTenths(null)==-1&&PressurePanel.BuyTenths(new Window())==-1);
  Assert(PressurePanel.BuyTenths(new Window{Buy=1,Sell=0})==1000);
  Assert(PressurePanel.BuyTenths(new Window{Buy=0,Sell=1})==0);
  Assert(PressurePanel.BuyTenths(new Window{Buy=1,Sell=1})==500);
  Assert(PressurePanel.BuyTenths(new Window{Buy=242,Sell=758})==242);
  Assert(PressurePanel.BuyTenths(new Window{Buy=1,Sell=2})==333);
  Assert(PressurePanel.BuyTenths(new Window{Buy=1001,Sell=999})==501);
  Console.WriteLine("PASS buy/sell bar rounding, no data, zero activity, 50/50, 100% buy and sell");
  for(int i=1;i<=4;i++){
   var snap=new Samples{Fresh=true};
   int x=14+(i-1)*119;
   Assert(PressurePanel.OverviewHit(x,238)==i&&PressurePanel.OverviewHit(x+112,273)==i);
   Assert(PressurePanel.OverviewHit(x+113,254)==0&&PressurePanel.OverviewHit(x,274)==0);
   Assert(PressurePanel.OverviewHit(x,237)==0&&QuickRead.Make(snap,i).Title.Contains("수집 중"));
   foreach(int d in new[]{-1,0,1})foreach(int f in new[]{-1,0,1}){
    var w=new Window{Open=100,Close=100+d*.1,Active=30,Buy=5+3*f,Sell=5-3*f};
    snap.Rows[i]=w;
    var result=QuickRead.Make(snap,i);
    Assert(result.Tone==d&&result.Title.Contains(d>0?"상승":d<0?"하락":"횡보"));
    Assert(result.Title.Contains(f>0?"매수":f<0?"매도":"혼재"));
    Assert(result.Watch==(f!=0&&d!=f));
    Assert(result.Note.Contains("흡수")== (d==0&&f!=0));
    w.Active=2;Assert(QuickRead.Make(snap,i).Title=="거래량 부족");
   }
   snap.Fresh=false;snap.Status="수신 지연";Assert(QuickRead.Make(snap,i).Title=="수신 지연");
  }
  Console.WriteLine("PASS 36 summary cases, 4 time selectors, volume and delay safeguards");
  var tape=new Tape();
  foreach(Map m in (object[])Read.Json(Load("replay"))){
   tape.Push(Convert.ToInt64(m["a"]),Convert.ToInt64(m["T"]),Read.D(m["p"]),Read.D(m["q"]),!(bool)m["m"]);
  }
  var data=tape.Snapshot(1797753716136);
  Assert(QuickRead.Make(data,2).Title=="매도 우세에도 횡보");
  Assert(QuickRead.Make(data,4).Title=="매도 우세 · 가격 하락");
  Console.WriteLine("PASS summary on 2000 real trades for 1m / 5m");
 }
}
