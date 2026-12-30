using Anthropic.Models.Beta.Messages;
using Anthropic.Models.Messages;
using ClaudeAcademyAPI.Helpers;
using ClaudeAcademyAPI.Services;
using ClaudeAcademyAPI.Tools;
using System.Text.Json;

class Program
{
    static async Task Main(string[] args)
    {
        // await Chat(); // Uncomment this line to enable the chat functionality
        // Evaluation(); // Uncomment this line to enable the evaluation functionality
        //await IATools(); // Uncomment this line to enable the tools functionality
        // await RAGTest(); // Uncomment this line to enable the VoyageAI test functionality
        await ClaudeChatBeta(); // Uncomment this line to enable the beta chat functionality
        // await ClaudeAgent();
        // await ClaudeVision();

        // await ClaudeChat();

    }

    public static async Task ClaudeVision()
    {
        var serviceClaude = new IAClaudeServices();
        var messages = new List<MessageParam>();

        messages.Add(new UserMessageParam
        {
            Content = new List<ContentBlockParam>
            {
                /*new ContentBlockParam(new ImageBlockParam(
                    new ImageBlockParamSource(new UrlImageSource()
                    {
                        Url = "https://platform.claude.com/docs/images/vision-example.jpg"
                    })
                )),
                new ContentBlockParam(new TextBlockParam("Describe this image"))
                ,*/
                new ContentBlockParam(new DocumentBlockParam
                    {
                        Title = "sample.pdf",
                        Source = new UrlPdfSource
                        {
                            Url = "https://pdfobject.com/pdf/sample.pdf",
                        },
                        Citations = new CitationsConfigParam(){Enabled = true}
                    }),
                new ContentBlockParam(new TextBlockParam()
                {
                    Text = "Summerize this pdf",
                    CacheControl = new CacheControlEphemeral()
                })
            },
        });

        var response = await serviceClaude.ClaudeVision(messages);
        Console.WriteLine("Claude: " + response.ToText());
    }

    public static async Task ClaudeAgent()
    {
        var serviceClaude = new IAClaudeServices();
         await serviceClaude.ClaudeAgent();
    }
    public static async Task RAGTest()
    {
        var serviceClaude = new IAClaudeServices();
        var text = await File.ReadAllTextAsync(Path.Combine(Directory.GetCurrentDirectory(), "Files", "Input", "report.md"));
        var chunks = RAGHelper.ChunkBySection(text).ToList();
        var embeddings = (await serviceClaude.GenerateEmbedding(chunks)).ToList();

        int chunkNumb = 0;
        var store = new VectorIndex();

        for (int i = 0; i < chunks.Count; i++)
            store.AddVector(embeddings[i].Embedding, chunks[i]);

        var userEmbeeding = await serviceClaude.GenerateEmbedding("What did the software engineering dept do last year?");

        var results = store.Search(userEmbeeding[0].Embedding, 2);

        for (int i = 0; i < results.Count; i++)
            Console.WriteLine($"Resultado {i + 1}: {results[i].Item2}");
        Console.WriteLine(store);
    }

    public static async Task ClaudeChatBeta()
    {
        var serviceClaude = new IAClaudeServices();
        var messages = new List<BetaMessageParam>();

        while (true)
        {
            Console.Write("Tu: ");
            var userMessage = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(userMessage)) continue;
            messages.Add(new BetaUserMessageParam(userMessage));
            var response = await serviceClaude.ClaudeChatBeta(messages);

            if (string.IsNullOrWhiteSpace(response.ToText()))
            {
                // Quita el mensaje del usuario para no dejar el historial desbalanceado
                messages.RemoveAt(messages.Count - 1);
                Console.WriteLine("Claude: (respuesta vacía, no guardada)");
                continue;
            }
            Console.WriteLine("Claude: " + response.ToText());
            messages.Add(new BetaAssistantMessageParam(response.ToText()));
            Console.WriteLine("===================================================\n");
        }
    }

    public static async Task ClaudeChat()
    {
        var serviceClaude = new IAClaudeServices();
        var messages = new List<MessageParam>();

        while (true)
        {
            Console.Write("Tu: ");
            var userMessage = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(userMessage)) continue;
            serviceClaude.AddUserMessage(messages, userMessage);
            var response = await serviceClaude.ClaudeChat(messages);

            if (string.IsNullOrWhiteSpace(response.ToText()))
            {
                // Quita el mensaje del usuario para no dejar el historial desbalanceado
                messages.RemoveAt(messages.Count - 1);
                Console.WriteLine("Claude: (respuesta vacía, no guardada)");
                continue;
            }
            Console.WriteLine("Claude: " + response.ToText());
            serviceClaude.AddAssistantMessage(messages, response.ToText());
            Console.WriteLine("===================================================\n");
        }
    }

    public static async Task IATools()
    {
        var basicTools = new BasicTools();
        var serviceClaude = new IAClaudeServices();
        var messages = new List<MessageParam>();

        messages.Add(new UserMessageParam("Que hora exacta es, formateado como HH:MM:SS?"));
        messages.Add(new UserMessageParam("Crea una nueva tarea en el gestor de tareas con el id 254"));
        messages.Add(new UserMessageParam("Dame la fecha actual"));
        messages.Add(new UserMessageParam("A la fecha actual sumale 3 dias"));
        var response = await basicTools.IAToolChat(messages);
        Console.WriteLine($"Claude: {response}");
    }

    #region Chat
    public static async Task Chat()
    {
        var serviceClaude = new IAClaudeServices();
        var messages = new List<MessageParam>();
        while (true)
        {
            Console.Write("Tu: ");
            var userMessage = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(userMessage)) continue;
            serviceClaude.AddUserMessage(messages, userMessage);
            var response = serviceClaude.IAChat(messages);
            var fullResponse = await serviceClaude.StreamMessage(response);

            if (string.IsNullOrWhiteSpace(fullResponse))
            {
                // Quita el mensaje del usuario para no dejar el historial desbalanceado
                messages.RemoveAt(messages.Count - 1);
                Console.WriteLine("Claude: (respuesta vacía, no guardada)");
                continue;
            }
            serviceClaude.AddAssistantMessage(messages, fullResponse);
        }
    }
    #endregion

    #region Evaluation
    public static void Evaluation()
    {
        var serviceClaudeTest = new IAClaudeTestService();
        var dataSet = serviceClaudeTest.GenerateDataSet().Result;
        var evaluation = serviceClaudeTest.RunEvaluation(dataSet).Result;
        Console.WriteLine(" \n Results:============================================================");
        var evaluationJson = JsonSerializer.Serialize(evaluation);
        Console.WriteLine(evaluationJson);
    }
    #endregion

}