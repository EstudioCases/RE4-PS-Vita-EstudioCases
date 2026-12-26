using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

namespace EstudioCases
{
    // Ilustración propia de la portada. Las capas se dibujan una vez al inicio.
    internal static class Landscape
    {
        static readonly Random rng = new Random(114);
        static SolidColorBrush Ink(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex)); }
        static void Shape(DrawingContext d, Brush color, string data)
        {
            d.DrawGeometry(color,null,Geometry.Parse(data));
        }
        static void Tree(DrawingContext d,Brush ink,double x,double y,double h)
        {
            var g=new StreamGeometry();
            using (var c=g.Open())
            {
                c.BeginFigure(new Point(x-h*.011,y),true,true);
                c.LineTo(new Point(x,y-h),true,false);
                c.LineTo(new Point(x+h*.011,y),true,false);
                for(double i=.03;i<.95;i+=.018+rng.NextDouble()*.024)
                {
                    double w=h*(.005+i*.19)*(.52+rng.NextDouble()*.46);
                    double top=y-h*(1-i);
                    foreach(int dir in new[]{-1,1})
                    {
                        w*=.8+rng.NextDouble()*.42;
                        c.BeginFigure(new Point(x,top-h*.025),true,true);
                        for (int j=1;j<=6;j++)
                            c.LineTo(new Point(x+w*dir*j/6,top+w*(j*.12+rng.NextDouble()*.22)),true,false);
                        for (int j=6;j>=1;j--)
                            c.LineTo(new Point(x+w*dir*j/6,top+w*(j*.12+rng.NextDouble()*.34)+h*.048),true,false);
                        c.LineTo(new Point(x,top+h*.047),true,false);
                    }
                }
            }
            d.DrawGeometry(ink,null,g);
        }
        static void Ridge(DrawingContext d,string color,double y,double size,double phase)
        {
            var ink=Ink(color);
            for(double x=-8;x<350;x+=2.2+size*.043)
            {
                double baseY=y+Math.Sin(x/69+phase)*18+Math.Sin(x/24+phase)*6;
                d.DrawRectangle(ink,null,new Rect(x-7,baseY,21,600));
                Tree(d,ink,x,baseY+2,size*(.4+rng.NextDouble()*.78));
            }
        }
        static void Branch(DrawingContext d,Brush ink,double x,double y,double a,double r,double w,int deep)
        {
            double angle=a+(.5-rng.NextDouble())*.38;
            double X=x+Math.Cos(angle)*r,Y=y+Math.Sin(angle)*r;
            d.DrawLine(new Pen(ink,w){StartLineCap=PenLineCap.Round, EndLineCap=PenLineCap.Round},new Point(x,y),new Point(X,Y));
            if(deep>0)
            {
                Branch(d,ink,X,Y,angle-.06,r*.79,w*.72,deep-1);
                Branch(d,ink,X,Y,angle+.42+rng.NextDouble()*.48,r*.68,w*.59,deep-1);
                if(deep%2==1)Branch(d,ink,X,Y,angle-.62,r*.58,w*.45,deep-1);
            }
        }
        static LinearGradientBrush Fade(string from,string to)
        {
            return new LinearGradientBrush(Ink(from).Color,Ink(to).Color,90);
        }
        public static ImageSource Draw()
        {
            var v=new DrawingVisual();
            var rect=new Rect(0,0,335,618);
            using(var d=v.RenderOpen())
            {
                d.PushTransform(new ScaleTransform(2,2));
                d.DrawRectangle(Fade("293131","BD976C"),null,rect);
                var light=new RadialGradientBrush(Ink("DDF8D199").Color,Ink("00F5D4A1").Color);
                d.DrawEllipse(light,null,new Point(186,267),209,221);
                d.DrawEllipse(Ink("FAEBD09B"),null,new Point(181,241),65,65);
                for(int i=0;i<80;i++)
                {
                    var p=new Point(rng.Next(-30,370),rng.Next(115,335));
                    d.DrawEllipse(new RadialGradientBrush(Ink("24413B32").Color,Ink("0046382F").Color),null,p,rng.Next(45,180),rng.Next(2,20));
                }
                Ridge(d,"989071",300,30,1);
                Ridge(d,"696854",327,47,3);
                Ridge(d,"464D40",369,74,1);
                var dark=Ink("272E27");
                Shape(d,dark,"M 105 376 L 105 339 124 322 130 322 130 290 127 290 138 252 149 290 146 290 146 313 168 313 192 337 188 337 188 373 Z M 199 380 L 199 350 218 326 255 326 275 348 269 348 269 380 Z M 56 376 L 56 355 78 333 101 355 101 376 Z");
                var pin=new Pen(dark,1.3);
                d.DrawLine(pin,new Point(138,241),new Point(138,262));
                d.DrawLine(pin,new Point(134,246),new Point(142,246));
                foreach(var x in new[]{135,140})d.DrawRectangle(Ink("BBBA905D"),null,new Rect(x,294,2.1,8));
                foreach(var x in new[]{120,164,170,215,221,248})d.DrawRectangle(Ink("BEE1AD64"),null,new Rect(x,348,3,5));
                for(int j=0;j<6;j++)
                {
                    d.PushTransform(new TranslateTransform(183+rng.Next(0,81),rng.Next(177,235)));
                    double s=.29+rng.NextDouble()*.55;
                    d.PushTransform(new ScaleTransform(s,s));
                    Shape(d,dark,"M -10 0 Q -6 -3 0 2 Q 5 -4 10 -3 Q 5 -1 0 5 Q -4 0 -10 0 Z");
                    d.Pop();d.Pop();
                }
                Ridge(d,"242A24",390,24,1.7);
                var black=Ink("151B17");
                for(int j=0;j<6;j++)
                {
                    Tree(d,black,rng.Next(-18,70),422,rng.Next(107,177));
                    Tree(d,black,rng.Next(276,365),422,rng.Next(108,192));
                }
                Branch(d,black,350,380,-1.62,109,14,7);
                Branch(d,black,349,337,-2.14,74,7.5,6);
                Branch(d,black,-19,383,-1.32,119,15,7);
                Branch(d,black,1,307,-1.18,65,6,6);
                d.DrawRectangle(Fade("00111715","FF111715"),null,new Rect(0,320,335,108));
                d.DrawRectangle(Ink("111715"),null,new Rect(0,428,335,190));
                d.DrawRectangle(Fade("FB101514","00101514"),null,new Rect(0,0,335,210));
                d.Pop();
            }
            int width=670,height=1236;
            var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bmp.Render(v);
            var b=new byte[width*height*4];
            bmp.CopyPixels(b,width*4,0);
            for(int i=0;i<b.Length;i+=4)
            {
                int grain=(rng.Next(0,11)+rng.Next(0,11)-10)*(b[i+1]>65?2:1);
                for(int j=0;j<3;j++) b[i+j]=(byte)Math.Max(0,Math.Min(255,b[i+j]+grain));
            }
            var image=BitmapSource.Create(width,height,192,192,PixelFormats.Pbgra32,null,b,width*4);
            image.Freeze(); return image;
        }
    }
}
