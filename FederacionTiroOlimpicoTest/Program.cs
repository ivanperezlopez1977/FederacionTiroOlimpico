// See https://aka.ms/new-console-template for more information
using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

Console.WriteLine("Test para aplicación de ensayo");

FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

Deportista deportista = new Deportista()
{
    Nombre = "Iván",
    Apellidos = "Pérez López",
    FechaAlta = DateTime.Now
};

contexto.Deportista.Add(deportista);
contexto.SaveChanges();

Console.WriteLine("Fin de la ejecución");
