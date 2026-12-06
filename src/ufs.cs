using System; using System.IO; using System.Text; using System.Collections.Generic;
public class UfsNode { public long Offset, Size; public uint Flags; public string Path; }
public class Ufs {
  public string UnityVer, UnityRev; public uint FormatVer, Flags; public byte[] Data; public List<UfsNode> Nodes=new List<UfsNode>();
  static uint U32(byte[] b,ref int p){ uint v=(uint)(b[p]<<24|b[p+1]<<16|b[p+2]<<8|b[p+3]); p+=4; return v; }
  static long I64(byte[] b,ref int p){ long v=0; for(int i=0;i<8;i++) v=(v<<8)|b[p+i]; p+=8; return v; }
  static ushort U16(byte[] b,ref int p){ ushort v=(ushort)(b[p]<<8|b[p+1]); p+=2; return v; }
  static string CStr(byte[] b,ref int p){ int s=p; while(b[p]!=0) p++; var r=Encoding.UTF8.GetString(b,s,p-s); p++; return r; }
  public static byte[] Lz4Raw(byte[] s,int p,int n,int outLen){
    var o=new byte[outLen]; int op=0; int e=p+n;
    while(p<e){ int t=s[p++]; int ll=t>>4; if(ll==15){int x; do{x=s[p++]; ll+=x;}while(x==255);}
      Buffer.BlockCopy(s,p,o,op,ll); p+=ll; op+=ll; if(p>=e) break;
      int off=s[p]|(s[p+1]<<8); p+=2; int ml=t&15; if(ml==15){int x; do{x=s[p++]; ml+=x;}while(x==255);} ml+=4;
      int st=op-off; for(int i=0;i<ml;i++) o[op++]=o[st+i]; }
    return o;
  }
  public static Ufs Read(byte[] b){
    var u=new Ufs(); int p=0; var sig=CStr(b,ref p); if(sig!="UnityFS") throw new Exception("not UnityFS: "+sig);
    u.FormatVer=U32(b,ref p); u.UnityVer=CStr(b,ref p); u.UnityRev=CStr(b,ref p);
    long size=I64(b,ref p); int cbi=(int)U32(b,ref p); int ubi=(int)U32(b,ref p); u.Flags=U32(b,ref p);
    if(u.FormatVer>=7) p=(p+15)&~15;
    int biPos = (u.Flags&0x80)!=0 ? b.Length-cbi : p;
    byte[] bi; int comp=(int)(u.Flags&0x3f);
    if(comp==0) { bi=new byte[ubi]; Buffer.BlockCopy(b,biPos,bi,0,ubi);} else if(comp==2||comp==3) bi=Lz4Raw(b,biPos,cbi,ubi); else throw new Exception("blocksinfo comp "+comp);
    if((u.Flags&0x80)==0) p+=cbi;
    if((u.Flags&0x200)!=0) p=(p+15)&~15;
    int q=16; int bc=(int)U32(bi,ref q); var ms=new MemoryStream();
    for(int i=0;i<bc;i++){ int us=(int)U32(bi,ref q); int cs=(int)U32(bi,ref q); ushort fl=U16(bi,ref q); int c=fl&0x3f;
      if(c==0) ms.Write(b,p,cs); else if(c==2||c==3){ var d=Lz4Raw(b,p,cs,us); ms.Write(d,0,d.Length);} else throw new Exception("block comp "+c);
      p+=cs; }
    u.Data=ms.ToArray();
    int nc=(int)U32(bi,ref q); for(int i=0;i<nc;i++){ var n=new UfsNode(); n.Offset=I64(bi,ref q); n.Size=I64(bi,ref q); n.Flags=U32(bi,ref q); n.Path=CStr(bi,ref q); u.Nodes.Add(n); }
    return u;
  }
  // writes an uncompressed UnityFS bundle with the given node data
  public byte[] Write(){
    var bi=new MemoryStream(); var w=new BinaryWriter(bi);
    Action<uint> W32=v=>{ w.Write((byte)(v>>24)); w.Write((byte)(v>>16)); w.Write((byte)(v>>8)); w.Write((byte)v); };
    Action<long> W64=v=>{ for(int i=7;i>=0;i--) w.Write((byte)(v>>(8*i))); };
    w.Write(new byte[16]);
    // split data into blocks of <= 128KB, uncompressed
    int blk=0x20000; int nb=(Data.Length+blk-1)/blk; if(nb==0) nb=1; W32((uint)nb);
    for(int i=0;i<nb;i++){ int sz=Math.Min(blk,Data.Length-i*blk); W32((uint)sz); W32((uint)sz); w.Write((byte)0); w.Write((byte)0); }
    W32((uint)Nodes.Count); foreach(var n in Nodes){ W64(n.Offset); W64(n.Size); W32(n.Flags); w.Write(Encoding.UTF8.GetBytes(n.Path)); w.Write((byte)0); }
    var biB=bi.ToArray();
    var o=new MemoryStream(); var ow=new BinaryWriter(o);
    Action<string> WS=s=>{ ow.Write(Encoding.UTF8.GetBytes(s)); ow.Write((byte)0); };
    Action<uint> O32=v=>{ ow.Write((byte)(v>>24)); ow.Write((byte)(v>>16)); ow.Write((byte)(v>>8)); ow.Write((byte)v); };
    WS("UnityFS"); O32(FormatVer); WS(UnityVer); WS(UnityRev);
    long sizePos=o.Position; ow.Write(new byte[8]); O32((uint)biB.Length); O32((uint)biB.Length); O32(0x40); // flags: blocksinfo+dir combined, no compression
    if(FormatVer>=7) while(o.Position%16!=0) ow.Write((byte)0);
    ow.Write(biB); ow.Write(Data);
    var r=o.ToArray(); long tot=r.Length; for(int i=0;i<8;i++) r[sizePos+i]=(byte)(tot>>(8*(7-i)));
    return r;
  }
}
