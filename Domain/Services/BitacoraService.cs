using System;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using DimiVoestalpine.Repositories;
using Microsoft.JSInterop;

public class BitacoraService : IDisposable
{
    private readonly BitacoraRepository _bitacoraRepository;
    private readonly IJSRuntime _jsRuntime;
    private Timer _turnoTimer;

    public BitacoraService(BitacoraRepository bitacoraRepository, IJSRuntime jsRuntime)
    {
        _bitacoraRepository = bitacoraRepository;
        _jsRuntime = jsRuntime;
    }

    public void StartTurnoTimer()
    {
        var timeUntilEndOfTurn = GetTimeUntilEndOfTurn();
        _turnoTimer = new Timer(timeUntilEndOfTurn.TotalMilliseconds);
        _turnoTimer.Elapsed += OnTurnoEnd;
        _turnoTimer.AutoReset = false; // Solo se ejecuta una vez
        _turnoTimer.Start();
    }

    private TimeSpan GetTimeUntilEndOfTurn()
    {
        var now = DateTime.Now.TimeOfDay;

        // Horarios de finalización de los turnos
        var turno1End = new TimeSpan(12, 30, 0); // 12:30:00
        var turno2End = new TimeSpan(22, 0, 0);  // 22:00:00
        var turno3End = new TimeSpan(6, 0, 0); // 05:59:59

        // Calcular el tiempo restante para el final del turno actual
        if (now < turno1End)
        {
            return turno1End - now;
        }
        else if (now < turno2End)
        {
            return turno2End - now;
        }
        else if (now < turno3End)
        {
            return turno3End - now;
        }
        else
        {
            // Si es después del Turno 3, calcular para el final del Turno 1 del día siguiente
            return turno1End + TimeSpan.FromHours(24) - now;
        }
    }

    private async void OnTurnoEnd(object sender, ElapsedEventArgs e)
    {
        // Obtener el turno que acaba de terminar
        var turnoAnterior = GetPreviousTurno();

        // Generar el archivo TXT para el turno que acaba de terminar
        await GenerarArchivoTxtAutomatico(turnoAnterior);

        // Reprogramar el temporizador para el final del próximo turno
        StartTurnoTimer();
    }

    private string GetPreviousTurno()
    {
        var now = DateTime.Now.TimeOfDay;

        if (now >= new TimeSpan(6, 0, 0) && now <= new TimeSpan(14, 30, 0))
            return "1";
        else if (now >= new TimeSpan(12, 31, 0) && now <= new TimeSpan(22, 0, 0))
            return "2";
        else
            return "3";
    }

    private async Task GenerarArchivoTxtAutomatico(string turno)
    {
        var data = await _bitacoraRepository.GetbitacoraAsync();

        if (data == null || !data.Any())
        {
            return;
        }

        // Filtrar los registros por la fecha actual
        var fechaActual = DateTime.Today;
        var registrosFiltrados = data.Where(registro =>
        {
            var fechaRegistro = registro.FechaHora?.Date;
            return fechaRegistro == fechaActual;
        }).ToList();

        // Filtrar los registros por el turno que acaba de terminar
        registrosFiltrados = registrosFiltrados.Where(registro =>
        {
            var horaRegistro = registro.FechaHora?.TimeOfDay;
            if (!horaRegistro.HasValue) return false;

            switch (turno)
            {
                case "1":
                    return horaRegistro >= new TimeSpan(6, 0, 0) && horaRegistro <= new TimeSpan(12, 30, 0);
                case "2":
                    return horaRegistro >= new TimeSpan(12, 31, 0) && horaRegistro <= new TimeSpan(22, 0, 0);
                case "3":
                    return horaRegistro >= new TimeSpan(22, 1, 0) || horaRegistro <= new TimeSpan(5, 59, 59);
                default:
                    return true;
            }
        }).ToList();

        // Crear el contenido del archivo TXT
        var contenidoTxt = new System.Text.StringBuilder();
        contenidoTxt.AppendLine($"Turno: {GetTurnoDescription(turno)}");
        contenidoTxt.AppendLine($"Fecha de generación: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")}");
        contenidoTxt.AppendLine();

        foreach (var registro in registrosFiltrados)
        {
            var fecha = registro.FechaHora?.ToString("dd/MM/yyyy") ?? "";
            var hora = registro.FechaHora?.ToString("HH:mm:ss") ?? "";

            contenidoTxt.AppendLine(
                fecha + ", " +
                hora + ", " +
                (registro.Orden?.ToString() ?? "") + ", " +
                (registro.TipoMaterial ?? "") + ", " +
                (registro.Componente ?? "") + ", " +
                (registro.PesoReal?.ToString("F2") + " Kgs")
            );
        }

        // Crear el nombre del archivo con la fecha y el turno
        var fileName = $"Bitacora_{fechaActual.ToString("yyyyMMdd")}_{GetTurnoDescription(turno).Replace(" ", "_")}.txt";

        // Descargar el archivo
        var fileContent = System.Text.Encoding.UTF8.GetBytes(contenidoTxt.ToString());
        await _jsRuntime.InvokeVoidAsync("BlazorDownloadFile", fileName, "text/plain", fileContent);
    }

    private string GetTurnoDescription(string turno)
    {
        switch (turno)
        {
            case "1":
                return "Turno 1 (06:00 - 12:30)";
            case "2":
                return "Turno 2 (12:31 - 22:00)";
            case "3":
                return "Turno 3 (22:01 - 05:59)";
            default:
                return "Todos los turnos";
        }
    }

    public void Dispose()
    {
        _turnoTimer?.Stop();
        _turnoTimer?.Dispose();
    }
}
