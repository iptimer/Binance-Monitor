using System;
using System.Net;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using Map=System.Collections.Generic.Dictionary<string,object>;
public class Source<T> where T:class{
 long updated;
 T value;
 public T Value{ get{lock(this)return Read.Now-updated<=Math.Max(seconds*3000,12000)?value:null;}private set{lock(this){this.value=value;updated=Read.Now;}}}public volatile string Error="연결 중";
 string url; int seconds;Func<string,long,T> parse;
 public Source(string u,int interval,Func<string,T> fn,CancellationToken stop)
  :this(u,interval,(raw,started)=>fn(raw),stop){}
 public Source(string u,int interval,Func<string,long,T> fn,CancellationToken stop){
  url=u;seconds=interval;parse=fn;Task.Run(()=>Run(stop));
 }
 async Task Run(CancellationToken stop){
  while(!stop.IsCancellationRequested){
   int wait=seconds;
   try{
    var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=9000;req.ReadWriteTimeout=9000;req.UserAgent="BTCMarketMonitor/2.9.0";
    req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
    long requestedAt=Read.Now;
    using(stop.Register(req.Abort))
    using(var res=req.GetResponse())
    using(var rd=new StreamReader(res.GetResponseStream(),Encoding.UTF8)){
     var item=parse(rd.ReadToEnd(),requestedAt);Error="";Value=item;
    }
   }catch(WebException e){
    using(var res=e.Response as HttpWebResponse){
     int code=res==null?0:(int)res.StatusCode;Error=code>0?"조회 불가 HTTP "+code:"연결 지연";
     if(code==429||code==418)wait=180;
    }Value=null;
   }catch(Exception){Value=null;Error="자료 확인 불가";}
   try{await Task.Delay(wait*1000,stop).ConfigureAwait(false);}catch(OperationCanceledException){return;}
  }
 }
}
public class Streams{
 public Walls Wall;public Source<Bar[]> History;public volatile Bar PartialFive;
 public Source<Bar[]> Spot;public Source<Flow[]> Five; public Source<double[]> Prices,Contract;
 public Source<PositionChange> Changes;
 public PositionChange OI{get{return Changes.Value??new PositionChange();}}

 CancellationTokenSource stop=new CancellationTokenSource();
 List<long> sales=new List<long>(),buys=new List<long>();long since;bool online;
 public Streams(){
  var t=stop.Token;
  Spot=new Source<Bar[]>("https://api.binance.com/api/v3/klines?symbol=BTCUSDC&interval=1m&limit=65",5,x=>Read.Bars(x).Where(b=>b.T+60000<=Read.Now).ToArray(),t);
  string root="https://fapi.binance.com";
  string symbol="?symbol=BTCUSDC";
  string candles=root+"/fapi/v1/klines"+symbol;
  Wall=new Walls(t);History=new Source<Bar[]>(candles+"&interval=5m&limit=1000",12,(x,started)=>Structure.Decode(x).Where(b=>b.T+300000<=started).ToArray(),t);
  Prices=new Source<double[]>("https://api.binance.com/api/v3/ticker/price"+symbol,2,x=>new[]{Read.Price(x)},t);
  Contract=new Source<double[]>(root+"/fapi/v2/ticker/price"+symbol,3,x=>new[]{Read.Price(x)},t);
  Five=new Source<Flow[]>(candles+"&interval=5m&limit=3",6,(x,at)=>{var a=Structure.Decode(x);PartialFive=a.LastOrDefault(b=>b.T==at/300000*300000);return Flow.Decode(x,300000).Where(b=>b.Time+300000<=at).ToArray();},t);
  Changes=new Source<PositionChange>("https://fapi.binance.com/futures/data/openInterestHist?symbol=BTCUSDC&period=5m&limit=12",20,PositionChange.Parse,t);
  Task.Run(()=>Listen(t));
 }
 public void End(){stop.Cancel();}
 public static int CountRecent(List<long> samples,long now){
  samples.RemoveAll(x=>x<=now-60000);
  return samples.Count(x=>x<=now);
 }
 public int Shorts(long now){
  lock(sales){return online?CountRecent(buys,now):-1;}
 }
 public string Events(long now){
  lock(sales){
   if(!online)return "청산 연결 대기";
   int l=CountRecent(sales,now),s=CountRecent(buys,now);
   return Math.Min(60,Math.Max(0,(now-since)/1000))+"초  롱 "+l+"건 / 숏 "+s+"건"+(l>=3||s>=3?" · 반복":"");
  }
 }
 public static long Liquidation(string s,out bool buy){
  var msg=(Map)Read.Json(s);var o=(Map)msg["o"];
  buy=(string)o["S"]=="BUY";
  return (string)o["s"]=="BTCUSDC"&&(buy||(string)o["S"]=="SELL")&&Read.D(o["z"])>0?Convert.ToInt64(o["T"]):0;
 }
 public static long Sell(string s){
  bool buy;long t=Liquidation(s,out buy);return buy?0:t;
 }
 async Task Listen(CancellationToken token){
  while(!token.IsCancellationRequested){
   try{
    using(var sock=new ClientWebSocket())
    using(var c=CancellationTokenSource.CreateLinkedTokenSource(token)){
     c.CancelAfter(12000);await sock.ConnectAsync(new Uri("wss://fstream.binance.com/market/ws/btcusdc@forceOrder"),c.Token).ConfigureAwait(false);
     c.CancelAfter(Timeout.Infinite);
     lock(sales){sales.Clear();buys.Clear();since=Read.Now;online=true;}
     byte[] buf=new byte[16384];
     while(!token.IsCancellationRequested){
      WebSocketReceiveResult r;int n=0;
      do{
       r=await sock.ReceiveAsync(new ArraySegment<byte>(buf,n,buf.Length-n),c.Token).ConfigureAwait(false);
       n+=r.Count;if(r.MessageType!=WebSocketMessageType.Text||n>=buf.Length)throw new IOException();
      }while(!r.EndOfMessage);
      bool buy;
      long ts=Liquidation(Encoding.UTF8.GetString(buf,0,n),out buy);
      if(ts>0)lock(sales){
       var list=buy?buys:sales;
       CountRecent(list,Read.Now);
       if(!list.Contains(ts))list.Add(ts);
      }
     }
    }
   }catch(Exception){}finally{lock(sales)online=false;}
   try{await Task.Delay(15000,token).ConfigureAwait(false);}catch(OperationCanceledException){return;}
  }
 }
}
