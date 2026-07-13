using System.Diagnostics;
using System.Drawing;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Space {

    public partial class MainWindow : Window {

        public class LightRay {
            public int posx { get; set; }
            public int posy { get; set; }
            public int thik { get; set; }
            
            public double vx=12.5,vy=0.5;
            public double ax=12.5,ay=0.5;

            public bool isActive = false;

            public MainWindow Mw;
            public List<(int xpoint,int ypoint)> dh = new List<(int xpoint,int ypoint)>();

            public LightRay (MainWindow mw,int px, int py,int tk) {
                this.posx = px;
                this.posy = py;
                this.thik = tk;
                this.Mw = mw;
                dh.Add((px,py));
                isActive=true;
            }

            public void RenderMe() {
                try {
                    Mw.bitmap.Lock ();
                    (int xpoint, int ypoint) last = dh[0];
                    for(int i=1;i<dh.Count;i++) {
                        int endx= dh[i].xpoint;
                        int endy= dh[i].ypoint;
                        byte clr = Mw.RadialColor(0, dh.Count, i);
                        Mw.DrawLine(last.xpoint,last.ypoint,endx,endy,2,clr);
                        last=dh[i];
                    }
                } 
                finally { Mw.bitmap.Unlock (); }
            }
        }

        public class BlackHole {
            public double Mass { get; set; }
            public int posx { get; set; }
            public int posy { get; set; }
            public int r1 { get; set; }
            public int r2 { get; set; }

            public double b { get; set; } = 10;
            public double a { get; set; } = 20;
            public double N { get; set; } = 15;

            public MainWindow Mw;

            public BlackHole (MainWindow window,double M, int x, int y, int r1, int r2) {
                this.Mass = M;
                this.posx = x;
                this.posy = y;
                this.r1 = r1;
                this.r2 = r2;
                this.Mw=window;
            }

            public void RenderMe() {
                try {
                    Mw.bitmap.Lock ();
                    int maxRadius = (int)(this.a + this.b * (2 * Math.PI));
                    for (int n = 0; n <= this.N; n++) {
                        for (double degree = 0; degree <= 360; degree += 0.25) {
                            double theta = Math.PI * degree / 180;
                            double phi = n * (2 * Math.PI / this.N);
                            int rv = (int)(this.a + this.b * theta);
                            int xp = (int)(rv * Math.Cos (theta + phi))+Mw.random.Next(0,3);
                            int yp = (int)(rv * Math.Sin (theta + phi))+Mw.random.Next(0,3);
                            byte clr = Mw.RadialColor (0,maxRadius,rv);
                            Mw.SetPixel(this.posx+xp,this.posy-yp,clr);
                        }
                    }
                }
                finally { Mw.bitmap.Unlock (); }
                Mw.FillCircle (this.posx, this.posy, 0, this.r1, 0, false);
                Mw.FillCircle (this.posx, this.posy, this.r1, this.r1 + this.r2, 255, true);
            }
        }

        public nint pbase;
        public int stride;

        public WriteableBitmap bitmap;
        public Random random;

        public int width = 800;
        public int height = 600;

        public double dt = 1;
        public List<LightRay> Lrays = new List<LightRay>();

        public MainWindow () {
            InitializeComponent ();

            bitmap = new WriteableBitmap (width, height, 96, 96, PixelFormats.Gray8, null);
            stride = bitmap.BackBufferStride;
            pbase = bitmap.BackBuffer;

            random = new Random ();
            img.Source = bitmap;

            BlackHole b = new BlackHole (this, 200, width / 2, height / 2, 55, 10);
            
            for(int i=1;i<=30;i++)
            {
                LightRay l = new LightRay(this,50,height-(i*20), 3);
                Lrays.Add(l);
            }

            DispatcherTimer timer = new DispatcherTimer ();
            timer.Interval = TimeSpan.FromMilliseconds (36);

            timer.Tick += (sender, e) => {
                try {
                    
                    bitmap.Lock ();
                    ClearScreen ();

                    foreach (var lr in Lrays)
                    {
                        double delx = b.posx - lr.posx;
                        double dely = b.posy - lr.posy;
                        double dist = Math.Sqrt(delx * delx + dely * dely);

                        if (lr.isActive)
                        {
                            lr.ax = (150 * b.Mass * delx) / Math.Pow(dist, 3);
                            lr.ay = (150 * b.Mass * dely) / Math.Pow(dist, 3);

                            lr.vx += lr.ax * dt;
                            lr.vy += lr.ay * dt;

                            lr.posx += (int)(lr.vx * dt);
                            lr.posy += (int)(lr.vy * dt);

                            if (EulerDist(b, lr) > (b.r1 + b.r2 + 20) && (0 < lr.posx && lr.posx < width)
                                     && (0 < lr.posy && lr.posy < Height))
                            {
                                lr.dh.Add((lr.posx, lr.posy));
                            }
                            else
                            {
                                lr.isActive = false;
                            }
                        }

                        lr.RenderMe();
                    }
                    b.RenderMe();
                    bitmap.AddDirtyRect (new Int32Rect (0, 0, bitmap.PixelWidth, bitmap.PixelHeight));
                } 
                finally {
                    bitmap.Unlock ();
                }

            };

            timer.Start ();
        }

        byte RadialColor(int start,int end,int current) {
            double range = end - start;
            if (range == 0) return 0;
            double prange = (current - start) / range;
            return (byte)(255*prange);
        }

        double EulerDist(BlackHole Bh,LightRay Ln) {
            return Math.Sqrt(Math.Pow(Bh.posx-Ln.posx,2)+Math.Pow(Bh.posy-Ln.posy,2));
        }

        public void DrawLine (int x0, int y0, int x1, int y1,int thick,byte color) {
            int dx = Math.Abs (x1 - x0);
            int dy = Math.Abs (y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true) {
                for(int tx=-thick/2;tx<=thick/2;tx++) {
                    for (int ty=-thick/2;ty<=thick/2;ty++) {
                        SetPixel(x0+tx, y0+ty, color);
                    }
                }

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy) {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx) {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        void FillCircle(int cx,int cy,int rstart,int rend,byte color,bool grad) {
            for(double r=rstart;r<=rend;r+=0.25) {
                for(double degrees = 0; degrees<=360; degrees += 0.50) {
                    int xp = cx + (int)(r*Math.Cos(degrees));
                    int yp = cy - (int)(r*Math.Sin(degrees));
                    if(grad) { 
                        byte cr=RadialColor(rstart, rend,(int)r);
                        SetPixel(xp,yp,cr);
                    } 
                    else { 
                        SetPixel(xp,yp,color);
                    }
                }
            }
        }

        void ClearScreen() {
            try {
                bitmap.Lock();
                for (int x = 0; x < bitmap.PixelWidth; x++) {
                    for (int y = 0; y < bitmap.PixelHeight; y++) {
                        SetPixel(x, y, 0);
                    }
                }
                bitmap.AddDirtyRect(new Int32Rect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight));
            } 
            finally {
                bitmap.Unlock ();
            }

        }

        void SetPixel(int xp, int yp, byte color) {
            if (xp >= 0 && xp < bitmap.PixelWidth && yp >= 0 && yp < bitmap.PixelHeight) {
                unsafe {
                    var ptr = (byte*)pbase + (yp * stride) + xp;
                    *ptr = color;
                }
            }
        }
    }
}