using System.Net;
using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetail.Functions;

public class WriteFileFunction
{
    private readonly ShareServiceClient _shares;
    private readonly string _share;

    public WriteFileFunction(ShareServiceClient shares, IConfiguration cfg)
    {
        _shares = shares;
        _share = cfg["FileShareName"] ?? "contracts";
    }

    [Function("WriteFile")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "files/{fileName}")]
        HttpRequestData req, string fileName)
    {
        var share = _shares.GetShareClient(_share);
        await share.CreateIfNotExistsAsync();

        var root = share.GetRootDirectoryClient();
        var file = root.GetFileClient(fileName);

        var ms = new MemoryStream();
        await req.Body.CopyToAsync(ms);
        ms.Position = 0;

        await file.CreateAsync(ms.Length);
        await file.UploadAsync(ms);

        var ok = req.CreateResponse(HttpStatusCode.Created);
        await ok.WriteStringAsync($"Saved {fileName} to share '{_share}'.");
        return ok;
    }
}
