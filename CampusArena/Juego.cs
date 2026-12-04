using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

internal sealed class Juego : Form
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Juego());
    }

    private readonly Random azar = new Random();
    private readonly Stopwatch reloj = new Stopwatch();
    private readonly Timer pulso = new Timer { Interval = 75 };
    private readonly Panel pagina = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly List<string> ruta = new List<string>();
    private readonly Color azul = Color.FromArgb(34, 72, 112);

    private TableLayoutPanel lista;
    private string nombre = "", matricula = "";
    private int etapa, turno, aciertos;
    private static readonly int[] Cantidades = { 3, 3, 4 };
    private static readonly Color[] Acento = {
        Color.FromArgb(44,116,66), Color.FromArgb(166,78,19), Color.FromArgb(159,49,65)
    };
    private static readonly string[] Dificultades = { "FÁCIL", "INTERMEDIO", "DIFÍCIL" };
    private readonly Stopwatch cambio = new Stopwatch();
    private const int DuracionCambio = 1250;
    private int Fase { get { return turno < Cantidades[0] ? 0 : turno < Cantidades[0]+Cantidades[1] ? 1 : 2; } }
    private Pregunta[] preguntas;
    private string[] respuestas;
    private Label marcador, mensaje;
    private Escenario arena;
    private bool enBatalla, esperando, tiempoAgotado;
    private Button siguiente;
    private readonly List<Button> opciones = new List<Button>();

    public Juego()
    {
        Text = "Campus Arena | ITLA";
        Font = new Font("Segoe UI", 11);
        BackColor = Color.FromArgb(23, 32, 51);
        ForeColor = Color.FromArgb(245, 241, 218);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(600, 515);
        ClientSize = new Size(860, 700);
        Controls.Add(pagina);
        pulso.Tick += delegate {
            if (!enBatalla) return;
            arena.Cuadro++;
            if (arena.Final != Desenlace.Ninguno) {
                arena.PasoFinal++;
                arena.Invalidate();
                if (arena.PasoFinal >= Escenario.FotogramasFinal) MostrarResultado();
                return;
            }
            if (arena.Impacto > 0) {
                arena.Impacto--;
                arena.Invalidate();
                if (arena.Impacto > 0) { ActualizarMarcador(); return; }
                if (siguiente != null && !siguiente.IsDisposed) siguiente.Enabled = true;
            }
            if (cambio.IsRunning) {
                arena.Evolucion = Math.Min(1f, (float)cambio.ElapsedMilliseconds / DuracionCambio);
                if (cambio.ElapsedMilliseconds >= DuracionCambio) {
                    cambio.Reset();
                    MostrarTurno();
                    reloj.Start();
                }
                arena.Invalidate();
                return;
            }
            arena.Invalidate();
            if (Caducada()) { Terminar(true); return; }
            ActualizarMarcador();

        };
        Registro();
    }

    private void Pantalla(string seccion, string titulo)
    {
        pagina.BackColor = !enBatalla ? BackColor : Fase == 0 ? Color.FromArgb(24,43,45) :
            Fase == 1 ? Color.FromArgb(49,38,42) : Color.FromArgb(48,29,44);
        pagina.AutoScrollPosition = Point.Empty;
        if (lista != null) lista.Dispose();
        lista = new TableLayoutPanel {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, Padding = new Padding(20, 12, 20, 18)
        };
        lista.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pagina.Controls.Add(lista);
        Linea(seccion, 10, true).ForeColor = Color.FromArgb(242,196,121);
        Linea(titulo, 23, true);
    }

    private void Agregar(Control control)
    {
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(2, 3, 2, 3);
        lista.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lista.Controls.Add(control, 0, lista.RowStyles.Count-1);
    }

    private Label Linea(string texto, int tam = 11, bool negrita = false)
    {
        var etiqueta = new Label { Text = texto, AutoSize = true, UseMnemonic = false, Padding = new Padding(0,2,0,2),
            Font = new Font(tam == 10 ? "Consolas" : "Segoe UI", tam, negrita ? FontStyle.Bold : FontStyle.Regular) };
        Agregar(etiqueta);
        return etiqueta;
    }

    private Button Boton(string texto, Action accion, TableLayoutPanel rejilla = null)
    {
        var boton = new Button { Text = texto, UseMnemonic = false, AutoSize = true, MinimumSize = new Size(0, 42), Padding = new Padding(7, 3, 7, 3), BackColor = azul, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
        boton.FlatAppearance.BorderSize = 1;
        boton.FlatAppearance.BorderColor = Color.FromArgb(142,166,177);
        boton.Click += delegate { accion(); };
        if (rejilla == null) Agregar(boton);
        else {
            boton.Dock = DockStyle.Fill;
            boton.Margin = new Padding(3);
            rejilla.Controls.Add(boton);
        }
        return boton;
    }

    private void Registro()
    {
        Pantalla("ITLA   /   BATALLAS POR TURNOS", "Campus Arena");
        Agregar(new Escenario { Height = 205 });
        Linea("Tienes cinco minutos para vencer a cada materia. Consigue al menos 6 de 10 aciertos mientras la bacteria evoluciona.");
        Linea("Nombre del estudiante");
        var campoNombre = new TextBox { BackColor = Color.FromArgb(244,240,218), ForeColor = Color.FromArgb(32,39,56), MaxLength = 60 };
        Agregar(campoNombre);
        Linea("Matrícula");
        var campoMatricula = new TextBox { BackColor = Color.FromArgb(244,240,218), ForeColor = Color.FromArgb(32,39,56), MaxLength = 30 };
        Agregar(campoMatricula);
        var aviso = Linea("");
        Boton("Entrar al campus", delegate {
            nombre = campoNombre.Text.Trim();
            matricula = campoMatricula.Text.Trim();
            if (nombre.Length == 0 || matricula.Length == 0) {
                aviso.Text = "Completa tu nombre y matrícula para entrar.";
                (nombre.Length == 0 ? campoNombre : campoMatricula).Focus();
                return;
            }
            Elegir();
        });
    }

    private void Elegir()
    {
        Pantalla("CAMPUS   /   " + nombre + "   ·   " + matricula, "Elige tu primera materia");
        Agregar(new Escenario { Height = 153 });
        Linea("Después de esta batalla, las materias restantes aparecerán al azar.");
        foreach (var clave in Materias.Banco.Keys) {
            string materia = clave;
            Boton(materia, delegate {
                ruta.Clear();
                ruta.Add(materia);
                var otras = Materias.Banco.Keys.Where(x => x != materia).ToArray();
                Mezclar(otras);
                ruta.AddRange(otras);
                etapa = 0;
                IniciarBatalla();
            });
        }
    }

    private void Mezclar<T>(T[] elementos)
    {
        for (int i = elementos.Length-1; i > 0; i--) {
            int j = azar.Next(i+1);
            T valor = elementos[i];
            elementos[i] = elementos[j];
            elementos[j] = valor;
        }
    }

    private void IniciarBatalla()
    {
        var seleccion = new List<Pregunta>();
        for (int fase = 0; fase < Cantidades.Length; fase++) {
            var banco = Materias.Banco[ruta[etapa]][Materias.Niveles[fase]];
            var grupos = (Pregunta[][])banco.Clone();
            Mezclar(grupos);
            seleccion.AddRange(grupos.Take(Cantidades[fase]).Select(grupo => grupo[azar.Next(grupo.Length)]));
        }
        preguntas = seleccion.ToArray();
        cambio.Reset();
        respuestas = new string[preguntas.Length];
        turno = aciertos = 0;
        enBatalla = true;
        reloj.Restart();
        MostrarTurno();
        pulso.Start();
    }

    private bool Caducada() { return reloj.Elapsed >= TimeSpan.FromMinutes(5); }

    private void ActualizarMarcador()
    {
        int segundos = Math.Max(0, (int)Math.Ceiling(300 - reloj.Elapsed.TotalSeconds));
        string texto = string.Format("{0}:{1:00} RESTANTES     •     TURNO {2}/10     •     {3} ACIERTOS",
            segundos/60, segundos%60, turno+1, aciertos);
        if (marcador.Text != texto) marcador.Text = texto;
    }

    private void MostrarTurno()
    {
        esperando = false;
        siguiente = null;
        Pantalla("BATALLA  " + (etapa+1) + "/" + ruta.Count + "   /   " + nombre + "   /   " + Materias.Niveles[Fase], ruta[etapa]);
        marcador = Linea("", 11, true);
        ActualizarMarcador();
        var avance = new Panel { Height = 8 };
        avance.Paint += delegate(object sender, PaintEventArgs e) {
            for (int i = 0; i < preguntas.Length; i++) {
                int x = i * avance.Width / preguntas.Length;
                int ancho = (i+1) * avance.Width / preguntas.Length - x - 3;
                Color tono = i < turno ? Color.FromArgb(150,171,168) :
                    i == turno ? Color.FromArgb(251,217,134) : Color.FromArgb(68,79,94);
                using (var tinta = new SolidBrush(tono)) e.Graphics.FillRectangle(tinta,x,0,Math.Max(1,ancho),6);
            }
        };
        Agregar(avance);
        arena = new Escenario { Height = 190, Fase = Fase };
        Agregar(arena);
        Linea("BACTERIA   /   " + Dificultades[Fase] + "     ·     " + Materias.Niveles[Fase], 10, true);
        var dialogo = Linea(preguntas[turno].Texto, 12, true);
        dialogo.BackColor = Color.FromArgb(40,54,76);
        dialogo.BorderStyle = BorderStyle.FixedSingle;
        dialogo.Padding = new Padding(12,9,12,9);
        opciones.Clear();
        var textos = (string[])preguntas[turno].Opciones.Clone();
        Mezclar(textos);
        var rejilla = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, AutoSize = true };
        rejilla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        rejilla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        Agregar(rejilla);
        foreach (string texto in textos) {
            string seleccion = texto;
            var boton = Boton("ABCD"[opciones.Count] + "   " + seleccion, delegate { Responder(seleccion); }, rejilla);
            boton.TextAlign = ContentAlignment.MiddleLeft;
            boton.BackColor = Acento[Fase];
            opciones.Add(boton);
        }
        mensaje = Linea("");
    }

    private void Responder(string seleccion)
    {
        if (!enBatalla || esperando || cambio.IsRunning) return;
        if (Caducada()) { Terminar(true); return; }
        esperando = true;
        respuestas[turno] = seleccion;
        bool correcta = seleccion == preguntas[turno].Correcta;
        if (correcta) aciertos++;
        foreach (Button boton in opciones) boton.Enabled = false;
        arena.UsarLibro = azar.Next(2)==0;
        mensaje.Text = correcta ? (arena.UsarLibro ? "¡Buena idea! Lanzas un libro." : "¡Buena idea! Lanzas un lápiz.") :
            "¡Qué rabia! La bacteria se ríe y lanza una bola de fuego.";
        arena.Direccion = correcta ? 1 : -1;
        arena.Impacto = Escenario.FotogramasAtaque;
        arena.Invalidate();
        ActualizarMarcador();
        if (turno == preguntas.Length-1) {
            reloj.Stop();
        }
        siguiente = Boton(turno == preguntas.Length-1 ? "Ver resultado" : "Siguiente turno", delegate {
            if (!enBatalla) return;
            if (turno == preguntas.Length-1 || Caducada()) { Terminar(Caducada()); return; }
            int anterior = Fase;
            turno++;
            if (Fase != anterior) IniciarTransicion();
            else MostrarTurno();
        });
        siguiente.Enabled = false;
    }

    private void IniciarTransicion()
    {
        reloj.Stop();
        Pantalla("BATALLA   /   " + ruta[etapa], "¡La bacteria evoluciona!");
        arena = new Escenario { Height = 235, Fase = Fase, Evolucion = 0f };
        Agregar(arena);
        var aviso = Linea(Materias.Niveles[Fase-1] + "   →   " + Materias.Niveles[Fase], 18, true);
        aviso.BackColor = Acento[Fase];
        aviso.Padding = new Padding(12);
        Linea("Se acerca la pregunta " + (turno+1) + ". La batalla continúa en dificultad " + Dificultades[Fase].ToLower() + ".");
        cambio.Restart();
    }

    private void Terminar(bool agotado)
    {
        if (arena.Final != Desenlace.Ninguno) return;
        reloj.Stop();
        tiempoAgotado = agotado;
        bool victoria = aciertos > preguntas.Length / 2;
        Pantalla("BATALLA   /   " + ruta[etapa], victoria ? "¡Victoria!" : "¡Retirada!");
        arena = new Escenario { Height = 235, Fase = Fase,
            Final = victoria ? Desenlace.Explosion : Desenlace.Huida };
        Agregar(arena);
        Linea(victoria ? "¡La bacteria explota!" : "¡El estudiante sale corriendo!");
    }

    private void MostrarResultado()
    {
        enBatalla = false;
        pulso.Stop();
        string materia = ruta[etapa];
        bool gano = aciertos > preguntas.Length / 2;
        bool final = gano && etapa+1 == ruta.Count;
        Pantalla("RESULTADO   /   " + materia, final ? "¡Felicidades, " + nombre + "!" :
            (gano ? "¡Materia superada!" : "Fin de la partida"));
        Agregar(new Escenario { Height = 125, Fase = Fase, PasoFinal = Escenario.FotogramasFinal,
            Final = gano ? Desenlace.Explosion : Desenlace.Huida });
        if (tiempoAgotado) Linea("Se agotaron los cinco minutos. Las preguntas pendientes cuentan como fallos.");
        Linea("Resultado de la batalla: " + aciertos + " de " + preguntas.Length + " respuestas correctas.", 14, true);
        if (final) {
            Linea("Venciste a todas las materias del campus.");
            Linea(string.Join("  →  ", ruta));
            Boton("Jugar otra partida", Elegir);
        } else if (gano) {
            etapa++;
            Boton("Enfrentar la siguiente materia", IniciarBatalla);
        } else {
            ruta.Clear();
            etapa = 0;
            Linea("El progreso volvió a cero. Repasa estas preguntas antes de volver a intentarlo.");
            for (int i=0; i<preguntas.Length; i++) {
                if (respuestas[i] == preguntas[i].Correcta) continue;
                Linea((i+1) + ". " + preguntas[i].Texto, 11, true);
                Linea("Tu respuesta: " + (respuestas[i] ?? "Sin responder") +
                      Environment.NewLine + "Respuesta correcta: " + preguntas[i].Correcta);
            }
            Boton("Volver a elegir la primera materia", Elegir);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) pulso.Dispose();
        base.Dispose(disposing);
    }
}
