// See https://aka.ms/new-console-template for more information
using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

Console.WriteLine("Test para aplicación de ensayo");

FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

Integrante? integrante = null;

if (!contexto.Integrante.Any(x => x.Nombre.Contains("Iván")))
{
    integrante = new Integrante()
    {
        Nombre = "Iván",
        Apellidos = "Pérez López",
        FechaAlta = DateTime.Now
    };

    contexto.Integrante.Add(integrante);
    contexto.SaveChanges();
}

if ((integrante = contexto.Integrante.FirstOrDefault(x => x.Nombre == "Iván")) != null)
{
    Console.WriteLine($"{integrante.Nombre} {integrante.Apellidos}");
}

Console.WriteLine("Fin de la ejecución");