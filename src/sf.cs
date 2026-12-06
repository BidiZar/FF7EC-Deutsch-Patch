using System; using System.IO; using System.Text; using System.Collections.Generic;
// Minimal Unity SerializedFile (format 22) rewriter: replace raw bytes of objects, fix offsets.
public class SfObj { public long PathId, ByteStart; public uint ByteSize; public int TypeIdx; public int TableEntryPos; public byte[] Bytes; }
public class Sf {
  public byte[] Raw; public uint Version; public long DataOffset; public int MetaStart; public bool Big; public List<SfObj> Objs=new List<SfObj>();
  int p; byte[] b;
  int I32(){ int v = Big ? (b[p]<<24|b[p+1]<<16|b[p+2]<<8|b[p+3]) : BitConverter.ToInt32(b,p); p+=4; return v; }
  long I64(){ long v; if(Big){ v=0; for(int i=0;i<8;i++) v=(v<<8)|b[p+i]; } else v=BitConverter.ToInt64(b,p); p+=8; return v; }
  short I16(){ short v = Big ? (short)(b[p]<<8|b[p+1]) : BitConverter.ToInt16(b,p); p+=2; return v; }
  string CStr(){ int s=p; while(b[p]!=0) p++; var r=Encoding.UTF8.GetString(b,s,p-s); p++; return r; }
  static uint BE32(byte[] a,int o){ return (uint)(a[o]<<24|a[o+1]<<16|a[o+2]<<8|a[o+3]); }
  static long BE64(byte[] a,int o){ long v=0; for(int i=0;i<8;i++) v=(v<<8)|a[o+i]; return v; }
  public static Sf Read(byte[] raw){
    var s=new Sf(); s.Raw=raw; s.b=raw; s.Version=BE32(raw,8); if(s.Version<22) throw new Exception("sf ver "+s.Version);
    s.Big = raw[16]!=0; s.DataOffset=BE64(raw,0x20); s.p=0x30; s.MetaStart=0x30;
    s.CStr(); s.I32(); bool tt = s.b[s.p++]!=0;
    int typeCount=s.I32();
    for(int i=0;i<typeCount;i++){ int cls=s.I32(); s.p++; short sti=s.I16(); if(cls==114) s.p+=16; s.p+=16;
      if(tt){ int nc=s.I32(); int sbs=s.I32(); s.p+=nc*32+sbs; int dc=s.I32(); s.p+=dc*4; } }
    int oc=s.I32(); s.p=(s.p+3)&~3;
    for(int i=0;i<oc;i++){ var o=new SfObj(); o.TableEntryPos=s.p; o.PathId=s.I64(); o.ByteStart=s.I64(); o.ByteSize=(uint)s.I32(); o.TypeIdx=s.I32();
      o.Bytes=new byte[o.ByteSize]; Buffer.BlockCopy(raw,(int)(s.DataOffset+o.ByteStart),o.Bytes,0,(int)o.ByteSize); s.Objs.Add(o); }
    return s;
  }
  public byte[] Write(){
    // relayout objects in original order of ByteStart
    var order=new List<SfObj>(Objs); order.Sort((x,y)=>x.ByteStart.CompareTo(y.ByteStart));
    var data=new MemoryStream(); long pos=0;
    foreach(var o in order){ while(pos%8!=0){ data.WriteByte(0); pos++; } o.ByteStart=pos; o.ByteSize=(uint)o.Bytes.Length; data.Write(o.Bytes,0,o.Bytes.Length); pos+=o.Bytes.Length; }
    var head=new byte[DataOffset]; Buffer.BlockCopy(Raw,0,head,0,(int)DataOffset);
    foreach(var o in Objs){ int q=o.TableEntryPos+8; W64(head,q,o.ByteStart); W32(head,q+8,o.ByteSize); }
    var r=new byte[DataOffset+data.Length]; Buffer.BlockCopy(head,0,r,0,head.Length); var d=data.ToArray(); Buffer.BlockCopy(d,0,r,(int)DataOffset,d.Length);
    long fs=r.Length; for(int i=0;i<8;i++) r[0x18+i]=(byte)(fs>>(8*(7-i)));
    return r;
  }
  void W64(byte[] a,int o,long v){ if(Big){ for(int i=0;i<8;i++) a[o+i]=(byte)(v>>(8*(7-i))); } else { var t=BitConverter.GetBytes(v); Buffer.BlockCopy(t,0,a,o,8);} }
  void W32(byte[] a,int o,uint v){ if(Big){ for(int i=0;i<4;i++) a[o+i]=(byte)(v>>(8*(3-i))); } else { var t=BitConverter.GetBytes(v); Buffer.BlockCopy(t,0,a,o,4);} }
}
public static class TextAssetUtil {
  // TextAsset: string m_Name, string m_Script (each int32 len + bytes + align4). Returns null if not matching.
  public static string GetScript(byte[] o, out string name){
    name=null; if(o.Length<8) return null; int nl=BitConverter.ToInt32(o,0); if(nl<0||4+nl>o.Length) return null;
    name=Encoding.UTF8.GetString(o,4,nl); int p=(4+nl+3)&~3; if(p+4>o.Length) return null; int sl=BitConverter.ToInt32(o,p); if(sl<0||p+4+sl>o.Length) return null;
    int end=(p+4+sl+3)&~3; if(end!=o.Length) return null;
    return Encoding.UTF8.GetString(o,p+4,sl);
  }
  public static byte[] Build(string name, string script){
    var ms=new MemoryStream(); var w=new BinaryWriter(ms); var n=Encoding.UTF8.GetBytes(name); w.Write(n.Length); w.Write(n); while(ms.Position%4!=0) w.Write((byte)0);
    var s=Encoding.UTF8.GetBytes(script); w.Write(s.Length); w.Write(s); while(ms.Position%4!=0) w.Write((byte)0); return ms.ToArray();
  }
}
