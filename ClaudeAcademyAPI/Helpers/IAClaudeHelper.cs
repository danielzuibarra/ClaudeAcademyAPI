using Anthropic.Models.Messages;
using ClaudeAcademyAPI.Services.IATools;
using System.Text.Json;

namespace ClaudeAcademyAPI.Helpers
{
    public class IAClaudeHelper
    {
        public string ExecuteTool(string name, IReadOnlyDictionary<string, JsonElement> input)
        {
            IASystemTools iASystemTools = new IASystemTools();
            try
            {
                switch (name)
                {
                    case "get_current_datetime":
                        return iASystemTools.GetCurrentDateTimeTool(input);
                    case "post_new_task":
                        return iASystemTools.PostNewTaskTool(input);
                    case "add_duration_to_datetime":
                        return iASystemTools.AddDurationToDateTime(input);
                    case "str_replace_based_edit_tool":
                        return iASystemTools.HandleEditorTool(input);
                    default:
                        return $"Herramienta desconocida: {name}";
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public List<ToolUnion> ToolsDefinition()
        {
            return [
                new ToolUnion(
                    new Tool(){
                        Name = "get_current_datetime",
                        Description = "Devuelve la fecha y hora actuales del sistema local, formateadas según el patrón de fecha indicado. Úsala cuando el usuario necesite saber la hora o fecha actual, o cuando se requiera un timestamp con un formato específico. No requiere conexión a internet y refleja la zona horaria del servidor donde se ejecuta.",
                        InputSchema = new InputSchema()
                        {
                            Type = JsonSerializer.SerializeToElement("object"),
                            Properties = new Dictionary<string, JsonElement>
                            {
                                ["date_format"] = JsonSerializer.SerializeToElement(
                                    new { type = "string",
                                        description = "Patrón de formato de fecha y hora compatible con DateTime.ToString() de .NET (por ejemplo, 'yyyy-MM-dd HH:mm:ss' o 'dd/MM/yyyy'). Debe ser una cadena no vacía. Si se omite, se usa 'yyyy-MM-dd HH:mm:ss'."
                                        }),
                            },
                            Required = [],
                        }

                    }
                    ),
                    new ToolUnion(
                        new Tool(){
                            Name = "post_new_task",
                            Description = "Crea una nueva tarea en el sistema de gestión de tareas. Úsala cuando el usuario quiera registrar una nueva tarea o actividad. Devuelve un mensaje de confirmación con el ID de la tarea creada.",
                            InputSchema = new InputSchema()
                            {
                                Type = JsonSerializer.SerializeToElement("object"),
                                Properties = new Dictionary<string, JsonElement>
                                {
                                    ["task_id"] = JsonSerializer.SerializeToElement(
                                        new { type = "integer",
                                            description = "Identificador único de la tarea a crear. Debe ser un número entero positivo."
                                            }),
                                },
                                Required = [],
                            }
                        }
                        ),
                    new ToolUnion (
                        new Tool(){
                            Name = "add_duration_to_datetime",
                            Description = "Suma una duración en segundos a una fecha y hora dadas. Úsala cuando el usuario necesite calcular un nuevo timestamp basado en un tiempo inicial y una duración. Devuelve la nueva fecha y hora resultante.",
                            InputSchema = new InputSchema()
                            {
                                Type = JsonSerializer.SerializeToElement("object"),
                                Properties = new Dictionary<string, JsonElement>
                                {
                                    ["datetime"] = JsonSerializer.SerializeToElement(
                                        new { type = "string",
                                            description = "Fecha y hora inicial en formato ISO 8601 (por ejemplo, '2024-06-01T12:00:00')."
                                            }),
                                    ["duration_seconds"] = JsonSerializer.SerializeToElement(
                                        new { type = "integer",
                                            description = "Duración a sumar en segundos. Debe ser un número entero positivo o negativo."
                                            }),
                                },
                                Required = [],
                            }
                        }
                        ),
                    new ToolUnion (
                        new ToolTextEditor20250728 {MaxCharacters = 10000}
                        ),
                    new ToolUnion (
                        new CodeExecutionTool20250825 (){CacheControl = new CacheControlEphemeral()}
                        )
                        /*,
                    new ToolUnion (
                        new WebSearchTool20260318() {MaxUses = 3, BlockedDomains =["www.untrusted.com"],  } // Removed due expensive costs of use. $10 USD por cada 1,000 búsquedas. más los costos estándar de tokens por el contenido generado por la búsqueda.
                        )*/
                ];
        }
    }
}
