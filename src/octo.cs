using System; using System.IO; using System.Text;
public static class Octo {
  public static byte[] Mask(string mask){
    int n=mask.Length, L=n*2; var o=new byte[L]; int i=0,k=L-1;
    for(int j=0;j<n;j++){ o[i]=(byte)mask[j]; i+=2; o[k]=(byte)mask[j]; k-=2; }
    int s=0xab; for(int a=0;a<L;a++) s=(((s&1)<<7)|(s>>1))^o[a];
    for(int b=0;b<L;b++) o[b]=(byte)(o[b]^(byte)s);
    return o;
  }
  public static byte[] Decode(byte[] buf, string name, long len){
    var m=Mask(name); var r=(byte[])buf.Clone(); long n=Math.Min(len,buf.Length);
    for(long i=0;i<n;i++) r[i]=(byte)(buf[i]^m[i%m.Length]);
    r[0]=0x55; return r;
  }
}
