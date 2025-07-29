import smtplib
from email.message import EmailMessage
import ssl
import os

directorio_actual = os.path.dirname(os.path.abspath(__file__))
archivo_reporte = r"C:\Users\jd.torres\Documents\Job\ProyectoServientregaReport\ProyectoServientregaReport\bin\Debug\net8.0\Extras\reporte_estados_guias.csv"


remitente = "woden.botit@woden.com.co"
destinatarios = ["osvelasquez@woden.com.co"]
asunto = "Reporte Estado de guías - Appi Servientrega"
mensaje = """
Hola equipo,

Se adjunta el archivo con el Estado de guías tras el consumo del API de Servientrega.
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

    # 🔍 Imprimir cómo queda el campo To
    print(f"Enviando correo a: {repr(msg['To'])}")

    with open(archivo_reporte, 'rb') as f:
        contenido = f.read()
        msg.add_attachment(contenido, maintype='application', subtype='octet-stream', filename='reporte_estados_guias.csv')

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
