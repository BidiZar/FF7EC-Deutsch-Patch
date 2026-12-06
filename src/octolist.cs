using System; using System.IO; using System.Text; using System.Collections.Generic;
public class OctoEntry { public int Id; public string Name, Md5; public long Size; public uint Crc; public string FilePath; }
public static class OctoList {
  static ulong V(byte[] b, ref int p){ ulong r=0; int s=0; while(true){ byte x=b[p++]; r|=(ulong)(x&0x7f)<<s; if(x<0x80) break; s+=7; } return r; }
  public static List<OctoEntry> Load(string listFile, string octoRoot){
    var b=File.ReadAllBytes(listFile); var res=new List<OctoEntry>(); int p=0;
    while(p<b.Length){
      ulong key=V(b,ref p); int f=(int)(key>>3), wt=(int)(key&7);
      if(wt==0){ V(b,ref p); continue; }
      if(wt!=2) throw new Exception("wt"+wt);
      int l=(int)V(b,ref p); int end=p+l;
      if(f==2){ var e=new OctoEntry(); int q=p;
        while(q<end){ ulong k=V(b,ref q); int ff=(int)(k>>3), w=(int)(k&7);
          if(w==0){ ulong v=V(b,ref q); if(ff==1) e.Id=(int)v; else if(ff==4) e.Size=(long)v; else if(ff==5) e.Crc=(uint)v; }
          else if(w==2){ int ll=(int)V(b,ref q); string s=Encoding.UTF8.GetString(b,q,ll); if(ff==3) e.Name=s; else if(ff==10) e.Md5=s; q+=ll; }
          else if(w==5) q+=4; else if(w==1) q+=8; }
        string hex=""; foreach(char c in "A"+e.Id) hex+=((int)c).ToString("x2");
        e.FilePath=Path.Combine(octoRoot, (e.Id%10).ToString(), hex, e.Md5??"");
        res.Add(e); }
      p=end;
    }
    return res;
  }
}
