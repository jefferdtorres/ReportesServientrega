import smtplib
from email.message import EmailMessage
import ssl
import os

# 🔎 Ruta del archivo de reporte generado por tu app C#
directorio_actual = os.path.dirname(os.path.abspath(__file__))
archivo_reporte = os.path.join(directorio_actual, 'reporte_guias.csv')

# 📧 Configuración del correo
remitente = "woden.botit@woden.com.co"
destinatarios = ["osvelasquez@woden.com.co","maariza@woden.com.co","dmonsalve@woden.com.coe","yabasto@woden.com.co","analista.distribucionmovil@woden.com.co"]
asunto = "Reporte de guías insertadas - Consulta Servientrega"
mensaje = """
Hola equipo,

Se adjunta el archivo con las guías que fueron actualizadas en la base de datos tras el consumo del API de Servientrega.
Por favor, no responder a este correo. Cualquier duda comunicarla al área de tecnología.

Saludos,
Sistema de Automatización Woden
"""

def enviar_correo():
    print(f"Verificando archivo: {archivo_reporte}")
    
    if not os.path.exists(archivo_reporte):
        print(f"Archivo no encontrado: {archivo_reporte}")
        return

    msg = EmailMessage()
    msg['Subject'] = asunto
    msg['From'] = remitente
    msg['To'] = ", ".join(destinatarios)
    msg.set_content(mensaje)

    # 📎 Adjuntar archivo CSV
    with open(archivo_reporte, 'rb') as f:
        contenido = f.read()
        msg.add_attachment(contenido, maintype='application', subtype='octet-stream', filename='reporte_guias.csv')

    try:
        with smtplib.SMTP('smtp.office365.com', 587) as smtp:
            smtp.starttls(context=ssl.create_default_context())
            smtp.login(remitente, 'Nay25140@*') 
            smtp.send_message(msg)
            print("Correo enviado exitosamente.")
    except Exception as e:
        print(f"Error al enviar el correo: {e}")

if __name__ == "__main__":
    enviar_correo()
