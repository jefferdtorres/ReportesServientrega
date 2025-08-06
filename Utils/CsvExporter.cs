using System.Globalization;
using System.Text;
using ProyectoServientrega.Models;

namespace ProyectoServientregaReport.Utils
{
    public static class CsvExporter
    {
        public static void GuardarReporteCsv(List<GuiaDetalle> detalles, string rutaArchivo)
        {
            var csv = new StringBuilder();

            // Encabezado
            csv.AppendLine("NumeroGuia,OrdenDeServicio,Segmento,CiudadRemitente,FechaEnvio,EstadoActual,FechaEntrega,Novedad");

            foreach (var d in detalles)
            {
                string linea = string.Join(",",
                    d.NumeroGuia,
                    d.OrdenDeServicio,
                    d.Segmento,
                    d.CiudadRemitente,
                    d.FechaEnvio,
                    d.EstadoActual,
                    d.FechaEntrega,
                    d.Novedad?.Replace(",", " ") ?? ""
                );

                csv.AppendLine(linea);
            }

            File.WriteAllText(rutaArchivo, csv.ToString(), Encoding.UTF8);
            Console.WriteLine($"📄 Reporte CSV generado: {rutaArchivo}");
        }
    }
}
