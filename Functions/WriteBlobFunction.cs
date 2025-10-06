using System.Net;
using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetail.Functions;

public class WriteBlobFunction
{
    private readonly BlobServiceClient _blobs;
    private readonly string _container;

    public WriteBlobFunction(BlobServiceClient blobs, IConfiguration cfg)
    {
        _blobs = blobs;
        _container = cfg["BlobContainerName"] ?? "media";
    }

    [Function("WriteBlob")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "blob/{fileName}")]
        HttpRequestData req, string fileName)
    {
        var container = _blobs.GetBlobContainerClient(_container);
        await container.CreateIfNotExistsAsync();

        var ms = new MemoryStream();
        await req.Body.CopyToAsync(ms);
        ms.Position = 0;

        var client = container.GetBlobClient(fileName);
        await client.UploadAsync(ms, overwrite: true);

        var ok = req.CreateResponse(HttpStatusCode.Created);
        await ok.WriteStringAsync(client.Uri.ToString());
        return ok;
    }
}
