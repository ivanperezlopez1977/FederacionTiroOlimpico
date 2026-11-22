using FederacionTiroOlimpicoMaui.ViewModels;
using Microsoft.Maui.Graphics;

namespace FederacionTiroOlimpicoMaui.Controls;

// Evolución de una serie dibujada en un canvas, con una línea de referencia opcional.
// Al pasar el ratón o tocar el gráfico se ve el detalle del punto más cercano.
public class GraficoLinea : GraphicsView, IDrawable
{
    private const float AltoGrafico = 190;
    private const float AltoDetalle = 28;
    private const float MargenIzquierdo = 46;
    private const float MargenDerecho = 18;
    private const float MargenSuperior = 22;
    private const float AltoEjeX = 22;

    public static readonly BindableProperty PuntosProperty = BindableProperty.Create(
        nameof(Puntos), typeof(IReadOnlyList<PuntoGrafico>), typeof(GraficoLinea),
        propertyChanged: (vista, _, _) => ((GraficoLinea)vista).Actualizar());

    public static readonly BindableProperty ReferenciaProperty = BindableProperty.Create(
        nameof(Referencia), typeof(double?), typeof(GraficoLinea),
        propertyChanged: (vista, _, _) => ((GraficoLinea)vista).Invalidate());

    public static readonly BindableProperty TextoReferenciaProperty = BindableProperty.Create(
        nameof(TextoReferencia), typeof(string), typeof(GraficoLinea), string.Empty,
        propertyChanged: (vista, _, _) => ((GraficoLinea)vista).Invalidate());

    public IReadOnlyList<PuntoGrafico>? Puntos
    {
        get => (IReadOnlyList<PuntoGrafico>?)GetValue(PuntosProperty);
        set => SetValue(PuntosProperty, value);
    }

    public double? Referencia
    {
        get => (double?)GetValue(ReferenciaProperty);
        set => SetValue(ReferenciaProperty, value);
    }

    public string TextoReferencia
    {
        get => (string)GetValue(TextoReferenciaProperty);
        set => SetValue(TextoReferenciaProperty, value);
    }

    private int _seleccion = -1;
    private float _anchoDibujado;

    public GraficoLinea()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        HeightRequest = AltoGrafico + AltoDetalle;

        StartHoverInteraction += (_, e) => Seleccionar(e.Touches);
        MoveHoverInteraction += (_, e) => Seleccionar(e.Touches);
        EndHoverInteraction += (_, _) => Seleccionar([]);
        StartInteraction += (_, e) => Seleccionar(e.Touches);

