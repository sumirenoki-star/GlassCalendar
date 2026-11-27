using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Three variance-matched box filters approximate a Gaussian in linear time.
// Sampling a padded region before filtering keeps window edges out of the image.
public static class WallpaperBlur {
 static int Clamp(int v,int n){return Math.Max(0,Math.Min(n-1,v));}
 static byte[] Read(Bitmap image){
  var data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  try{var bytes=new byte[image.Width*image.Height*4];for(int y=0;y<image.Height;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),bytes,y*image.Width*4,image.Width*4);return bytes;}finally{image.UnlockBits(data);}
 }
 static void Pass(byte[] src,byte[] dst,int w,int h,int radius,bool horizontal){
  int length=horizontal?w:h,lines=horizontal?h:w,step=horizontal?4:w*4,divisor=radius*2+1;
  for(int line=0;line<lines;line++){
   int origin=horizontal?line*w*4:line*4;
   for(int c=0;c<3;c++){
    int sum=0;for(int k=-radius;k<=radius;k++)sum+=src[origin+Clamp(k,length)*step+c];
    for(int p=0;p<length;p++){
     dst[origin+p*step+c]=(byte)((sum+divisor/2)/divisor);
     sum+=src[origin+Clamp(p+radius+1,length)*step+c]-src[origin+Clamp(p-radius,length)*step+c];
    }
   }
  }
 }
 public static Bitmap Render(Bitmap wallpaper,Rectangle crop,double sigma,double opacity,bool light){
  sigma=Math.Max(0,Math.Min(144,sigma));
  int lower=(int)Math.Floor(Math.Sqrt(4*sigma*sigma+1));if(lower%2==0)lower--;lower=Math.Max(1,lower);
  int upper=lower+2;
  int count=(int)Math.Round((12*sigma*sigma-3*lower*lower-12*lower-9)/(-4.0*lower-4));count=Math.Max(0,Math.Min(3,count));
  var radii=new int[3];int pad=2;for(int i=0;i<3;i++){radii[i]=((i<count?lower:upper)-1)/2;pad+=radii[i];}
  int w=crop.Width+pad*2,h=crop.Height+pad*2;
  byte[] source=Read(wallpaper),a=new byte[w*h*4],b=new byte[w*h*4];
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int from=(Clamp(crop.Y+y-pad,wallpaper.Height)*wallpaper.Width+Clamp(crop.X+x-pad,wallpaper.Width))*4,to=(y*w+x)*4;
   a[to]=source[from];a[to+1]=source[from+1];a[to+2]=source[from+2];
  }
  foreach(int r in radii)if(r>0){Pass(a,b,w,h,r,true);Pass(b,a,w,h,r,false);}
  var output=new byte[crop.Width*crop.Height*4];opacity=Math.Max(0,Math.Min(1,opacity));
  for(int y=0;y<crop.Height;y++)for(int x=0;x<crop.Width;x++){
   int from=((y+pad)*w+x+pad)*4,to=(y*crop.Width+x)*4;
   double lum=a[from+2]*.3086+a[from+1]*.6094+a[from]*.082;
   for(int c=0;c<3;c++){
    double saturated=Math.Max(0,Math.Min(255,lum+(a[from+c]-lum)*1.55));
    double tint=light?255:c==0?42:c==1?23:15;
    output[to+c]=(byte)Math.Round(saturated*(1-opacity)+tint*opacity);
   }output[to+3]=255;
  }
  var result=new Bitmap(crop.Width,crop.Height,PixelFormat.Format32bppArgb);
  var bits=result.LockBits(new Rectangle(0,0,result.Width,result.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
  try{for(int y=0;y<result.Height;y++)Marshal.Copy(output,y*result.Width*4,IntPtr.Add(bits.Scan0,y*bits.Stride),result.Width*4);}finally{result.UnlockBits(bits);}return result;
 }
}
