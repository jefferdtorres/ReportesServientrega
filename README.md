# ConsultaGuiasServientrega

Aplicación de consola en .NET 8 que automatiza la consulta de estado de guías a través del servicio SOAP de Servientrega, y genera un reporte con la información consolidada. El archivo generado se envía automáticamente por correo electrónico al equipo correspondiente.

---

## 🔄 Flujo General

1. **Carga configuración (`appsettings.json`)**:
   - Cadena de conexión a MySQL (`MySqlConnection`)
   - Endpoint SOAP de Servientrega (`Servientrega:SoapEndpoint`)

2. **Obtención de guías válidas desde MySQL**:
   - Se consulta la base de datos para obtener las guías que no tienen fecha de entrega.
   - Las guías se encapsulan en objetos `GuiaInfo`.

3. **Consulta al servicio SOAP de Servientrega**:
   - Se envía una solicitud SOAP por cada guía.
   - Se obtiene información como: ciudad de origen, fecha de envío, estado, fecha de entrega, novedad, etc.
   - Se encapsula la respuesta en objetos `GuiaDetalle`.

4. **Cruce con base de datos (ODS y segmento)**:
   - Se extrae el ODS y nombre del segmento desde MySQL usando `MySqlService`.

5. **Generación de reporte CSV**:
   - Se genera un archivo `reporte_estados_guias.csv` con los detalles completos.
   - El archivo se guarda en la ruta indicada (OneDrive u otra ruta de red compartida).

6. **Envío del reporte por correo**:
   - Un script Python (`enviar_reporte_guias.py`) se ejecuta automáticamente al finalizar el proceso.
   - El archivo CSV es adjuntado y enviado a los destinatarios configurados.

---

## 🧩 Estructura de carpetas

ProyectoServientrega/
│
├── Models/
│ └── GuiaInfo.cs
│ └── GuiaDetalle.cs
│
├── Services/
│ └── MySqlService.cs
│ └── ServientregaClient.cs
│
├── Extras/
│ └── enviar_reporte_guias.py
│ └── reporte_estados_guias.csv (salida)
│
├── Program.cs
├── appsettings.json
└── README.md


---

## 🛠️ Tecnologías Usadas

- **.NET 8 (Console App)**
- **C#** para lógica de negocio
- **Python** para envío de correos
- **MySQL** como base de datos origen
- **SOAP** para consumo del API de Servientrega
- **Task Scheduler (Windows)** para automatización

---

## 📍 Ruta de ejecución sugerida (servidor)

C:\Automatizacion\ConsultaGuiasServientrega\


---

## 📨 Salida esperada

Un archivo CSV con el siguiente formato:

| NumeroGuia | OrdenDeServicio | Segmento | CiudadRemitente | FechaEnvio | EstadoActual | FechaEntrega | Novedad |
|------------|------------------|----------|------------------|-------------|---------------|---------------|----------|
| 736123456 | 123456 | Segmento A | BOGOTÁ | 2025-07-20 | ENTREGADO | 2025-07-23 | --- |

---

## 🤝 Autor

**Woden Tecnología - Automatización**
- Contacto: `jdtorres@woden.com.co`
- Script mantenido por: `woden.botit@woden.com.co`
