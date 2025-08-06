using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace ProyectoServientrega.Utils
{
    public static class SoapHelper
    {
        public static async Task<string> EnviarSoapRequest(string url, string soapAction, string xmlPayload)
        {
            using var httpClient = new HttpClient();

            var contenido = new StringContent(xmlPayload, Encoding.UTF8, "text/xml");
            contenido.Headers.Clear();
            contenido.Headers.Add("Content-Type", "text/xml; charset=utf-8");
            contenido.Headers.Add("SOAPAction", $"\"{soapAction}\"");

            var respuesta = await httpClient.PostAsync(url, contenido);

            if (!respuesta.IsSuccessStatusCode)
            {
                var errorContent = await respuesta.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Código {respuesta.StatusCode} — {errorContent}");
            }

            return await respuesta.Content.ReadAsStringAsync();
        }
    }
}
