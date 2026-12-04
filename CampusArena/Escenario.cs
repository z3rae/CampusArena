using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// La escena se dibuja en una resolución baja y se amplía con píxeles nítidos.
internal enum Desenlace { Ninguno, Explosion, Huida }

internal sealed class Escenario : Control
{
    public int Fase, Impacto, Direccion, Cuadro;
    public const int FotogramasAtaque = 18;
    public const int FotogramasFinal = 23;
    public Desenlace Final;
    public int PasoFinal;
    public bool UsarLibro;
    public float Evolucion = 1f;
    private readonly Bitmap lienzo = new Bitmap(420, 112);
    private Bitmap paisaje;
    private int fasePaisaje = -1;

    private static readonly string[] Alumno = {
        "      11111    ", "    113333311  ", "   13333343331 ", "   13344444111 ",
        "   1155552151  ", "    155552551  ", "     1555551   ", "    11655111   ",
        "   1221662211  ", "  177122622211 ", "  177121222251 ", "  177121222251 ",
        "   1112222211  ", "     1888881   ", "     1881881   ", "    144114441  " };
    private static readonly string[] Carrera = CarreraAlterna();
    private static string[] CarreraAlterna()
    {
        var filas=(string[])Alumno.Clone();
        filas[13]="     1888881   ";
        filas[14]="   1881   1881 ";
        filas[15]="  1441     1441";
        return filas;
    }
    private static readonly string[] Microbio = {
        "    hh       hh    ", "    hd  hhh  dh    ", " hh  hdddddddh  hh ", " hdhddbbbbbbbddhdh ",
        "  hdbbllbbbbbbb dh ", "  dbbllbbbbbbbbb d ", "hddbbbbbbbbbbbbbddh", "hdbbbhwwbbhwwbbbbdh",
        " dbbbhhhbbhhhbbbbd ", " dbbbbbbbbbbbbbbbd ", "hddbbbbbhhhbbbbbddh", " hd bbbblhlbbbb dh ",
        "  hddbbbbbbbbbddh  ", "  hd ddbbbbbdd dh  ", " hh   hdddddh   hh ", "     hd  h  dh     " };
    private static readonly string[] Cielos = {"#ABD9B5","#F5BD86","#A79CBC"};
    private static readonly string[] Horizonte = {"#729E94","#C08878","#766983"};
    private static readonly string[] Edificios = {"#477672","#936C67","#564F69"};
    private static readonly string[] Suelo = {"#93B88C","#CE9A72","#93788A"};
    private static readonly string[] Luz = {"#D9F1AF","#FFDA8A","#FFC4A4"};
    private static readonly string[] Cuerpo = {"#6DB84A","#F19636","#E05C5E"};
    private static readonly string[] Sombra = {"#398552","#B15C30","#9F3E57"};
    private static readonly string[] Reflejo = {"#BEED7C","#FFD384","#FFA19B"};
    private static Color Tinta(string hex) { return ColorTranslator.FromHtml(hex); }

