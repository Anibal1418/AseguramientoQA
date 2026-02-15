using System;
using System.Collections.Generic;

namespace SaludConecta;

/*
 Excepciones de dominio.
 Representan errores controlados de negocio que pueden ocurrir durante la ejecución de los casos de uso.
*/
public class ValidationError : Exception 
{ 
    public ValidationError(string m) : base(m) {} 
}

public class ConflictError : Exception 
{ 
    public ConflictError(string m) : base(m) {} 
}

public class ForbiddenError : Exception 
{ 
    public ForbiddenError(string m) : base(m) {} 
}

/*
 * Entidad Appointment.
 Representa una cita médica dentro del sistema.
 Es inmutable porque una vez creada no debería modificarse arbitrariamente en una prueba unitaria simple.
*/
public record Appointment(
    string Id,
    string PatientId,
    string SpecialistId,
    DateTime Start,
    DateTime End
);

/*
 * Entidad ClinicalNote.
 Representa una nota clínica creada por un especialista y asociada a un paciente.
*/
public record ClinicalNote(
    string Id,
    string PatientId,
    string AuthorId,
    string Text,
    DateTime CreatedAt
);


/*
 * Clase estática Core.
 Contiene la lógica mínima de negocio para simular los dos casos de uso:
 1. Crear cita
 2. Crear nota clínica
 No usamos repositorios reales ni base de datos.
 Utilizamos listas en memoria para mantener el proyecto simple.
*/
public static class Core
{
    /*
     * Método CreateAppointment
     Simula la creación de una cita médica validando:
     - Que los IDs no estén vacíos
     - Que el rango de tiempo sea válido
     - Que la cita no esté en el pasado
     - Que no exista conflicto de horario con el mismo especialista

     * existingAppointments: Lista en memoria que simula la base de datos.
    */
    public static Appointment CreateAppointment(
        List<Dictionary<string, object>> existingAppointments,
        string patientId,
        string specialistId,
        DateTime start,
        DateTime end,
        DateTime now
    )
    {
        // Validación básica de datos obligatorios
        if (string.IsNullOrWhiteSpace(patientId) || string.IsNullOrWhiteSpace(specialistId))
            throw new ValidationError("Faltan IDs");

        // Validación del rango de tiempo
        if (start >= end)
            throw new ValidationError("Rango de tiempo inválido");

        // No permitir citas en el pasado
        if (start < now)
            throw new ValidationError("No puede ser en el pasado");

        // Validación de conflicto de horario
        foreach (var ap in existingAppointments)
        {
            if ((string)ap["specialist_id"] == specialistId)
            {
                var apStart = (DateTime)ap["start"];
                var apEnd = (DateTime)ap["end"];

                // Regla de solapamiento
                var overlaps = start < apEnd && end > apStart;

                if (overlaps)
                    throw new ConflictError("Entrada de tiempo no disponible");
            }
        }

        // Generación del identificador único
        var id = Guid.NewGuid().ToString();

        // Creación de la entidad Appointment
        var appt = new Appointment(id, patientId, specialistId, start, end);

        // Persistencia simulada en memoria
        existingAppointments.Add(new Dictionary<string, object>
        {
            ["id"] = id,
            ["patient_id"] = patientId,
            ["specialist_id"] = specialistId,
            ["start"] = start,
            ["end"] = end
        });

        return appt;
    }


    /*
     * Método CreateNote
     Simula la creación de una nota clínica validando:
     - Datos obligatorios
     - Que el texto no esté vacío
     - Que solo el rol SPECIALIST pueda crear notas

     * notes:
     Lista en memoria que simula almacenamiento de notas.

     * audit:
     Lista en memoria que simula el registro de auditoría.
    */
    public static ClinicalNote CreateNote(
        List<Dictionary<string, object>> notes,
        List<Dictionary<string, object>> audit,
        string actorId,
        string actorRole,
        string patientId,
        string text,
        DateTime now
    )
    {
        // Validación de datos obligatorios
        if (string.IsNullOrWhiteSpace(actorId) || string.IsNullOrWhiteSpace(patientId))
            throw new ValidationError("Faltan IDs");

        // Validación de texto obligatorio
        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationError("Texto vacío");

        // Validación de autorización 
        if (actorRole != "SPECIALIST")
            throw new ForbiddenError("PROHIBIDO");

        // Generación de ID único
        var id = Guid.NewGuid().ToString();

        // Creación de la entidad nota
        var note = new ClinicalNote(id, patientId, actorId, text, now);

        // Persistencia simulada
        notes.Add(new Dictionary<string, object>
        {
            ["id"] = id,
            ["patient_id"] = patientId,
            ["author_id"] = actorId,
            ["text"] = text,
            ["created_at"] = now
        });

        // Registro de auditoría 
        audit.Add(new Dictionary<string, object>
        {
            ["type"] = "NOTE_CREATED",
            ["actor_id"] = actorId,
            ["patient_id"] = patientId,
            ["note_id"] = id
        });

        return note;
    }
}
