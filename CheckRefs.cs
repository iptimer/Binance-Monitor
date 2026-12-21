using System;
using System.Linq;
using Mono.Cecil;
class CheckRefs {
 static int Main(string[] args){
  var mod=ModuleDefinition.ReadModule(args[0]);
  var refs=mod.AssemblyReferences.ToDictionary(r=>r.Name,r=>ModuleDefinition.ReadModule(System.IO.Path.Combine(args[1],r.Name+".dll")));
  int bad=0,n=0;
  foreach(var t in mod.GetTypeReferences()){
   if(t.DeclaringType!=null)continue;
   if(t.Name.Contains("Queue"))Console.WriteLine(t.FullName+" => "+t.Scope.Name);
   if(refs[t.Scope.Name].GetType(t.FullName)==null){Console.WriteLine("Missing "+t.FullName+" in "+t.Scope.Name);bad++;}
   n++;
  }
  Console.WriteLine(n+" top-level types checked; unresolved "+bad);
  return bad==0?0:1;
 }
}
