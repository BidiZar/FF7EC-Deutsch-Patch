using System; using System.IO; using System.Text; using System.Collections.Generic;
// LZ4 block encoder (hash chain, lazy matching) + UnityFS writer that hits an exact file size.
public static class Lz4Enc {
  const int MINMATCH=4, LASTLITERALS=5, MFLIMIT=12, MAXDIST=65535;
  public static byte[] Compress(byte[] src, int maxAttempts){
    int n=src.Length; var o=new MemoryStream(n/2+16);
    if(n<MFLIMIT+1){ EmitLast(o,src,0,n); return o.ToArray(); }
    int HB=16, HS=1<<HB; var head=new int[HS]; for(int i=0;i<HS;i++) head[i]=-1; var chain=new int[n];
    Func<int,int> H=p=>(int)(((uint)(src[p]|src[p+1]<<8|src[p+2]<<16|src[p+3]<<24)*2654435761u)>>(32-HB));
    int ins=0; int anchor=0; int limit=n-MFLIMIT;
    Action<int> Insert=upto=>{ while(ins<upto){ int h=H(ins); chain[ins]=head[h]; head[h]=ins; ins++; } };
    Func<int,int[]> Find=p=>{ Insert(p); int best=0, bo=0; int h=H(p); int c=head[h]; int att=maxAttempts; int maxLen=n-LASTLITERALS-p;
      while(c>=0 && p-c<=MAXDIST && att-->0){ if(c<p && src[c+best]==src[p+best]){ int l=0; while(l<maxLen && src[c+l]==src[p+l]) l++; if(l>best){best=l;bo=p-c; if(l>=maxLen) break;} } c=chain[c]; }
      return best>=MINMATCH? new int[]{best,bo} : null; };
    int ip=0;
    while(ip<limit){
      var m=Find(ip); if(m==null){ ip++; continue; }
      // lazy: check next position
      if(ip+1<limit){ var m2=Find(ip+1); if(m2!=null && m2[0]>m[0]+1){ ip++; m=m2; } }
      int ml=m[0]; if(ip+ml>n-LASTLITERALS) ml=n-LASTLITERALS-ip; if(ml<MINMATCH){ ip++; continue; }
      EmitSeq(o,src,anchor,ip-anchor,m[1],ml); ip+=ml; anchor=ip;
    }
    EmitLast(o,src,anchor,n-anchor); return o.ToArray();
  }
  static void Len(MemoryStream o,int v){ while(v>=255){ o.WriteByte(255); v-=255; } o.WriteByte((byte)v); }
  static void EmitSeq(MemoryStream o,byte[] s,int lp,int ll,int off,int ml){
    int m=ml-MINMATCH; o.WriteByte((byte)((Math.Min(ll,15)<<4)|Math.Min(m,15))); if(ll>=15) Len(o,ll-15);
    o.Write(s,lp,ll); o.WriteByte((byte)off); o.WriteByte((byte)(off>>8)); if(m>=15) Len(o,m-15); }
  static void EmitLast(MemoryStream o,byte[] s,int lp,int ll){ o.WriteByte((byte)(Math.Min(ll,15)<<4)); if(ll>=15) Len(o,ll-15); o.Write(s,lp,ll); }
}
public static class UfsSized {
  // Builds a UnityFS bundle (LZ4HC blocks, uncompressed blocks-info) of exactly targetSize bytes.
  // Returns null if the content does not fit.
  public static byte[] Write(Ufs u, int targetSize){
    int blk=0x20000; var blocks=new List<byte[]>(); var usz=new List<int>();
    for(int off=0; off<u.Data.Length || blocks.Count==0; off+=blk){ int sz=Math.Min(blk,u.Data.Length-off); var part=new byte[sz]; Buffer.BlockCopy(u.Data,off,part,0,sz);
      var c=Lz4Enc.Compress(part,4096); var chk=Ufs.Lz4Raw(c,0,c.Length,sz); for(int i=0;i<sz;i++) if(chk[i]!=part[i]) throw new Exception("lz4 roundtrip");
      blocks.Add(c); usz.Add(sz); if(sz==0) break; }
    byte[] r=Build(u,blocks,usz,0,false);
    int slack=targetSize-r.Length; if(slack<0) return null;
    if(slack==0) return r;
    // add an uncompressed padding block (not covered by any node)
    byte[] r2=Build(u,blocks,usz,0,true); int pad=targetSize-r2.Length;
    if(pad<0) return null; // slack smaller than one block entry
    var r3=Build(u,blocks,usz,pad,true); if(r3.Length!=targetSize) throw new Exception("size calc"); return r3;
  }
  // single LZMA block: lzmaAlone = output of "xz --format=lzma" (13-byte header: 5 props + 8 size)
  public static byte[] WriteLzma(Ufs u, byte[] lzmaAlone, int targetSize){
    var blk=new byte[lzmaAlone.Length-8]; Buffer.BlockCopy(lzmaAlone,0,blk,0,5); Buffer.BlockCopy(lzmaAlone,13,blk,5,lzmaAlone.Length-13);
    var blocks=new List<byte[]>{blk}; var usz=new List<int>{u.Data.Length};
    var r=Build(u,blocks,usz,0,false,1); if(r.Length==targetSize) return r;
    var r2=Build(u,blocks,usz,0,true,1); int pad=targetSize-r2.Length; if(pad<0) return null;
    var r3=Build(u,blocks,usz,pad,true,1); if(r3.Length!=targetSize) throw new Exception("size calc"); return r3;
  }
  static byte[] Build(Ufs u, List<byte[]> blocks, List<int> usz, int pad, bool withPad, byte comp=3){
    var bi=new MemoryStream(); var w=new BinaryWriter(bi);
    Action<uint> W32=v=>{ w.Write((byte)(v>>24)); w.Write((byte)(v>>16)); w.Write((byte)(v>>8)); w.Write((byte)v); };
    Action<long> W64=v=>{ for(int i=7;i>=0;i--) w.Write((byte)(v>>(8*i))); };
    w.Write(new byte[16]); W32((uint)(blocks.Count+(withPad?1:0)));
    for(int i=0;i<blocks.Count;i++){ W32((uint)usz[i]); W32((uint)blocks[i].Length); w.Write((byte)0); w.Write(comp); }
    if(withPad){ W32((uint)pad); W32((uint)pad); w.Write((byte)0); w.Write((byte)0); }
    W32((uint)u.Nodes.Count); foreach(var n in u.Nodes){ W64(n.Offset); W64(n.Size); W32(n.Flags); w.Write(Encoding.UTF8.GetBytes(n.Path)); w.Write((byte)0); }
    var biB=bi.ToArray();
    var o=new MemoryStream(); var ow=new BinaryWriter(o);
    Action<string> WS=s=>{ ow.Write(Encoding.UTF8.GetBytes(s)); ow.Write((byte)0); };
    Action<uint> O32=v=>{ ow.Write((byte)(v>>24)); ow.Write((byte)(v>>16)); ow.Write((byte)(v>>8)); ow.Write((byte)v); };
    WS("UnityFS"); O32(u.FormatVer); WS(u.UnityVer); WS(u.UnityRev);
    long sizePos=o.Position; ow.Write(new byte[8]); O32((uint)biB.Length); O32((uint)biB.Length); O32(0x40);
    if(u.FormatVer>=7) while(o.Position%16!=0) ow.Write((byte)0);
    ow.Write(biB); foreach(var b in blocks) ow.Write(b); if(withPad) ow.Write(new byte[pad]);
    var r=o.ToArray(); long tot=r.Length; for(int i=0;i<8;i++) r[sizePos+i]=(byte)(tot>>(8*(7-i)));
    return r;
  }
}
