using System.Globalization;
using System.Text.Json;

namespace ClaudeAcademyAPI.Services.IATools
{
    internal class IASystemTools
    {
        public string GetCurrentDateTimeTool(IReadOnlyDictionary<string, JsonElement> input)
        {

            string format = input.TryGetValue("date_format", out var f)
                ? f.GetString() ?? "yyyy-MM-dd HH:mm:ss"
                : "yyyy-MM-dd HH:mm:ss";
            if (string.IsNullOrEmpty(format))
            {
                throw new ArgumentException("dateFormat cannot be empty.", nameof(format));
            }
            return DateTime.Now.ToString(format);
        }

        public string PostNewTaskTool(IReadOnlyDictionary<string, JsonElement> input)
        {
            int taskId = input.TryGetValue("task_id", out var tId) ? tId.GetInt32() : 0;
            // Implementación de la herramienta PostNewTaskTool
            return "Nueva tarea creada: " + taskId;
        }

        public string AddDurationToDateTime(IReadOnlyDictionary<string, JsonElement> input)
        {
            if (!input.TryGetValue("datetime", out JsonElement dateTimeElement) ||
                dateTimeElement.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException("'datetime' es obligatorio y debe ser una cadena ISO 8601.", nameof(input));
            }

            if (!input.TryGetValue("duration_seconds", out JsonElement durationElement) ||
                durationElement.ValueKind != JsonValueKind.Number ||
                !durationElement.TryGetInt64(out long durationSeconds))
            {
                throw new ArgumentException("'duration_seconds' es obligatorio y debe ser un entero.", nameof(input));
            }

            DateTime dateTime = DateTime.Parse(
                dateTimeElement.GetString()!,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind);

            return dateTime.AddSeconds(durationSeconds).ToString("o", CultureInfo.InvariantCulture);
        }

        public  string HandleEditorTool(IReadOnlyDictionary<string, JsonElement> input)
        {
            input.TryGetValue("command", out var commandEl);
            input.TryGetValue("path", out var pathEl);
            var command = commandEl.ValueKind == JsonValueKind.String ? commandEl.GetString() : null;
            var filePath = pathEl.ValueKind == JsonValueKind.String ? pathEl.GetString() : null;

            if (command == "view")
            {

            }
            else if (command == "str_replace")
            {
                // Lee y devuelve el contenido del archivo
            }
            else if (command == "create")
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return "Error: se requiere el parámetro 'path'.";
                }

                var fileText = input.TryGetValue("file_text", out var textEl) && textEl.ValueKind == JsonValueKind.String
                    ? textEl.GetString() ?? string.Empty
                    : string.Empty;

                var outputDirectory = Path.Combine("Files", "Output");
                Directory.CreateDirectory(outputDirectory);

                var fullPath = Path.Combine(outputDirectory, Path.GetFileName(filePath));
                File.WriteAllText(fullPath, fileText);

                return $"Archivoc creado exitosamente en: {fullPath}";
            }
            else if (command == "insert")
            {
                // Inserta texto en la ubicación
            }
            return "";
        }
    }
}
