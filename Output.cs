using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

public static class Output {
 const string dll="winmm.dll";
 public const string Default="Windows 기본 출력";
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Caps{
  public ushort mid,pid; public uint version;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
  public uint formats; public ushort channels,reserved; public uint support;
 }
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Format{
  public ushort tag,channels;public uint rate,bytes;public ushort align,bits,extra;
 }
 [StructLayout(LayoutKind.Sequential)]
 struct Header{
  public IntPtr data;public uint length,recorded;public IntPtr user;
  public uint flags,loops;public IntPtr next,reserved;
 }
 [DllImport(dll)]static extern uint waveOutGetNumDevs();
 [DllImport(dll,ExactSpelling=true)]static extern uint waveOutGetDevCapsW(UIntPtr id,out Caps caps,uint size);
 [DllImport(dll)]static extern uint waveOutOpen(out IntPtr h,uint id,ref Format fmt,IntPtr cb,IntPtr inst,uint flags);
 [DllImport(dll)]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr p,uint size);
 [DllImport(dll)]static extern uint waveOutWrite(IntPtr h,IntPtr p,uint size);
 [DllImport(dll)]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr p,uint size);
 [DllImport(dll)]static extern uint waveOutReset(IntPtr h);
 [DllImport(dll)]static extern uint waveOutClose(IntPtr h);
 public static string[] Devices(){
  var list=new List<string>{Default};
  try{
   for(uint i=0;i<waveOutGetNumDevs();i++){
    Caps c;uint err=waveOutGetDevCapsW(new UIntPtr(i),out c,(uint)Marshal.SizeOf(typeof(Caps)));
    list.Add(err==0?c.name:"출력 장치 "+i);
   }
  }catch(Exception){}
  return list.ToArray();
 }
 public static bool ValidWave(byte[] a){
  return a!=null&&a.Length>44&&BitConverter.ToInt32(a,0)==0x46464952&&BitConverter.ToInt32(a,8)==0x45564157&&
    BitConverter.ToInt16(a,20)==1&&BitConverter.ToInt16(a,22)==2&&BitConverter.ToInt32(a,24)==44100&&
    BitConverter.ToInt16(a,34)==16&&BitConverter.ToInt32(a,36)==0x61746164&&BitConverter.ToInt32(a,40)==a.Length-44;
 }
 static string Send(string name){
  var wave=Chime.Load();
  if(!ValidWave(wave))return "내장 음원 형식 오류";
  int index=string.IsNullOrEmpty(name)?0:Array.IndexOf(Devices(),name);
  if(index<0)return "출력 장치 연결 해제 · 설정 확인";
  if(waveOutGetNumDevs()==0)return "오디오 출력 장치 없음";
  var fmt=new Format{tag=1,channels=2,rate=44100,bytes=176400,align=4,bits=16};
  IntPtr h;
  uint err=waveOutOpen(out h,index==0?uint.MaxValue:(uint)(index-1),ref fmt,IntPtr.Zero,IntPtr.Zero,0);
  if(err!=0)return "출력 열기 실패 "+err;
  uint size=(uint)Marshal.SizeOf(typeof(Header));
  IntPtr header=IntPtr.Zero,pcm=IntPtr.Zero;
  bool prepared=false;
  try{
   int n=wave.Length-44;
   pcm=Marshal.AllocHGlobal(n);Marshal.Copy(wave,44,pcm,n);
   header=Marshal.AllocHGlobal((int)size);
   Marshal.StructureToPtr(new Header{data=pcm,length=(uint)n},header,false);
   err=waveOutPrepareHeader(h,header,size);
   if(err!=0)return "음원 준비 실패 "+err;
   prepared=true;
   err=waveOutWrite(h,header,size);
   if(err!=0)return "재생 실패 "+err;
   int offset=(int)Marshal.OffsetOf(typeof(Header),"flags");
   for(int i=0;i<250;i++){
    if((Marshal.ReadInt32(header,offset)&1)!=0)return "장치 전송 완료";
    Thread.Sleep(10);
   }
   return "출력 장치 응답 지연";
  }finally{
   if(prepared){
    waveOutReset(h);
    prepared=waveOutUnprepareHeader(h,header,size)!=0;
   }
   waveOutClose(h);
   if(!prepared){
    if(header!=IntPtr.Zero)Marshal.FreeHGlobal(header);
    if(pcm!=IntPtr.Zero)Marshal.FreeHGlobal(pcm);
   }
  }
 }
 static int playing;
 public static void Play(string device,Action<string> report){
  if(Interlocked.Exchange(ref playing,1)!=0){report("이미 재생 중");return;}
  ThreadPool.QueueUserWorkItem(_=>{
   string status;
   try{
    status=Send(device);
    if(status!="장치 전송 완료"&&(string.IsNullOrEmpty(device)||device==Default)){
     if(Chime.Fallback())status="기본 장치로 대체 재생";
    }
   }catch(Exception ex){status="재생 오류 · "+ex.GetType().Name;}
   finally{Interlocked.Exchange(ref playing,0);}
   report(status);
  });
 }
}
