using MySqlConnector;
using Microsoft.Extensions.Configuration;
using ProyectoServientrega.Models;
using System.Diagnostics;

namespace ProyectoServientregaReport.Services
{
    public class MySqlService
    {
        private readonly string _connectionString;

        public MySqlService()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            _connectionString = configuration.GetConnectionString("MySqlConnection")
                ?? throw new Exception("No se encontró la cadena de conexión.");
        }

        /// <summary>
        /// Obtiene las guías pendientes según el requerimiento:
        /// movimiento.tipo = 0, movimiento.envio IS NOT NULL, movimiento.llegada IS NULL, ods.reparacion IS NULL
        /// </summary>
        public List<GuiaInfo> ObtenerGuiasPendientes()
        {
            var guias = new List<GuiaInfo>();

            try
            {
                using var conn = new MySqlConnection(_connectionString);
                conn.Open();

                string sql = @"
                SELECT 
                    m.guia,
                    o.numero AS ods_numero,
                    s.nombre AS segmento_nombre
                FROM 
                    movimiento m
                JOIN 
                    ods o ON m.ods = o.id
                JOIN 
                    segmento s ON o.segmento = s.id   -- Traemos el nombre del segmento
                WHERE 
                    m.tipo = 1
                    AND m.envio IS NOT NULL
                    AND m.llegada IS NULL
                    AND o.reparacion IS NOT NULL    
                    AND o.eliminado IS NULL
                    AND m.envio >= DATE_SUB(CURDATE(), INTERVAL 90 DAY) -- Solo últimos 90 días
                    AND o.segmento NOT IN (7, 9, 24, 25, 26, 29, 31, 35, 38, 42, 43, 45, 46, 48, 49, 53, 54, 55, 56, 57, 59, 63, 64);
                ";

                var sw = Stopwatch.StartNew();
                using var cmd = new MySqlCommand(sql, conn);
                using var reader = cmd.ExecuteReader();
                sw.Stop();
                Console.WriteLine($"⏱ Tiempo de consulta MySQL: {sw.Elapsed.TotalSeconds} segundos");

                while (reader.Read())
                {
                    guias.Add(new GuiaInfo
                    {
                        NumeroGuia = reader["guia"].ToString()?.Trim(),
                        OrdenDeServicio = reader["ods_numero"].ToString()?.Trim(),
                        Segmento = reader["segmento_nombre"].ToString()?.Trim()
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error en base de datos: {ex.Message}");
            }

            return guias;
        }
    }
}




