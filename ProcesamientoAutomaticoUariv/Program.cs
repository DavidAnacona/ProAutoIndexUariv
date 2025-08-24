using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EnviarArchivosEndpoint
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Ingrese la ruta de la carpeta:");
            string carpeta = Console.ReadLine();

            if (!Directory.Exists(carpeta))
            {
                Console.WriteLine("La carpeta no existe.");
                return;
            }

            // Obtener todos los archivos PDF en la carpeta y subcarpetas
            string[] archivos = Directory.GetFiles(carpeta, "*.pdf", SearchOption.AllDirectories);

            if (archivos.Length == 0)
            {
                Console.WriteLine("No se encontraron archivos PDF en la carpeta ni en sus subcarpetas.");
                return;
            }

            using HttpClient client = new HttpClient();
            string endpointUrl = "http://localhost/api/Index2/ProcesarExpediente";
            string logFallidosPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fallidos.txt");

            foreach (var archivo in archivos)
            {
                int intentos = 0;
                bool exito = false;

                while (intentos < 10 && !exito)
                {
                    try
                    {
                        Console.WriteLine($"Enviando ruta: {archivo}");

                        var contenido = new StringContent(JsonSerializer.Serialize(archivo), Encoding.UTF8, "application/json");

                        HttpResponseMessage response = await client.PostAsync(endpointUrl, contenido);
                        string respuesta = await response.Content.ReadAsStringAsync();

                        if (response.IsSuccessStatusCode)
                        {
                            Console.WriteLine($"✅ Procesado exitosamente: {archivo}");
                            exito = true;
                            await Task.Delay(15000); // Espera entre archivos
                        }
                        else
                        {
                            throw new Exception($"Código de respuesta: {response.StatusCode}, Respuesta: {respuesta}");
                        }
                    }
                    catch (Exception ex)
                    {
                        intentos++;
                        Console.WriteLine($"❌ Error al enviar {archivo} (intento {intentos}/10): {ex.Message}");
                        await Task.Delay(3000); // Espera entre reintentos
                    }
                }

                if (!exito)
                {
                    Console.WriteLine($"⚠️ No se pudo procesar el archivo después de 10 intentos: {archivo}");
                    await File.AppendAllTextAsync(logFallidosPath, archivo + Environment.NewLine);
                }
            }

            Console.WriteLine("Proceso finalizado.");
        }
    }
}