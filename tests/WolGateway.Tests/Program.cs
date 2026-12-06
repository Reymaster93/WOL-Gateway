using WolGateway.Core;
using System.Net;
void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS: "+name);}
void Reject(Action action,string name){try{action();}catch(ArgumentException){Console.WriteLine("PASS: "+name);return;}catch(FormatException){Console.WriteLine("PASS: "+name);return;}throw new Exception("Expected rejection: "+name);}
var magic=Relay.Magic("02:01:02:03:04:05");
Check(magic.Length==102,"magic length");
Check(magic.Take(6).All(b=>b==255),"magic header");
Check(Enumerable.Range(0,16).All(i=>magic.Skip(6+i*6).Take(6).SequenceEqual(new byte[]{2,1,2,3,4,5})),"16 repeated MACs");
Check(magic.SequenceEqual(Relay.Magic("02-01-02-03-04-05")),"MAC formats");
Reject(()=>Relay.Magic("00:00:00:00:00:00"),"zero MAC");
Reject(()=>Relay.Magic("FF:FF:FF:FF:FF:FF"),"broadcast MAC");
Reject(()=>Relay.Magic("1234"),"short MAC");
Check(Relay.Allowed(IPAddress.Parse("192.0.2.12"),new[]{"192.0.2.0/24"}),"allowed LAN");
Check(!Relay.Allowed(IPAddress.Parse("198.51.100.12"),new[]{"192.0.2.0/24"}),"denied LAN");
Check(Relay.Allowed(IPAddress.Parse("100.64.0.5"),new[]{"100.64.0.5/32"}),"VPN host");
Check(!Relay.Allowed(IPAddress.Parse("100.64.0.6"),new[]{"100.64.0.5/32"}),"denied VPN host");
Check(Relay.Broadcast(IPAddress.Parse("192.0.2.2"),24).ToString()=="192.0.2.255","broadcast /24");
Check(Relay.Broadcast(IPAddress.Parse("192.0.2.65"),26).ToString()=="192.0.2.127","broadcast /26");
Reject(()=>Relay.Broadcast(IPAddress.Parse("192.0.2.2"),32),"no broadcast /32");
Reject(()=>Relay.Validate(new Configuration(new[]{"0.0.0.0/0"},Array.Empty<Target>())),"deny unrestricted source");
Reject(()=>Relay.Validate(new Configuration(Array.Empty<string>(),Array.Empty<Target>())),"deny empty allowlist");
Reject(()=>Relay.Validate(new Configuration(new[]{"192.0.2.0/24"},Array.Empty<Target>(),0)),"deny invalid port");
Check(!magic.SequenceEqual(magic.Concat(new byte[]{0})),"strict length matching");
