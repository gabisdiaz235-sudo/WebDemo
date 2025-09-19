using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;
using System.Text.Json;
using static WebDemo.Controllers.MyController;

namespace WebDemo.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class MyController : ControllerBase
    {
        private const string InicioSesionCacheKey = "InicioSesionDatos";
        private const string DatosMauiCacheKey = "DatosMauiQueue";
        private const string DatosEmpleadoCacheKey = "DatosEmpleadoQueue";
        private const string coordenadasRadioCacheKey = "coordenadasRadioQueue";

        private readonly ILogger<MyController> _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly object _inicioSesionLock = new object();
        private readonly object _datosMauiLock = new object();
        private readonly object _datosEmpleadoLock = new object();
        private readonly object _coordenadasRadioLock = new object();



        public MyController(ILogger<MyController> logger, IMemoryCache memoryCache)
        {
            _logger = logger;
            _memoryCache = memoryCache;
            /* CoordenadasRadio coordenadasFicticias = new CoordenadasRadio
            {
                Latitud = 40.7128,
                Longitud = -74.0060,
                Radio = 10.0
            };

            EnviarCoordenadasRadio(coordenadasFicticias);*/
        }

        //------------------------------------------------------------------------------------------------------
        [HttpPost("inicio-sesion-maui")]
        public IActionResult InicioSesionMaui([FromBody] dynamic datos)
        {
            lock (_inicioSesionLock)
            {
                try
                {
                    // Intenta deserializar los datos como un objeto de tipo InicioSesion
                    var inicioSesion = JsonSerializer.Deserialize<InicioSesion>(datos.ToString(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (inicioSesion != null)
                    {
                        // Realiza la lógica de procesamiento de datos, si es necesario
                        // Por ejemplo, puedes validar los datos, realizar operaciones, etc.

                        // Genera una clave única para el registro utilizando un GUID
                        inicioSesion.ClaveUnica = Guid.NewGuid().ToString();

                        // Recupera la lista actual del caché o crea una nueva si no existe
                        List<InicioSesion> inicioSesionList = _memoryCache.GetOrCreate(InicioSesionCacheKey, entry => new List<InicioSesion>());

                        // Agrega los nuevos datos a la lista
                        inicioSesionList.Add(inicioSesion);

                        // Actualiza la lista en el caché utilizando la clave única
                        _memoryCache.Set(InicioSesionCacheKey, inicioSesionList);

                        // Retorna un mensaje de solicitud procesando
                        return Ok(inicioSesion.ClaveUnica);
                    }
                    return BadRequest("Tipo de datos no compatible.");
                }
                catch (JsonException ex)
                {
                    Console.WriteLine($"Error de deserialización JSON: {ex.Message}");
                    return BadRequest("Error de deserialización JSON.");
                }
            }
        }
        
        [HttpGet("Obtener-datos-inicio-sesion")]
        public IActionResult ObtenerDatosInicioSesion()
        {
            lock (_inicioSesionLock)
            {
                // Recupera la lista actual del caché
                if (_memoryCache.TryGetValue(InicioSesionCacheKey, out List<InicioSesion> inicioSesionList) && inicioSesionList.Count > 0)
                {
                    // Obtiene el primer elemento de la lista
                    InicioSesion datos = inicioSesionList[0];

                    // Elimina el primer elemento de la lista
                    inicioSesionList.RemoveAt(0);

                    // Elimina la clave única del caché
                    _memoryCache.Remove(datos.ClaveUnica);

                    // Actualiza la lista en el caché
                    _memoryCache.Set(InicioSesionCacheKey, inicioSesionList);

                    return Ok(datos);
                }
            }

            return NotFound("No hay datos de inicio de sesión disponibles.");
        }
        //--------------------------------------------------------------------------------------------------------
        [HttpPost("enviar-idNombre-a-maui")]
        public IActionResult enviarIdNombreMaui([FromBody] dynamic datos)
        {
            var datosEmpleado = JsonSerializer.Deserialize<DatosEmpleado>(datos.ToString(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            lock (_datosEmpleadoLock)
            {

                List<DatosEmpleado> datosEmpleadoList = _memoryCache.GetOrCreate(DatosEmpleadoCacheKey, entry => new List<DatosEmpleado>());

                datosEmpleadoList.Add(datosEmpleado);

                // Actualiza la lista en el caché utilizando la clave única
                _memoryCache.Set(DatosEmpleadoCacheKey, datosEmpleadoList);

                // Retorna un mensaje de solicitud procesando
                return Ok("Datpo Recibidos");
            }
        }


        [HttpGet("IdNombre-maui")]
        public IActionResult IdNombreMaui(string clave)
        {
            lock (_datosEmpleadoLock)
            {
                // Recupera la lista actual del caché
                if (_memoryCache.TryGetValue(DatosEmpleadoCacheKey, out List<DatosEmpleado> datosEmpleadoList) && datosEmpleadoList.Count > 0)
                {
                    // Busca el elemento correspondiente al idUsuario
                    DatosEmpleado datos = datosEmpleadoList.FirstOrDefault(d => d.ClaveUnica == clave);

                    if (datos != null)
                    {
                        // Elimina el elemento de la lista
                        datosEmpleadoList.Remove(datos);

                        // Elimina la clave única del caché
                        _memoryCache.Remove(datos.ClaveUnica);

                        // Actualiza la lista en el caché
                        _memoryCache.Set(DatosEmpleadoCacheKey, datosEmpleadoList);

                        return Ok(datos);
                    }
                }
            }
            var nulll = new
            {
                Nombre = "nada"
            };
            return Ok(nulll);
        }



        //--------------------------------------------------------------------------------------------------------













        [HttpPost("recibir-datos-de-maui")]
        public IActionResult EnviarDatos([FromBody] DatosMaui datos)
        {
            lock (_datosMauiLock)
            {
                // Lógica para procesar datos enviados por la aplicación MAUI
                // Recupera la cola actual del caché o crea una nueva si no existe
                Queue<DatosMaui> datosQueue = _memoryCache.GetOrCreate(DatosMauiCacheKey, entry => new Queue<DatosMaui>());

                // Agrega los nuevos datos a la cola
                datosQueue.Enqueue(datos);

                // Actualiza la cola en el caché
                _memoryCache.Set(DatosMauiCacheKey, datosQueue);
            }

            return Ok("Datos recibidos correctamente");
        }

        [HttpGet("enviar-datos-a-winui")]
        public IActionResult EnviarDatosAWinUI()
        {
            lock (_datosMauiLock)
            {
                // Lógica para obtener datos del servidor y devolverlos al cliente WinUI
                // Recupera la cola actual del caché
                if (_memoryCache.TryGetValue(DatosMauiCacheKey, out Queue<DatosMaui> datosQueue) && datosQueue.Count > 0)
                {
                    // Obtiene el primer elemento de la cola
                    DatosMaui datos = datosQueue.Dequeue();

                    // Actualiza la cola en el caché
                    _memoryCache.Set(DatosMauiCacheKey, datosQueue);

                    return Ok(datos);
                }
            }

            return NotFound("No hay datos disponibles para enviar a WinUI");
        }


        [HttpPost("recibir-coordenadas-radio")]
        public IActionResult EnviarCoordenadasRadio([FromBody] CoordenadasRadio coordenadasRadio)
        {
            // Utiliza una clave única para el caché, ya que solo habrá un paquete de datos
            const string cacheKey = "UnicoPaqueteDatos";

            lock (_coordenadasRadioLock)
            {
                // Recupera la cola actual del caché o crea una nueva si no existe
                Queue<CoordenadasRadio> coordenadasQueue = _memoryCache.GetOrCreate(cacheKey, entry => new Queue<CoordenadasRadio>());

                // Verifica si ya hay datos en la cola
                if (coordenadasQueue.Count > 0 || CoordenadasYaExisten(coordenadasQueue,coordenadasRadio))
                {
                    return Ok("Ya existe un paquete de datos, no se agregaron nuevamente");
                }

                // Agrega las nuevas coordenadas a la cola
                coordenadasQueue.Enqueue(coordenadasRadio);

                // Actualiza la cola en el caché
                _memoryCache.Set(cacheKey, coordenadasQueue);
            }

            return Ok("Coordenadas y radio recibidos correctamente");
        }


        [HttpGet("obtener-coordenadas")]
        public IActionResult ObtenerCoordenadas()
        {
            // Utiliza la misma clave que se usó al enviar las coordenadas
            const string cacheKey = "UnicoPaqueteDatos";

            lock (_coordenadasRadioLock)
            {
                // Recupera la cola actual del caché
                var coordenadasQueue = _memoryCache.Get<Queue<CoordenadasRadio>>(cacheKey);

                if (coordenadasQueue != null && coordenadasQueue.Count > 0)
                {
                    // Retorna la primera coordenada de la cola sin eliminarla
                    var coordenada = coordenadasQueue.Peek();

                    return Ok(coordenada);
                }
            }

            return NotFound("No hay coordenadas disponibles en este momento");
        }






        private bool CoordenadasYaExisten(Queue<CoordenadasRadio> coordenadasQueue, CoordenadasRadio coordenadasRadio)
        {
            // Verifica si las coordenadas ya existen en la cola
            foreach (var coord in coordenadasQueue)
            {
                if (coord.Latitud == coordenadasRadio.Latitud && coord.Longitud == coordenadasRadio.Longitud && coord.Radio == coordenadasRadio.Radio)
                {
                    return true; // Las coordenadas ya existen en la cola
                }
            }

            return false; // Las coordenadas no existen en la cola
        }




        public class InicioSesion 
        {
            public string ClaveUnica { get; set; }
            public string Correo { get; set; }
            public string ContraseñaHash { get; set; }
        }
        public class DatosMaui
        {
            public int EmpleadoID { get; set; }
            public DateTime Fecha { get; set; }
            public DateTime HoraEntrada { get; set; }
            public DateTime HoraSalida { get; set; }
            public double Latitud { get; set; }
            public double Longitud { get; set; }
        }
        public class DatosEmpleado
        {
            public string ClaveUnica { get; set; }
            public int EmpleadoID { get; set; }
            public string Nombre { get; set; }
        }

        public class CoordenadasRadio
        {
            public double Latitud { get; set; }
            public double Longitud { get; set; }
            public double Radio { get; set; }
        }
    }

}

