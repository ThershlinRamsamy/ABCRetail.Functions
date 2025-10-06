using System.Net;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetail.Functions;

public class QueueWriteFunction
{
    private readonly QueueServiceClient _queues;
    private readonly string _queueName;

    public QueueWriteFunction(QueueServiceClient queues, IConfiguration cfg)
    {
        _queues = queues;
        _queueName = cfg["QueueName"] ?? "transactions";
    }

    [Function("QueueWrite")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "queue")]
        HttpRequestData req)
    {
        var text = await new StreamReader(req.Body).ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(text)) text = $"Ping {DateTime.UtcNow:o}";

        var queue = _queues.GetQueueClient(_queueName);
        await queue.CreateIfNotExistsAsync();
        await queue.SendMessageAsync(text);

        var ok = req.CreateResponse(HttpStatusCode.Accepted);
        await ok.WriteStringAsync($"Enqueued: {text}");
        return ok;
    }
}
