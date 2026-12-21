using System;
using System.Linq;
using System.IO;
partial class Tests {
 static void EmergencyTests(){
  Assert(Chime.Load().SequenceEqual(File.ReadAllBytes("BTC_Chime.wav")));
  foreach(int d in new[]{-1,1}){
   var s=new Samples{Fresh=true};
   var w=Tick(d);s.Rows[1]=w;
   Assert(Emergency.Direction(s)==0);
   w.Close=100+d*.2;w.Buy=50+15*d;w.Sell=100-w.Buy;
   Assert(Emergency.Direction(s)==d);
   w.Buy=50+14.99*d;w.Sell=100-w.Buy;
   Assert(Emergency.Direction(s)==0);
   w.Buy=50+15*d;w.Sell=100-w.Buy;
   w.Active=2;Assert(Emergency.Direction(s)==0);w.Active=22;
   long t=100000;var gate=new Emergency();
   Func<int,int,bool,int> play=(n,sign,on)=>{
    int triggers=0;
    for(int i=0;i<n;i++){
     t+=500;s.End=t-1000;
     w.Close=100+sign*.25;w.Buy=50+20*sign;w.Sell=100-w.Buy;
     if(gate.Update(s,t,on))triggers++;
    }
    return triggers;
   };
   Assert(play(80,d,true)==0);
   Assert(play(66,0,true)==0&&play(6,d,true)==0);
   Assert(play(1,d,true)==1&&gate.Active==d);
   Assert(play(80,0,true)==0&&play(650,-d,true)==0);
   Assert(play(80,0,true)==0&&play(10,d,false)==0&&play(60,d,true)==0);
   Assert(play(80,0,true)==0&&play(800,d,true)==1);
   Assert(play(4,0,true)==0&&play(20,d,true)==0);
   s.Fresh=false;Assert(!gate.Update(s,t+500,true)&&gate.Active==0);
   s.Fresh=true;Assert(play(80,d,true)==0);
   Assert(play(80,0,true)==0&&play(5,d,true)==0&&play(50,0,true)==0);
   t+=90000;Assert(play(65,-d,true)==0);
   Console.WriteLine("PASS emergency side "+d+", volume, hold, warmup, global cooldown, no delayed replay, mute, sleep and disconnect");
  }
 }
}
