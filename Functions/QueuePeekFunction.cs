using System.Net;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetail.Functions;

public class QueuePeekFunction
{
    private readonly QueueServiceClient _queues;
    private readonly string _queue;

    public QueuePeekFunction(QueueServiceClient queues, IConfiguration cfg)
    {
        _queues = queues;
        _queue = cfg["QueueName"] ?? "transactions";
    }

    [Function("QueuePeek")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "queue/peek")]
        HttpRequestData req)
    {
        var q = _queues.GetQueueClient(_queue);
        await q.CreateIfNotExistsAsync();

        var peeked = await q.PeekMessagesAsync(maxMessages: 16);
        var msgs = peeked.Value.Select(m => m.MessageText).ToList();

        var ok = req.CreateResponse(HttpStatusCode.OK);
        await ok.WriteAsJsonAsync(msgs);
        return ok;
    }
}
