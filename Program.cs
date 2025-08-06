using Microsoft.Extensions.Configuration;
using ProyectoServientrega.Models;
using ProyectoServientrega.Services;
using ProyectoServientregaReport.Services;
using ProyectoServientregaReport.Utils;
using System.Diagnostics;

class Program
{
    static async Task Main()
    {
        try
        {
            Console.WriteLine("[LOG] Iniciando consulta de guías...");

            // 1. Cargar configuración
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            string conexion = config.GetConnectionString("MySqlConnection")!;
            string soapEndpoint = config["Servientrega:SoapEndpoint"]!;
            string rutaCsv = config["RutaSalidaCsv"]!;

            Console.WriteLine($"[CONFIG] Conexion MySQL: {conexion.Substring(0, 30)}...");
            Console.WriteLine($"[CONFIG] Endpoint SOAP: {soapEndpoint}");
            Console.WriteLine($"[CONFIG] Ruta salida CSV: {rutaCsv}");

            // 2. Inicializar servicios
            var dbService = new MySqlService();
            var client = new ServientregaClient(soapEndpoint);

            // 3. Extraer guías
            Console.WriteLine("[LOG] Extrayendo guías desde MySQL...");
            var guias = dbService.ObtenerGuiasValidasParaAuditoria();

            if (!guias.Any())
            {
                Console.WriteLine("[LOG] No hay guías válidas para consultar. Finalizando ejecución.");
                Console.ReadKey();
                return;
            }

            Console.WriteLine($"[LOG] Total guías válidas: {guias.Count}");

            // 4. Consultar guías y generar reporte 
            var detalles = await client.ConsultarGuiasDetalleAsync(guias);

            if (detalles.Any())
            {
                var directorio = Path.GetDirectoryName(rutaCsv);
                if (!Directory.Exists(directorio))
                {
                    Console.WriteLine($"[LOG] Directorio no existe, creando: {directorio}");
                    Directory.CreateDirectory(directorio!);
                }
                CsvExporter.GuardarReporteCsv(detalles, rutaCsv);
            }
            else
            {
                Console.WriteLine("[LOG] No se generó reporte: la lista de detalles está vacía.");
            }

            Console.WriteLine("[LOG] Proceso finalizado correctamente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] {ex.Message}");
            Console.WriteLine($"[ERROR STACKTRACE] {ex.StackTrace}");
        }

        Console.WriteLine("[LOG] Presiona cualquier tecla para salir...");
        Console.ReadKey();
    }
}
