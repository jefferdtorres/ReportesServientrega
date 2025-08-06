/**/
using MySqlConnector;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using ProyectoServientrega.Models;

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

        public List<GuiaInfo> ObtenerGuiasValidasParaAuditoria()
        {
            var guiasValidas = new List<GuiaInfo>();

            try
            {
                using var conn = new MySqlConnection(_connectionString);
                conn.Open();

                string sql = @"
              SELECT 
                    m.guia, 
                    m.ods, 
                    m.envio, 
                    m.llegada
                FROM 
                    movimiento m
                JOIN 
                    ods o ON m.ods = o.id
                JOIN (
                    SELECT 
                        DATE_SUB(MAX(llegada), INTERVAL 3 DAY) AS umbral_llegada,
                        DATE_SUB(MAX(envio), INTERVAL 90 DAY) AS umbral_envio
                    FROM movimiento
                    WHERE llegada IS NOT NULL 
                      AND llegada <> ''
                      AND llegada <= CURDATE()  -- ← solo fechas ""reales""
                ) AS refs ON 1=1
                WHERE 
                    m.tipo IN (0, 1)
                    AND m.llegada IS NOT NULL 
                    AND m.llegada <> ''
                    AND m.llegada >= refs.umbral_llegada
                    AND (o.revision IS NULL OR o.revision = '')
                    AND (o.reparacion IS NULL OR o.reparacion = '')
                    AND m.envio >= refs.umbral_envio
                    AND o.segmento NOT IN (7, 24, 25, 26, 29, 35, 48, 49, 53, 55, 56, 57, 59, 64);
                    ";
                /*
                  SELECT m.guia, m.ods, m.envio, m.llegada
                   FROM movimiento m
                   JOIN ods o ON m.ods  = o.id
                       WHERE m.tipo IN (0, 1)
                       AND (m.llegada IS NULL OR m.llegada = '')
                           AND m.envio >= CURDATE() - INTERVAL 90 DAY
                             AND o.segmento NOT IN (7, 24, 25, 26, 29, 35, 48, 49, 53, 55, 56, 57, 59, 64);
               */

                using var cmd = new MySqlCommand(sql, conn);
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    var guia = new GuiaInfo
                    {
                        NumeroGuia = reader["guia"].ToString()?.Trim(),
                        OrdenDeServicio = reader["ods"].ToString()?.Trim(),
                        FechaEnvio = reader["envio"].ToString()?.Trim(),
                        FechaLlegada = reader["llegada"].ToString()?.Trim()
                    };

                    if (Regex.IsMatch(guia.NumeroGuia ?? "", @"^\d{9,15}$"))
                        guiasValidas.Add(guia);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error en base de datos: {ex.Message}");
            }

            return guiasValidas;
        }

        public string ObtenerOdsPorGuia(string guia)
        {
            try
            {
                using var conn = new MySqlConnection(_connectionString);
                conn.Open();

                string sql = @"
                    SELECT ods
                    FROM movimiento
                    WHERE guia = @guia
                    LIMIT 1;
                ";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@guia", guia);

                var resultado = cmd.ExecuteScalar();
                return resultado?.ToString() ?? "Sin ODS";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error consultando ODS para guía {guia}: {ex.Message}");
                return "Error";
            }
        }

        public string ObtenerNombreSegmentoPorOds(string ods)
        {
            try
            {
                using var conn = new MySqlConnection(_connectionString);
                conn.Open();

                string sql = @"
                    SELECT s.nombre
                    FROM ods o
                    JOIN segmento s ON o.segmento = s.id
                    WHERE o.id = @ods
                    LIMIT 1;
                ";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@ods", ods);

                var resultado = cmd.ExecuteScalar();
                return resultado?.ToString() ?? "Sin segmento";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error consultando segmento para ODS {ods}: {ex.Message}");
                return "Error";
            }
        }

        public string ObtenerNumeroOdsPorId(string idOds)
        {
            try
            {
                using var conn = new MySqlConnection(_connectionString);
                conn.Open();

                string sql = @"
                    SELECT numero
                    FROM ods
                    WHERE id = @idOds
                    LIMIT 1;
                ";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@idOds", idOds);

                var resultado = cmd.ExecuteScalar();
                return resultado?.ToString() ?? "Sin número ODS";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error consultando número de ODS para id {idOds}: {ex.Message}");
                return "Error";
            }
        }
    }
}



