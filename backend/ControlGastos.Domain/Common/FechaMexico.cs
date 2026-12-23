namespace ControlGastos.Domain.Common;

public static class FechaMexico
{
    public static DateTimeOffset Ahora() => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-6));
}