        EstiloGrafico.SeguirTema(this);
    }

    private void Actualizar()
    {
        _seleccion = -1;
        SemanticProperties.SetDescription(this, string.Join(". ", (Puntos ?? []).Select(p => p.Detalle)));
        Invalidate();
    }

    private float PosicionX(int indice, int total, float ancho)
    {
        var util = ancho - MargenIzquierdo - MargenDerecho;
        return total <= 1 ? MargenIzquierdo + util / 2 : MargenIzquierdo + util * indice / (total - 1);
    }

    private void Seleccionar(PointF[] toques)
    {
        var total = Puntos?.Count ?? 0;
        var indice = -1;

        if (toques.Length > 0 && total > 0)
        {
            // El punto más cercano en horizontal: todo el ancho responde, no solo el marcador
            var x = toques[0].X;
            indice = Enumerable.Range(0, total).MinBy(i => Math.Abs(PosicionX(i, total, _anchoDibujado) - x));
        }

        if (indice == _seleccion) return;
        _seleccion = indice;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        _anchoDibujado = area.Width;
        if (Puntos is not { Count: > 0 } puntos) return;

        var serie = EstiloGrafico.Serie;
        var tinta = EstiloGrafico.Tinta;
        var apagado = EstiloGrafico.Apagado;
        var linea = EstiloGrafico.Linea;

        // Escala vertical con números redondos que incluye los puntos y la referencia
        var valores = puntos.Select(p => p.Valor).ToList();
        if (Referencia is { } r) valores.Add(r);
        var (minimo, maximo, paso) = Escala(valores.Min(), valores.Max());

        var arriba = MargenSuperior;
        var abajo = AltoGrafico - AltoEjeX;
        float Y(double v) => (float)(abajo - (v - minimo) / (maximo - minimo) * (abajo - arriba));

        canvas.StrokeSize = 1;
        canvas.FontSize = 12;
        for (var v = minimo; v <= maximo + paso / 2; v += paso)
        {
            var y = Y(v);
            canvas.StrokeColor = linea;
            canvas.DrawLine(MargenIzquierdo, y, area.Width - MargenDerecho, y);
            canvas.FontColor = apagado;
            canvas.DrawString(v.ToString("0"), 0, y - 9, MargenIzquierdo - 8, 18, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        if (Referencia is { } referencia)
        {
            var y = Y(referencia);
            canvas.StrokeColor = apagado;
            canvas.StrokeSize = 1;
            canvas.DrawLine(MargenIzquierdo, y, area.Width - MargenDerecho, y);
            canvas.FontColor = apagado;
            canvas.DrawString(EstiloGrafico.Recortar(TextoReferencia, area.Width - MargenIzquierdo - MargenDerecho, 12),
                MargenIzquierdo + 4, y - 18, area.Width - MargenIzquierdo - MargenDerecho - 4, 16,
                HorizontalAlignment.Left, VerticalAlignment.Center);
        }

        var total = puntos.Count;
        var pos = puntos.Select((p, i) => new PointF(PosicionX(i, total, area.Width), Y(p.Valor))).ToList();

        // Una excepción al dibujar cierra la aplicación: la selección se comprueba siempre
        if (_seleccion >= total) _seleccion = -1;

        if (_seleccion >= 0)
        {
            canvas.StrokeColor = linea;
            canvas.StrokeSize = 1;
            canvas.DrawLine(pos[_seleccion].X, arriba, pos[_seleccion].X, abajo);
        }

        if (total > 1)
        {
            var trazo = new PathF(pos[0]);
            foreach (var p in pos.Skip(1)) trazo.LineTo(p);
            canvas.StrokeColor = serie;
            canvas.StrokeSize = 2;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawPath(trazo);
        }

        // Marcadores con un anillo del color de la ficha, para separarlos de la línea
        var ficha = EstiloGrafico.Ficha;
        for (var i = 0; i < total; i++)
        {
            var radio = i == _seleccion ? 6f : 4.5f;
            canvas.FillColor = ficha;
            canvas.FillCircle(pos[i], radio + 2);
            canvas.FillColor = serie;
            canvas.FillCircle(pos[i], radio);
        }

        // Valor del último punto junto a él
        var ultimo = pos[^1];
        canvas.FontSize = 13;
        canvas.FontColor = tinta;
        var yValor = ultimo.Y - arriba < 20 ? ultimo.Y + 8 : ultimo.Y - 24;
        canvas.DrawString(puntos[^1].Valor.ToString("0"), ultimo.X - 40, yValor, 80, 16,
            total == 1 ? HorizontalAlignment.Center : HorizontalAlignment.Right, VerticalAlignment.Center);

        // Fechas de la primera y la última tirada
        canvas.FontSize = 12;
        canvas.FontColor = apagado;
        if (total == 1)
        {
            canvas.DrawString(puntos[0].Etiqueta, 0, abajo + 4, area.Width, AltoEjeX - 4, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
        else
        {
            canvas.DrawString(puntos[0].Etiqueta, MargenIzquierdo - 12, abajo + 4, 120, AltoEjeX - 4, HorizontalAlignment.Left, VerticalAlignment.Center);
            canvas.DrawString(puntos[^1].Etiqueta, area.Width - 120, abajo + 4, 120, AltoEjeX - 4, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        if (_seleccion >= 0)
        {
            canvas.FontSize = 13;
            canvas.FontColor = tinta;
            canvas.DrawString(EstiloGrafico.Recortar(puntos[_seleccion].Detalle, area.Width, 13), 4, AltoGrafico + 2, area.Width - 4, AltoDetalle - 2,
                HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }

    // Tres o cuatro divisiones con un paso de 1, 2 o 5 por potencia de 10
    private static (double Minimo, double Maximo, double Paso) Escala(double minimo, double maximo)
    {
        if (maximo - minimo < 1) { minimo -= 10; maximo += 10; }

        var bruto = (maximo - minimo) / 3;
        var magnitud = Math.Pow(10, Math.Floor(Math.Log10(bruto)));
        var paso = new[] { 1, 2, 5, 10 }.Select(f => f * magnitud).First(p => p >= bruto);

        return (Math.Max(0, Math.Floor(minimo / paso) * paso), Math.Ceiling(maximo / paso) * paso, paso);
    }
}
