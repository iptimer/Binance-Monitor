using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// One gate for the whole app. A continuous event cannot retrigger on a timeout.
public sealed class Emergency {
 public const long Hold=3000,Cooldown=300000,Warm=30000,Calm=30000;
 long since,lastTick,connected,clearAt=-1,nextSound;
 int candidate,latched;
 bool silent;
 public int Active{get;private set;}
 public static int Direction(Samples s){
  if(s==null||!s.Fresh)return 0;
  var w=s.Rows[1];
  if(w==null||!w.Enough(30)||w.Open<=0||w.Close<=0)return 0;
  if(w.Change>=.20-1e-10&&w.Share>=65-1e-10)return 1;
  if(w.Change<=-.20+1e-10&&w.Share<=35+1e-10)return -1;
  return 0;
 }
 public bool Update(Samples s,long now,bool enabled){
  bool fresh=s!=null&&s.Fresh&&s.End<=now&&now-s.End<=3000;
  if(!fresh||lastTick==0||now<lastTick||now-lastTick>1600){
   connected=now;candidate=Active=latched=0;clearAt=-1;
   if(!fresh){lastTick=0;return false;}
  }
  lastTick=now;
  int d=Direction(s);
  if(d==0){
   candidate=Active=0;
   if(clearAt<0)clearAt=now;
   if(now-clearAt>=Calm)latched=0;
   return false;
  }
  clearAt=-1;
  if(candidate!=d){
   candidate=d;since=now;Active=0;
   silent=!enabled||now-connected<Warm||now<nextSound;
  }
  if(!enabled)silent=true;
  if(now-since<Hold)return false;
  Active=d;
  if(latched==d)return false;
  latched=d;
  if(silent||now<nextSound)return false;
  nextSound=now+Cooldown;
  return true;
 }
}
public static class Chime {
 const uint SND_MEMORY=4, SND_NODEFAULT=2;
 [DllImport("winmm.dll",EntryPoint="PlaySoundW",ExactSpelling=true)]
 static extern bool PlaySound([In]byte[] pcm,IntPtr module,uint flags);
 public static byte[] Load(){
  using(var stream=typeof(Chime).Assembly.GetManifestResourceStream("BTC_Chime.wav"))
  using(var input=new BinaryReader(stream))return input.ReadBytes((int)stream.Length);
 }
 public static bool Fallback(){
  try{return PlaySound(Load(),IntPtr.Zero,SND_MEMORY|SND_NODEFAULT);}
  catch(Exception){return false;}
 }
 static string Pref{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BTC_Market_Monitor","sound.txt");}}
 public static bool Enabled(){
  try{return !File.Exists(Pref)||File.ReadAllText(Pref)!="off";}catch(Exception){return true;}
 }
 public static void Remember(bool on){
  try{Directory.CreateDirectory(Path.GetDirectoryName(Pref));File.WriteAllText(Pref,on?"on":"off");}catch(Exception){}
 }
}
