using System;
using System.Collections.Generic;
using SaludConecta;
using Xunit;

/*
 * Clase de pruebas unitarias para el caso de uso: Crear Cita Médica
 Aquí validamos:
 - Flujo exitoso
 - Conflicto de horario
 - Rango de tiempo inválido
*/
public class AgendaTests
{
    /*
     * Prueba positiva.
     Verifica que una cita válida, sin conflicto y en el futuro, se cree correctamente y se almacene en memoria.
    */
    [Fact]
    public void CreateAppointment_Ok()
    {
        var existing = new List<Dictionary<string, object>>();
        var now = new DateTime(2026, 2, 15, 9, 0, 0);

        var appt = Core.CreateAppointment(
            existing,
            "P001",
            "S010",
            new DateTime(2026, 2, 15, 10, 0, 0),
            new DateTime(2026, 2, 15, 10, 30, 0),
            now
        );

        // Validamos que el ID se haya generado
        Assert.False(string.IsNullOrWhiteSpace(appt.Id));

        // Validamos que se haya persistido en la lista simulada
        Assert.Single(existing);
        Assert.Equal(appt.Id, (string)existing[0]["id"]);
    }


    /*
     * Prueba negativa.
     Verifica que no se permita crear una cita si existe solapamiento con otra del mismo especialista.
    */
    [Fact]
    public void CreateAppointment_Conflict()
    {
        var existing = new List<Dictionary<string, object>>
        {
            new()
            {
                ["id"] = "A1",
                ["patient_id"] = "PX",
                ["specialist_id"] = "S010",
                ["start"] = new DateTime(2026, 2, 15, 10, 0, 0),
                ["end"] = new DateTime(2026, 2, 15, 10, 30, 0),
            }
        };

        var now = new DateTime(2026, 2, 15, 9, 0, 0);

        // Esperamos excepción de conflicto
        Assert.Throws<ConflictError>(() =>
            Core.CreateAppointment(
                existing,
                "P002",
                "S010",
                new DateTime(2026, 2, 15, 10, 15, 0),
                new DateTime(2026, 2, 15, 10, 45, 0),
                now
            )
        );

        // No debe agregarse una nueva cita
        Assert.Single(existing);
    }


    /*
     * Prueba parametrizada.
     Verifica que rangos de tiempo inválidos generen error de validación.
     */
    [Theory]
    [InlineData("2026-02-15T10:00:00", "2026-02-15T10:00:00")] // igual inicio y fin
    [InlineData("2026-02-15T11:00:00", "2026-02-15T10:00:00")] // invertido
    public void CreateAppointment_InvalidRange(string startIso, string endIso)
    {
        var existing = new List<Dictionary<string, object>>();
        var now = new DateTime(2026, 2, 15, 9, 0, 0);

        var start = DateTime.Parse(startIso);
        var end = DateTime.Parse(endIso);

        // Esperamos ValidationError
        Assert.Throws<ValidationError>(() =>
            Core.CreateAppointment(existing, "P001", "S010", start, end, now)
        );

        Assert.Empty(existing);
    }
}
