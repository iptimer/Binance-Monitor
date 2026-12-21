using System;
using System.Net;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Map=System.Collections.Generic.Dictionary<string,object>;

public partial class Tape {
 long firstId,nextAttempt;
 // Do not block websocket reception. Only contiguous, older aggregate IDs can join.
 public void Preload(bool spot,CancellationToken token){
  lock(ring){
   if(firstId<=1000||Read.Now<nextAttempt||last-first>=302000)return;
   nextAttempt=Read.Now+180000;
  }
  Task.Run(()=>LoadEarlier(spot,token),token);
 }
 void LoadEarlier(bool spot,CancellationToken token){
  string path=spot?"https://api.binance.com/api/v3/aggTrades":"https://fapi.binance.com/fapi/v1/aggTrades";
  try{
   for(int i=0;i<3&&!token.IsCancellationRequested;i++){
    long target;
    lock(ring){if(firstId<=1000||last-first>=302000)return;target=firstId;}
    var req=(HttpWebRequest)WebRequest.Create(path+"?symbol=BTCUSDC&limit=1000&fromId="+(target-1000));
    req.Timeout=7000;req.ReadWriteTimeout=7000;req.UserAgent="BTCMarketMonitor/2.9.0";
    req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
    string raw;
    using(token.Register(req.Abort))
    using(var response=req.GetResponse())
    using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8))raw=reader.ReadToEnd();
    if(token.IsCancellationRequested||!Prepend(raw,target))return;
   }
  }catch(WebException ex){if(ex.Response!=null)ex.Response.Dispose();}
   catch(Exception){/* Live-only collection continues if history cannot be joined. */}
 }
 public bool Prepend(string json,long target){
  // Validate outside the lock. Stop at the newest gap when joining.
  var rows=((object[])Read.Json(json)).Cast<Map>().Select(m=>new {
   Id=Convert.ToInt64(m["a"]),Time=Convert.ToInt64(m["T"]),Price=Read.D(m["p"]),Qty=Read.D(m["q"]),Buy=!(bool)m["m"]
  }).ToArray();
  if(rows.Length==0||rows.Length>1000)return false;
  for(int i=0;i<rows.Length;i++){
   var tick=rows[i];
   if(tick.Id!=target-rows.Length+i||tick.Price<=0||tick.Qty<=0||tick.Time<=0)return false;
   if(i>0&&rows[i-1].Time>tick.Time)return false;
  }
  lock(ring){
   if(firstId!=target||first==0||rows.Last().Time>first)return false;
   for(int i=rows.Length-1;i>=0;i--){
    var tick=rows[i];
    if(first-tick.Time>30000||last-tick.Time>350000)return false;
    long sec=tick.Time/1000,idx=sec%ring.Length;
    var cell=ring[idx];
    if(cell==null||cell.Sec!=sec)cell=ring[idx]=new Cell{Sec=sec,C=tick.Price,H=tick.Price,L=tick.Price};
    cell.O=tick.Price;cell.H=Math.Max(cell.H,tick.Price);cell.L=Math.Min(cell.L,tick.Price);
    if(tick.Buy)cell.B+=tick.Qty;else cell.S+=tick.Qty;
    firstId=tick.Id;first=tick.Time;
    if(last-first>=302000)return true;
   }
   return true;
  }
 }
}
