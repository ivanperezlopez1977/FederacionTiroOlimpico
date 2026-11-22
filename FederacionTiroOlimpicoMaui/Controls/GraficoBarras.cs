using FederacionTiroOlimpicoMaui.ViewModels;
using Microsoft.Maui.Graphics;

namespace FederacionTiroOlimpicoMaui.Controls;

// Barras horizontales dibujadas en un canvas. Al pasar el ratón o tocar una barra se ve su detalle.
public class GraficoBarras : GraphicsView, IDrawable
{
    private const float AltoFila = 50;
    private const float AltoDetalle = 28;
    private const float AltoEtiqueta = 22;
    private const float GrosorBarra = 16;
    private const float Radio = 4;
    private const float EspacioValor = 44;

    public static readonly BindableProperty BarrasProperty = BindableProperty.Create(
        nameof(Barras), typeof(IReadOnlyList<BarraGrafico>), typeof(GraficoBarras),
        propertyChanged: (vista, _, _) => ((GraficoBarras)vista).Actualizar());

    public IReadOnlyList<BarraGrafico>? Barras
    {
        get => (IReadOnlyList<BarraGrafico>?)GetValue(BarrasProperty);
        set => SetValue(BarrasProperty, value);
    }

    private int _seleccion = -1;

    public GraficoBarras()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;

        StartHoverInteraction += (_, e) => Seleccionar(e.Touches);
        MoveHoverInteraction += (_, e) => Seleccionar(e.Touches);
        EndHoverInteraction += (_, _) => Seleccionar([]);
        StartInteraction += (_, e) => Seleccionar(e.Touches);

        EstiloGrafico.SeguirTema(this);
    }

    private void Actualizar()
    {
        _seleccion = -1;
        var barras = Barras ?? [];

        HeightRequest = barras.Count * AltoFila + AltoDetalle;
        SemanticProperties.SetDescription(this, string.Join(". ", barras.Select(b => b.Detalle)));
        Invalidate();
    }

    private void Seleccionar(PointF[] puntos)
    {
        // Toda la fila responde, no solo la barra
        var fila = puntos.Length == 0 || puntos[0].Y < 0 ? -1 : (int)(puntos[0].Y / AltoFila);
        if (fila >= (Barras?.Count ?? 0)) fila = -1;
        if (fila == _seleccion) return;

        _seleccion = fila;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        if (Barras is not { Count: > 0 } barras) return;

        var tinta = EstiloGrafico.Tinta;
        var apagado = EstiloGrafico.Apagado;
        var linea = EstiloGrafico.Linea;
        var barra = EstiloGrafico.Serie;

        var maximo = Math.Max(1, barras.Max(b => b.Valor));
        var anchoUtil = Math.Max(0, area.Width - EspacioValor);

        for (var i = 0; i < barras.Count; i++)
        {
            var b = barras[i];
            var y = i * AltoFila;
            var yBarra = y + AltoEtiqueta + 3;

            if (i == _seleccion)
            {
                canvas.FillColor = linea.WithAlpha(0.45f);
                canvas.FillRectangle(0, y, area.Width, AltoFila);
            }

            canvas.FontSize = 14;
            canvas.FontColor = apagado;
            canvas.DrawString(EstiloGrafico.Recortar(b.Etiqueta, area.Width), 4, y, area.Width - 4, AltoEtiqueta,
                HorizontalAlignment.Left, VerticalAlignment.Center);

            var ancho = anchoUtil * b.Valor / maximo;
            if (ancho > 0)
            {
                // Recta en la línea base y redondeada en el extremo del dato
                var r = Math.Min(Radio, ancho);
                canvas.FillColor = barra;
                canvas.FillRoundedRectangle(1, yBarra, ancho, GrosorBarra, 0, r, 0, r);
            }

            canvas.FontColor = tinta;
            canvas.DrawString(b.Valor.ToString(), ancho + 8, yBarra - 3, EspacioValor - 8, GrosorBarra + 6,
                HorizontalAlignment.Left, VerticalAlignment.Center);
        }

        var pie = barras.Count * AltoFila;

        canvas.StrokeColor = linea;
        canvas.StrokeSize = 1;
        canvas.DrawLine(0.5f, 0, 0.5f, pie);

        if (_seleccion >= 0 && _seleccion < barras.Count)
        {
            canvas.FontSize = 13;
            canvas.FontColor = tinta;
            canvas.DrawString(EstiloGrafico.Recortar(barras[_seleccion].Detalle, area.Width), 4, pie + 2, area.Width - 4, AltoDetalle - 2,
                HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }
}
