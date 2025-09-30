using System.Globalization;
using System.Text;
using ProyectoServientrega.Models;

public static class CsvExporter
{
    public static void GuardarReporteCsv(List<GuiaInfo> guias, string rutaCsv)
    {
        var separador = ","; // Puedes cambiarlo por ';' si lo prefieres
        var sb = new StringBuilder();

        // Escribir encabezados
        sb.AppendLine(string.Join(separador, new[]
        {
            "OrdenDeServicio",
            "Segmento",
            "NumeroGuia",
            "CiudadRemitente",
            "FechaEnvio",
            "EstadoActual",
            "FechaEntrega",
            "Novedad"
        }));

        // Escribir datos
        foreach (var guia in guias)
        {
            sb.AppendLine(string.Join(separador, new[]
            {
                EscapeCsv(guia.OrdenDeServicio),
                EscapeCsv(guia.Segmento),
                EscapeCsv(guia.NumeroGuia),
                EscapeCsv(guia.CiudadRemitente),
                EscapeCsv(guia.FechaEnvio),
                EscapeCsv(guia.EstadoActual),
                EscapeCsv(guia.FechaEntrega),
                EscapeCsv(guia.Novedad)
            }));
        }

        File.WriteAllText(rutaCsv, sb.ToString(), Encoding.UTF8);
        Console.WriteLine($"[LOG] Reporte exportado correctamente a: {rutaCsv}");
    }

    // Método para escapar valores que puedan contener comas, saltos de línea o comillas
    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        if (value.Contains('"'))
            value = value.Replace("\"", "\"\"");

        if (value.Contains(',') || value.Contains('\n') || value.Contains('\r') || value.Contains('"'))
            return $"\"{value}\"";

        return value;
    }
}