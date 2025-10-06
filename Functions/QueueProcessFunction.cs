using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace ABCRetail.Functions;

public class QueueProcessFunction
{
    private readonly ILogger<QueueProcessFunction> _log;
    public QueueProcessFunction(ILogger<QueueProcessFunction> log) => _log = log;

    [Function("QueueProcess")]
    public void Run([QueueTrigger("%QueueName%")] string message)
    {
        _log.LogInformation("Processed queue message: {Message}", message);
    }
}
