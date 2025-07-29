using System.Text.RegularExpressions;
using System.Xml.Linq;
using ProyectoServientrega.Models;
using ProyectoServientrega.Utils;
using ServientregaApi.ServiceReference;

namespace ProyectoServientrega.Services
{
    public class ServientregaReportClient
    {
        // CONFIG
        private readonly string IdCliente = "830129426";
        private readonly MySqlService _db;
        private readonly string _soapEndpoint;

        public ServientregaReportClient(MySqlService db, string soapEndpoint)
        {
            _db = db;
            _soapEndpoint = soapEndpoint;
        }

        //FILTRO DE GUÍAS VÁLIDAS
        /*private List<GuiaInfo> FiltrarGuiasValidas(List<GuiaInfo> guias)
        {
            return guias
                .Where(g =>
                    !string.IsNullOrWhiteSpace(g.NumeroGuia) &&
                    g.NumeroGuia.All(char.IsDigit) &&
                    g.NumeroGuia.Length >= 9 &&
                    g.NumeroGuia.Length <= 13 &&
                    !g.NumeroGuia.Distinct().Take(1).All(c => g.NumeroGuia.All(x => x == c))
                )
                .ToList();
        }*/

        private List<GuiaInfo> FiltrarGuiasValidas(List<GuiaInfo> guias)
{
    var validas = new List<GuiaInfo>();
    var invalidas = new List<GuiaInfo>();

    foreach (var g in guias)
    {
        if (
            !string.IsNullOrWhiteSpace(g.NumeroGuia) &&
            g.NumeroGuia.All(char.IsDigit) &&
            g.NumeroGuia.Length >= 9 &&
            g.NumeroGuia.Length <= 13 &&
            !g.NumeroGuia.Distinct().Take(1).All(c => g.NumeroGuia.All(x => x == c))
        )
        {
            validas.Add(g);
        }
        else
        {
            invalidas.Add(g);
        }
    }

    Console.WriteLine("Guías que PASAN el filtro:");
    foreach (var g in validas)
        Console.WriteLine($"  {g.NumeroGuia}");

    return validas;
}


//MÉTODO PRINCIPAL: CONSULTAR ESTADO GUÍAS
public async Task ConsultarGuiasEstado(List<GuiaInfo> guias)
{
    if (guias == null || guias.Count == 0)
    {
        Console.WriteLine("No hay guías para consultar en la API.");
        return;
    }

    //Eliminar duplicadas y filtrar
    guias = guias.DistinctBy(g => g.NumeroGuia).ToList();
    int originales = guias.Count;
    guias = FiltrarGuiasValidas(guias);
    int filtradas = guias.Count;
    Console.WriteLine($"Guías válidas: {filtradas} / {originales}");

    if (!guias.Any())
    {
        Console.WriteLine("No hay guías válidas para consultar.");
        return;
    }

    //DIVIDIR EN LOTES Y CONSUMIR API
    var lotes = Loteador.DividirEnLotes(guias, 90);
    var alertas = new List<string>();
    var reporte = new List<GuiaInfo>();

    foreach (var lote in lotes)
    {
        try
        {
            Console.WriteLine($"Enviando lote de {lote.Count} guías...");
            var xml = ConstruirRelacionGuiasXml(lote);

            var binding = new System.ServiceModel.BasicHttpBinding();
            var endpoint = new System.ServiceModel.EndpointAddress(_soapEndpoint);
            var cliente = new wsRastreoEnviosSoapClient(binding, endpoint);

            var resultado = await cliente.EstadoGuiasAsync(IdCliente, xml);
            var respuestaXml = new XElement("GuiasRespuesta", resultado.Nodes).ToString();

            //DEBUG: Guardar XML para auditoría
            var rutaXml = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Extras", $"respuesta_{DateTime.Now:yyyyMMdd_HHmmss}.xml");
            File.WriteAllText(rutaXml, respuestaXml);
            Console.WriteLine($"✅ XML guardado en: {rutaXml}");

            var alertasLote = ProcesarRespuestaXml(respuestaXml, reporte);
            alertas.AddRange(alertasLote);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al consultar API: {ex.Message}");
        }
    }

    Console.WriteLine($"Total guías procesadas para reporte: {reporte.Count}");

    //GENERAR CSV FINAL
    try
    {
        var rutaReporte = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Extras", "reporte_estados_guias.csv");
        Directory.CreateDirectory(Path.GetDirectoryName(rutaReporte)!);

        using var writer = new StreamWriter(rutaReporte);
        writer.WriteLine("guia,ods,segmento,Estado,Novedades,FechaEntrega");

        foreach (var g in reporte)
        {
            var idOds = g.OrdenDeServicio;
            var numeroOds = _db.ObtenerNumeroOdsPorId(idOds);
            var segmento = _db.ObtenerNombreSegmentoPorOds(idOds);

            writer.WriteLine($"{g.NumeroGuia},{numeroOds},{segmento},{g.Estado},{g.Novedades},{g.FechaEntrega}");
        }

        Console.WriteLine($"✅ Reporte generado en: {rutaReporte}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error generando reporte CSV: {ex.Message}");
    }
}

//CONSTRUIR XML PARA API
private string ConstruirRelacionGuiasXml(List<GuiaInfo> guias)
{
    var xml = new XElement("guias",
        guias.Select(g =>
            new XElement("guia",
                new XElement("numero_guia", Regex.Replace(g.NumeroGuia ?? "", @"\s+", ""))
            )
        )
    );

    return xml.ToString(SaveOptions.DisableFormatting);
}

//PROCESAR RESPUESTA XML DEL API
private List<string> ProcesarRespuestaXml(string respuestaXml, List<GuiaInfo> reporte)
{
    var alertas = new List<string>();

    XDocument doc;
    try
    {
        doc = XDocument.Parse(respuestaXml);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error al parsear XML: {ex.Message}");
        alertas.Add("Error al procesar XML.");
        return alertas;
    }

    var resultados = doc.Descendants().Where(x => x.Name.LocalName == "EstadosGuias").ToList();
    Console.WriteLine($"Guías encontradas en respuesta XML: {resultados.Count}");

    foreach (var info in resultados)
    {
        var guia = info.Elements().FirstOrDefault(e => e.Name.LocalName == "Guia")?.Value;
        var estado = info.Elements().FirstOrDefault(e => e.Name.LocalName == "Estado_Envio")?.Value;
        var fechaEntrega = info.Elements().FirstOrDefault(e => e.Name.LocalName == "Fecha_Entrega")?.Value;
        var novedad = info.Elements().FirstOrDefault(e => e.Name.LocalName == "Novedad")?.Value;

        guia = Regex.Replace(guia ?? "", @"[^\d]", "").Trim();

        Console.WriteLine($"Guia: {guia} — Estado: {estado} — FechaEntrega: {fechaEntrega} — Novedad: {novedad}");

        reporte.Add(new GuiaInfo
        {
            NumeroGuia = guia,
            OrdenDeServicio = _db.ObtenerOdsPorGuia(guia),
            Estado = estado ?? "",
            Novedades = novedad ?? "",
            FechaEntrega = fechaEntrega ?? ""
        });
    }

    return alertas;
}
}
}
