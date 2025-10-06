using System.Net;
using Azure;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace ABCRetail.Functions;

public class StoreToTableFunction
{
    private readonly TableServiceClient _tables;
    public StoreToTableFunction(TableServiceClient tables) => _tables = tables;

    [Function("StoreToTable")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "tables/{tableName}")]
        HttpRequestData req, string tableName)
    {
        var table = _tables.GetTableClient(tableName);
        await table.CreateIfNotExistsAsync();

        var payload = await req.ReadFromJsonAsync<Dictionary<string, object>>();
        if (payload is null || !payload.ContainsKey("PartitionKey") || !payload.ContainsKey("RowKey"))
        {
            var bad = req.CreateResponse(HttpStatusCode.BadRequest);
            await bad.WriteStringAsync("Body must include PartitionKey and RowKey.");
            return bad;
        }

        var entity = new TableEntity();
        foreach (var kv in payload) entity[kv.Key] = kv.Value?.ToString();

        try
        {
            await table.AddEntityAsync(entity);
            var ok = req.CreateResponse(HttpStatusCode.Created);
            await ok.WriteStringAsync($"Inserted into {tableName}.");
            return ok;
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            var conflict = req.CreateResponse(HttpStatusCode.Conflict);
            await conflict.WriteStringAsync("Entity already exists.");
            return conflict;
        }
    }
}
