// See https://aka.ms/new-console-template for more information
using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

Console.WriteLine("Test para aplicación de ensayo");

FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

Integrante integrante = new Integrante()
{
    Nombre = "Iván",
    Apellidos = "Pérez López",
    FechaAlta = DateTime.Now
};

contexto.Integrante.Add(integrante);
contexto.SaveChanges();

Console.WriteLine("Fin de la ejecución");
