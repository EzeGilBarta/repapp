namespace RepApp.Domain.Entities.Sistema;

public class BackupLog
{
    public Guid Id { get; private set; }
    public Guid InstalacionId { get; private set; }
    public TipoBackup Tipo { get; private set; }
    public DateTime Fecha { get; private set; }
    public EstadoBackup Estado { get; private set; }
    public string? RutaArchivo { get; private set; }
    public string? MensajeError { get; private set; }

    // Navigation property
    public Instalacion? Instalacion { get; private set; }

    private BackupLog() { }

    public static BackupLog Crear(
        Guid id,
        Guid instalacionId,
        TipoBackup tipo,
        EstadoBackup estado,
        string? rutaArchivo = null,
        string? mensajeError = null)
    {
        return new BackupLog
        {
            Id = id,
            InstalacionId = instalacionId,
            Tipo = tipo,
            Fecha = DateTime.UtcNow,
            Estado = estado,
            RutaArchivo = rutaArchivo,
            MensajeError = mensajeError
        };
    }
}

public enum TipoBackup
{
    Manual,
    Automatico
}

public enum EstadoBackup
{
    Exitoso,
    Fallido
}
