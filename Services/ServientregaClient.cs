using System.Net.Http;
using System.Text;
using System.Xml.Linq;
using ProyectoServientrega.Models;
using ProyectoServientregaReport.Services;

namespace ProyectoServientrega.Services
{
    public class ServientregaClient
    {
        private readonly HttpClient _httpClient;
        private readonly MySqlService _db;
        private readonly string _soapUrl;

        public ServientregaClient(string soapUrl)
        {
            _soapUrl = soapUrl;
            _httpClient = new HttpClient();
            _db = new MySqlService(); 
        }

        public async Task<List<GuiaDetalle>> ConsultarGuiasDetalleAsync(List<GuiaInfo> guias)
        {
            var resultados = new List<GuiaDetalle>();
            var opcionesParalelas = new ParallelOptions { MaxDegreeOfParallelism = 5 };

            Console.WriteLine($"Iniciando consulta paralela de {guias.Count} guías...");

            await Parallel.ForEachAsync(guias, opcionesParalelas, async (guia, _) =>
            {
                try
                {
                    var requestXml = ConstruirSoapRequest(guia.NumeroGuia!);
                    var responseXml = await EnviarSoapAsync(requestXml);
                    var detalle = ParsearRespuestaXml(responseXml);

                    if (detalle != null)
                    {
                        detalle.OrdenDeServicio = _db.ObtenerOdsPorGuia(guia.NumeroGuia!);
                        detalle.Segmento = _db.ObtenerNombreSegmentoPorOds(detalle.OrdenDeServicio);

                        lock (resultados) // Protegemos escritura en concurrencia
                        {
                            resultados.Add(detalle);
                        }

                        Console.WriteLine($"[{guia.NumeroGuia}] OK - {detalle.EstadoActual}");
                    }
                    else
                    {
                        Console.WriteLine($"[{guia.NumeroGuia}] Sin datos de estado.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[{guia.NumeroGuia}] Error: {ex.Message}");
                }
            });

            Console.WriteLine($"Total guías consultadas exitosamente: {resultados.Count}");
            return resultados;
        }


        private string ConstruirSoapRequest(string numeroGuia)
        {
            return $@"
<soap:Envelope xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance'
               xmlns:xsd='http://www.w3.org/2001/XMLSchema'
               xmlns:soap='http://schemas.xmlsoap.org/soap/envelope/'>
  <soap:Body>
    <ConsultarGuia xmlns='http://servientrega.com/'>
      <NumeroGuia>{numeroGuia}</NumeroGuia>
    </ConsultarGuia>
  </soap:Body>
</soap:Envelope>";
        }

        private async Task<string> EnviarSoapAsync(string xml)
        {
            var content = new StringContent(xml, Encoding.UTF8, "text/xml");
            content.Headers.Clear();
            content.Headers.Add("Content-Type", "text/xml; charset=utf-8");
            content.Headers.Add("SOAPAction", "\"http://servientrega.com/ConsultarGuia\"");

            var response = await _httpClient.PostAsync(_soapUrl, content);

            string responseContent = await response.Content.ReadAsStringAsync();

            response.EnsureSuccessStatusCode();
            return responseContent;
        }

        private GuiaDetalle? ParsearRespuestaXml(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);
                var ns = "http://servientrega.com/";

                var result = doc.Descendants(XName.Get("ConsultarGuiaResult", ns)).FirstOrDefault();
                if (result == null) return null;

                return new GuiaDetalle
                {
                    NumeroGuia = result.Element(XName.Get("NumGui", ns))?.Value ?? "",
                    CiudadRemitente = result.Element(XName.Get("CiuRem", ns))?.Value ?? "",
                    FechaEnvio = result.Element(XName.Get("FecEnv", ns))?.Value ?? "",
                    EstadoActual = result.Element(XName.Get("EstAct", ns))?.Value ?? "",
                    FechaEntrega = result.Element(XName.Get("FecEst", ns))?.Value ?? "",
                    Novedad = result.Descendants(XName.Get("InformacionMov", ns))
                                    .LastOrDefault()?.Element(XName.Get("Observacion", ns))?.Value ?? ""
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parseando XML: {ex.Message}");
                return null;
            }
        }
    }
}
