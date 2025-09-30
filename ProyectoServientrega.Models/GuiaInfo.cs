public class GuiaInfo
{
    public string NumeroGuia { get; set; }
    public string OrdenDeServicio { get; set; }
    public string Segmento { get; set; }

    // Datos que vienen del API de Servientrega
    public string CiudadRemitente { get; set; }
    public string FechaEnvio { get; set; }
    public string EstadoActual { get; set; }
    public string FechaEntrega { get; set; }
    public string Novedad { get; set; }
}