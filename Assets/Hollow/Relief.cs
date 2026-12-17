using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // A north-up relief print of the playable rectangle. Sample after Valley.Build so
    // shorelines, pass elevations and the finer harbour grid all use the physics surface.
    static class Relief
    {
        public const int West=-1300, South=-1800, Span=3600, Rise=4500;
        const int W=1440,H=1800;
        const float Step=2.5f;
        static float Grain(int x,int y){
            uint n=unchecked((uint)(x*74287+y*137221));
            n=unchecked((n^(n>>16))*0x7feb352dU);
            n=unchecked((n^(n>>15))*0x846ca68bU);
            return ((n^(n>>16))&65535)/65535f;
        }
        static Color Hue(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        public static Texture2D Draw(){
            var pixels=new Color32[W*H];
            var field=new float[(W+2)*(H+2)];
            var pine=Hue(0x233f38);var fen=Hue(0x567456);
            var hay=Hue(0xbba572);var moss=Hue(0x858954);
            var scree=Hue(0x827a64);var snow=Hue(0xe6dfc7);
            var shelf=Hue(0x437e79);var deep=Hue(0x10384a);
            var chalk=Hue(0xe9ce91);var trail=Hue(0xedbe73);
            System.Threading.Tasks.Parallel.For(0,H+2,j=>{
                for(int i=0;i<W+2;i++)field[j*(W+2)+i]=Valley.Height(West+Step*(i-.5f),South+Step*(j-.5f));
            });
            // Feather the edges of forest clearings across several tree crowns.
            const int cols=W/4, rows=H/4;
            var density=new float[rows*cols];
            System.Threading.Tasks.Parallel.For(0,rows,j=>{
                for(int i=0;i<cols;i++)density[j*cols+i]=Valley.Density(West+(i*4+2)*Step,South+(j*4+2)*Step);
            });
            var forest=new float[rows*cols];
            System.Threading.Tasks.Parallel.For(0,rows,j=>{
                for(int i=0;i<cols;i++){
                    float sum=0;
                    for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++)
                        sum+=(4-Abs(x))*(4-Abs(y))*density[Clamp(j+y,0,rows-1)*cols+Clamp(i+x,0,cols-1)];
                    forest[j*cols+i]=sum/256;
                }
            });
            System.Threading.Tasks.Parallel.For(0,H/4,row=>{
                for(int a=0;a<W;a+=4){
                    int start=row*cols+a/4, right=Min(start+1,row*cols+cols-1);
                    int up=row<rows-1?cols:0;
                    for(int j=row*4;j<row*4+4;j++)for(int i=a;i<a+4;i++){
                        int k=(j+1)*(W+2)+i+1;
                        float x=West+(i+.5f)*Step,z=South+(j+.5f)*Step;
                        float h=field[k],gx=(field[k+1]-field[k-1])*.2f,gz=(field[k+W+2]-field[k-W-2])*.2f;
                        float r=Grain(i,j), paper=Grain(i/2,j/2);
                        float grain=.93f+.115f*r+.052f*paper;
                        float path=Valley.Trail(x,z);
                        Color c;
                        if(h<0){
                            float depth=Clamp01(-h*.045f);
                            c=Color.Lerp(shelf,deep,Pow(depth,.58f));
                            float shoal=Abs(Repeat(-h*.38f,1)-.5f);
                            c+=Hue(0x2f5050)*((1-depth)*Clamp01(1-shoal*12)*.46f);
                            if(h> -1.15f)c=Color.Lerp(c,chalk,.4f);
                            grain=.95f+.06f*r+.053f*Grain(i/7,j);
                        }else{
                            float slope=Sqrt(gx*gx+gz*gz);
                            float shade=Clamp((gx-gz+.95f)/Sqrt(1+slope*slope),-.67f,1.5f);
                            float rough=Clamp01(slope*.59f+h*.0026f);
                            c=Color.Lerp(hay,moss,Clamp01(.24f+h*.005f+paper*.28f));
                            float u=(i-a)*.25f,v=(j%4)*.25f;
                            float cover=Lerp(Lerp(forest[start],forest[right],u),Lerp(forest[start+up],forest[right+up],u),v);
                            c=Color.Lerp(c,Color.Lerp(pine,fen,r),Clamp01((cover-.035f)*(.97f+.89f*paper)));
                            c=Color.Lerp(c,scree,rough*.86f);
                            c=Color.Lerp(c,snow,Clamp01((h-280)*.005f+.24f*paper-.31f*slope));
                            float line=Abs(Repeat(h/26+.5f,1)-.5f);
                            c*=grain*(.63f+.39f*shade)*(.84f+.16f*Clamp01(line*24));
                            if(h<1.25f)c=Color.Lerp(c,chalk,.43f);
                        }
                        if(path<7 && (h>0||Abs(z-Valley.MillZ)<4||Abs(z-Valley.NorthZ)<4||Abs(x+666)<11)){
                            c=Color.Lerp(c,path<3.4f?trail:Hue(0x62442c),Clamp01((7-path)*.43f)*.92f);
                        }
                        if(h<0)c*=grain;
                        c.a=1;pixels[j*W+i]=c;
                    }
                }
            });
            // Chart footprints are drawn in world metres so they resolve on zoom.
            void Block(float x,float z,float sx,float sz,int rgb){
                int x0=Clamp(FloorToInt((x-West-sx/2)/Step),0,W-1), y0=Clamp(FloorToInt((z-South-sz/2)/Step),0,H-1);
                int x1=Clamp(FloorToInt((x-West+sx/2)/Step),0,W-1), y1=Clamp(FloorToInt((z-South+sz/2)/Step),0,H-1);
                for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++)pixels[j*W+i]=Hue(rgb);
            }
            foreach(var lot in Ward.Lots){
                Block(lot.center.x,lot.center.z,7,7,0x4d3021);
                Block(lot.center.x-1,lot.center.z+1,4,4,0xb46c43);
            }
            foreach(float z in new[]{-16,0,16,40})Block(10,z,23,3,0xc09757);
            Block(-1,69,5,54,0xc09757);Block(11,69,5,54,0xc09757);
            Block(5,93,12,5,0xc09757);
            var t=new Texture2D(W,H,TextureFormat.RGBA32,true,false){name="Great Lake relief",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            t.SetPixels32(pixels);t.Apply(true,true);return t;
        }
    }
}
