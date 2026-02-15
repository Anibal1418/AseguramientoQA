using System;
using System.Collections.Generic;
using SaludConecta;
using Xunit;

/*
 * Clase de pruebas unitarias para el caso de uso: "Crear Nota Clínica"
Validamos:
 - Creación exitosa con auditoría
 - Rechazo por rol no autorizado
 - Rechazo por texto inválido
*/
public class HceTests
{
    /*
     * Prueba positiva.
     Verifica que un usuario con rol SPECIALIST pueda crear una nota clínica y que se registre 
     el evento de auditoría correspondiente.
    */
    [Fact]
    public void CreateNote_Ok_AndAudit()
    {
        var notes = new List<Dictionary<string, object>>();
        var audit = new List<Dictionary<string, object>>();
        var now = new DateTime(2026, 2, 15, 11, 5, 0);

        var note = Core.CreateNote(
            notes,
            audit,
            actorId: "D200",
            actorRole: "SPECIALIST",
            patientId: "P050",
            text: "Dx: faringitis.",
            now: now
        );

        // Validamos que la nota tenga ID
        Assert.False(string.IsNullOrWhiteSpace(note.Id));

        // Validamos persistencia
        Assert.Single(notes);

        // Validamos auditoría
        Assert.Single(audit);
        Assert.Equal("NOTE_CREATED", (string)audit[0]["type"]);
        Assert.Equal(note.Id, (string)audit[0]["note_id"]);
    }


    /*
     * Prueba negativa.
    Verifica que un usuario con rol diferente a SPECIALIST no pueda crear notas clínicas.
     */
    [Fact]
    public void CreateNote_Forbidden()
    {
        var notes = new List<Dictionary<string, object>>();
        var audit = new List<Dictionary<string, object>>();
        var now = new DateTime(2026, 2, 15, 11, 5, 0);

        // Esperamos ForbiddenError
        Assert.Throws<ForbiddenError>(() =>
            Core.CreateNote(notes, audit, "A900", "ADMIN", "P050", "No debería.", now)
        );

        // No debe persistir nada
        Assert.Empty(notes);
        Assert.Empty(audit);
    }


    /*
     * Prueba parametrizada.
     Verifica que texto vacío o nulo sea rechazado por validación.
     */
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateNote_EmptyText(string text)
    {
        var notes = new List<Dictionary<string, object>>();
        var audit = new List<Dictionary<string, object>>();
        var now = new DateTime(2026, 2, 15, 11, 5, 0);

        Assert.Throws<ValidationError>(() =>
            Core.CreateNote(notes, audit, "D200", "SPECIALIST", "P050", text, now)
        );

        Assert.Empty(notes);
        Assert.Empty(audit);
    }
}
