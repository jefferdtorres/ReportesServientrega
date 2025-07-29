using ProyectoServientrega.Models;
using ProyectoServientrega.Services;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;

class Program
{
    static async Task Main()
    {
        Console.WriteLine("Iniciando ejecución...");

        // Cargar configuración desde appsettings.json
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json");

        var config = builder.Build();

        var conexion = config.GetConnectionString("MySqlConnection");
        var endpoint = config["Servientrega:SoapEndpoint"];

        var dbService = new MySqlService(conexion);

        // Obtener guías desde la base de datos
        Console.WriteLine("Conectando a base de datos...");
        var (guiasValidas, guiasInvalidas) = dbService.ObtenerGuias();

        Console.WriteLine($"Guías válidas: {guiasValidas.Count}");
        Console.WriteLine($"Guías inválidas: {guiasInvalidas.Count}");

        // Exportar guías inválidas a CSV
        if (guiasInvalidas.Count > 0)
        {
            File.WriteAllText("GuiasInvalidas.csv", "Guia,ODS,Envio,Llegada\n");
            foreach (var g in guiasInvalidas)
                File.AppendAllText("GuiasInvalidas.csv", $"{g.NumeroGuia},{g.OrdenDeServicio},{g.FechaEnvio},{g.FechaLlegada}\n");
        }

        // Si no hay guías válidas, se detiene el proceso
        if (!guiasValidas.Any())
        {
            Console.WriteLine("No hay guías válidas para consultar. Terminando ejecución.");
            return;
        }

        // Ejecutar consulta a API Servientrega
        Console.WriteLine("Consultando guías válidas en la API de Servientrega...");
        var api = new ServientregaReportClient(dbService, endpoint);
        await api.ConsultarGuiasEstado(guiasValidas);

        // Verificar si se generó el archivo de reporte
        var rutaReporte = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Extras", "reporte_estados_guias.csv");
        if (File.Exists(rutaReporte))
        {
            Console.WriteLine("Ejecutando script de envío de correo...");

            try
            {
                // Calcular ruta absoluta del script Python desde la raíz del proyecto
                var rutaScript = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Extras", "enviar_reporte_guias.py");


                var psi = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{rutaScript}\"", 
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false
                };

                using var proceso = Process.Start(psi);
                string salida = await proceso.StandardOutput.ReadToEndAsync();
                string errores = await proceso.StandardError.ReadToEndAsync();

                proceso.WaitForExit();

                Console.WriteLine("Resultado Python:\n" + salida);
                if (!string.IsNullOrWhiteSpace(errores))
                    Console.WriteLine("Errores del script:\n" + errores);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al ejecutar script Python: {ex.Message}");
            }
        }
        else
        {
            Console.WriteLine("No se encontró el archivo reporte_guias.csv, no se enviará correo.");
        }

        Console.WriteLine("Proceso completado.");
        Console.ReadKey();
    }
}