    public Escenario() { DoubleBuffered = true; ResizeRedraw = true; }
    private static void Bloque(Graphics g, string color, int x,int y,int w,int h)
    {
        using (var b=new SolidBrush(Tinta(color))) g.FillRectangle(b,x,y,w,h);
    }
    private static void Ovalo(Graphics g,string color,int x,int y,int w,int h)
    {
        using (var b=new SolidBrush(Tinta(color))) g.FillEllipse(b,x,y,w,h);
    }
    private static void Nube(Graphics g,int x,int y,string tono)
    {
        Bloque(g,tono,x,y,30,3); Bloque(g,tono,x+6,y-3,18,3); Bloque(g,tono,x+12,y-5,8,2);
    }
    private Bitmap DibujarFondo(int f)
    {
        var fondo=new Bitmap(420,112);
        using(var g=Graphics.FromImage(fondo)) {
            g.Clear(Tinta(Cielos[f]));
            Ovalo(g,Luz[f],302,8+f*3,22,22);
            Nube(g,43,17,Horizonte[f]); Nube(g,158,10,Luz[f]); Nube(g,347,27,Luz[f]);
            for(int i=0;i<12;i++) {
                int y=44+(i*13)%18;
                Bloque(g,Horizonte[f],i*39-7,y,32,75-y);
            }
            // Aulas, biblioteca y observatorio del campus.
            for(int i=0;i<5;i++) {
                int x=i*98-23, y=53+(i%3)*4;
                Bloque(g,Edificios[f],x,y,76,25);
                Bloque(g,Horizonte[f],x-2,y-2,80,3);
                for(int j=0;j<8;j++) Bloque(g,Luz[f],x+4+j*9,y+5,4,3);
            }
            Ovalo(g,Edificios[f],187,39,28,26);
            Bloque(g,Edificios[f],185,52,32,19);
            Bloque(g,Luz[f],200,32,1,9);
            Bloque(g,Luz[f],200,32,7,3);
            Bloque(g,Suelo[f],0,73,420,39);
            for(int i=0;i<55;i++) Bloque(g,Horizonte[f],(i*53)%420,76+(i*7)%35,3+i%3,1);
            Plataforma(g,50,87,104,16,f); Plataforma(g,264,71,99,14,f);
        }
        return fondo;
    }
    private static void Plataforma(Graphics g,int x,int y,int w,int h,int f)
    {
        Ovalo(g,Edificios[f],x,y+3,w,h); Ovalo(g,Luz[f],x,y,w,h);
        Ovalo(g,Suelo[f],x+4,y+2,w-8,h-5);
    }
    private static void Sprite(Graphics g,string[] dibujo,string claves,string[] colores,int x,int y,int escala)
    {
        for(int n=0;n<claves.Length;n++) {
            using(var b=new SolidBrush(Tinta(colores[n])))
                for(int fila=0;fila<dibujo.Length;fila++)
                    for(int col=0;col<dibujo[fila].Length;col++)
                        if(dibujo[fila][col]==claves[n])
                            g.FillRectangle(b,x+col*escala,y+fila*escala,escala,escala);
        }
    }
    private static readonly string[] Bombilla = {
        "   kk   ", "  kyyk  ", " klyyyk ", " klyyyk ", " kyyyyk ", "  kywk  ", "   kk   ", "   ss   ", "   kk   " };
    private static readonly string[] Enojo = {
        "  wr rw  ", "   r r   ", "wwrr rrww", "rr     rr", "         ", "rr     rr", "wwrr rrww", "   r r   ", "  wr rw  " };
    private static readonly string[] Lapiz = {
        "         kk", "        ktk", "       kytk", "      kyyk ", "     kyyk  ", "    kyyk   ", "   kyyk    ", "  kssk     ", " krsk      ", " krk       ", "  k        " };
    private static readonly string[] Libro = {
        "  kkkkkkkk ", " kbbbbbbbk ", " kbyyybbbk ", " kbbbbbbbk ", " kbybbbbbk ", " kbbbbbbbk ", " kkkkkkkkk ", "kwwwwwwwkk ", "kkkkkkkkk  " };
    private static readonly string[] Llama = {
        "       s     ", "   s  sb   ss", "  sbbbbbsss  ", " sblbbbbbbs  ", "sblwlbbbbbbss",
        "sblwwlbbbs   ", " sblwlbbbbsss", "  sbbbbsss   ", "   ssss      " };
    private static void Estallido(Graphics g,int x,int y,double t,string color,string claro)
    {
        int radio=(int)(3+27*t);
        for(int i=0;i<14;i++) {
            double ang=i*Math.PI/7;
            int avance=radio+(i%3)*3;
            int lado=Math.Max(1,(int)(6*(1-t)));
            Bloque(g,i%2==0 ? color : claro,x+(int)(avance*Math.Cos(ang)),y+(int)(avance*Math.Sin(ang)),lado,lado);
        }
        if(t<0.65) {
            int d=(int)(24*(1-t));
            Ovalo(g,color,x-d/2,y-d/2,d,d);
            Bloque(g,claro,x-2,y-d/2,4,d);
            Bloque(g,claro,x-d/2,y-2,d,4);
        }
    }
    private void DibujarAtaque(Graphics g,int alumnoX,int alumnoY,int enemigoX,int enemigoY)
    {
        bool acierto=Direccion==1;
        if(acierto)
            Sprite(g,Bombilla,"kylws",new[]{"#473447","#FFD43B","#FFF5A5","#FFFFFF","#8595A3"},alumnoX+8,alumnoY-21,2);
        else {
            Sprite(g,Enojo,"rw",new[]{"#BC2440","#FFF3DF"},alumnoX+8,alumnoY-21,2);
            // El globo queda al lado del rival incluso cuando alcanza su mayor tamaño.
            int y=Math.Max(3,enemigoY-5);
            Bloque(g,"#302A42",350,y,55,17);
            Bloque(g,"#FFF5D6",351,y+1,53,15);
            Bloque(g,"#302A42",347,y+11,4,4);
            using(var f=new Font("Consolas",10,FontStyle.Bold,GraphicsUnit.Pixel))
                g.DrawString("HaHaha!",f,Brushes.Black,352,y+2);
        }
        int paso=FotogramasAtaque-Impacto;
        if(paso<3) return;
        double t=Math.Min(1,(paso-3)/10.0);
        int desdeX=acierto?alumnoX+25:enemigoX-9;
        int hastaX=acierto?enemigoX:alumnoX+17;
        int desdeY=acierto?alumnoY+18:enemigoY+8;
        int hastaY=acierto?enemigoY+9:alumnoY+17;
        int x=(int)(desdeX+(hastaX-desdeX)*t);
        int yProyectil=(int)(desdeY+(hastaY-desdeY)*t-16*Math.Sin(Math.PI*t));
        if(paso>=14) {
            Estallido(g,hastaX,hastaY,(paso-14)/5.0,acierto?"#F5C856":Cuerpo[Fase],acierto?"#FFF7C0":Reflejo[Fase]);
        } else if(!acierto) {
            Sprite(g,Llama,"sblw",new[]{Sombra[Fase],Cuerpo[Fase],Reflejo[Fase],"#FFF9D7"},x-12,yProyectil-8,2);
        } else if(UsarLibro) {
            Sprite(g,Libro,"kbyw",new[]{"#343049","#347AA3","#F1C664","#FFF4D1"},x-9,yProyectil-9,2);
        } else {
            Sprite(g,Lapiz,"ktysr",new[]{"#352F40","#DFAD74","#FFD55D","#DEDFD3","#F38397"},x-10,yProyectil-10,2);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(fasePaisaje!=Fase) {
            if(paisaje!=null) paisaje.Dispose();
            paisaje=DibujarFondo(Fase); fasePaisaje=Fase;
        }
        using(var g=Graphics.FromImage(lienzo)) {
            g.DrawImageUnscaled(paisaje,0,0);
            int bote=(Cuadro/4)%4==0 ? 2 : 0;
            int paso=FotogramasAtaque-Impacto;
            int salto=Impacto>0 ? (int)(Math.Sin(Math.PI*paso/FotogramasAtaque)*8) : 0;
            bool corre=Final==Desenlace.Huida;
            int alumnoX=84+(Direccion==1?salto:0)-(corre?PasoFinal*6:0);
            int alumnoY=62-(corre?(PasoFinal%4<2?4:0):bote/2);
            var postura=g.Save();
            if(corre) {
                g.TranslateTransform(alumnoX+30,0);
                g.ScaleTransform(-1,1);
            }
            Sprite(g,corre && PasoFinal%4<2 ? Carrera : Alumno,"12345678",new[]{"#20273B","#2D6387","#9A483D","#EFBE69","#DA936C","#F6EFBB","#AF603E","#394659"},
                corre?0:alumnoX,alumnoY,2);
            g.Restore(postura);
            if(corre && PasoFinal>1 && PasoFinal<20) {
                for(int i=0;i<3;i++)
                    Bloque(g,Luz[Fase],alumnoX+28+5*i,91-(PasoFinal+i)%4,4-i,2);
            }
            int escala=2+Fase;
            if(Evolucion<0.55f && Fase>0) escala--;
            int enemigoX=313-(Direccion==-1?salto:0);
            int enemigoY=78-16*escala-bote;
            if(Impacto>0 && Direccion==-1) enemigoY-=(Cuadro%4<2?3:0);
            bool explota=Final==Desenlace.Explosion;
            if(!explota || PasoFinal<6) {
                if(explota) enemigoX+=(PasoFinal%2==0?3:-3);
                Sprite(g,Microbio,"hdblw",new[]{"#342B46",Sombra[Fase],Cuerpo[Fase],Reflejo[Fase],"#FFF8D9"},
                    enemigoX-19*escala/2,enemigoY,escala);
                if(Impacto>0 && Direccion==-1) {
                    int bocaY=enemigoY+10*escala;
                    Ovalo(g,"#342B46",enemigoX-3*escala,bocaY,6*escala,(Cuadro%4<2?3:2)*escala);
                    Bloque(g,"#FFE5BE",enemigoX-2*escala,bocaY,4*escala,escala);
                }
            }
            if(explota && PasoFinal>=4 && PasoFinal<FotogramasFinal)
                Estallido(g,enemigoX,enemigoY+8*escala,(PasoFinal-4.0)/(FotogramasFinal-4),Cuerpo[Fase],Reflejo[Fase]);
            if(Impacto>0) DibujarAtaque(g,alumnoX,alumnoY,enemigoX,enemigoY+6*escala);
            if(Evolucion<1f) {
                for(int i=0;i<14;i++) {
                    double ang=i*Math.PI/7;
                    int r=10+(int)(Evolucion*48);
                    Bloque(g,Luz[Fase],312+(int)(r*Math.Cos(ang)),47+(int)(r*Math.Sin(ang)),3,3);
                }
            }
        }
        var destino=e.Graphics;
        destino.InterpolationMode=InterpolationMode.NearestNeighbor;
        destino.PixelOffsetMode=PixelOffsetMode.Half;
        destino.DrawImage(lienzo,ClientRectangle);
        using(var borde=new Pen(Tinta("#8495A8"),3))
            destino.DrawRectangle(borde,1,1,Math.Max(1,Width-3),Math.Max(1,Height-3));
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing) { lienzo.Dispose(); if(paisaje!=null) paisaje.Dispose(); }
        base.Dispose(disposing);
    }
}
