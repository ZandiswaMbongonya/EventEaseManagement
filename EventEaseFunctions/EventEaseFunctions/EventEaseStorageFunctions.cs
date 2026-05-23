using Azure;
using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;
using System.Text;

namespace EventEaseFunctions
{
    public class EventEaseStorageFunctions
    {
        private readonly string connectionString =
            Environment.GetEnvironmentVariable("AzureWebJobsStorage")!;

        [Function("StoreVenueToTable")]
        public async Task<HttpResponseData> StoreVenueToTable(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
        {
            var tableClient = new TableClient(connectionString, "VenueTable");
            await tableClient.CreateIfNotExistsAsync();

            var venue = new TableEntity("Venue", Guid.NewGuid().ToString())
            {
                { "VenueName", "EventEase Hall" },
                { "Location", "Johannesburg" },
                { "Capacity", 100 }
            };

            await tableClient.AddEntityAsync(venue);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync("Venue information saved to Azure Table Storage.");
            return response;
        }

        [Function("WriteToBlobStorage")]
        public async Task<HttpResponseData> WriteToBlobStorage(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
        {
            var containerClient = new BlobContainerClient(connectionString, "function-blobs");
            await containerClient.CreateIfNotExistsAsync();

            string fileName = $"eventease-{Guid.NewGuid()}.txt";
            var blobClient = containerClient.GetBlobClient(fileName);

            string content = "This file was created by the EventEase Azure Function.";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));

            await blobClient.UploadAsync(stream, overwrite: true);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"File uploaded to Blob Storage: {fileName}");
            return response;
        }

        [Function("WriteToQueue")]
        public async Task<HttpResponseData> WriteToQueue(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
        {
            var queueClient = new QueueClient(connectionString, "eventeasequeue");
            await queueClient.CreateIfNotExistsAsync();

            string message = $"New booking transaction created at {DateTime.Now}";
            await queueClient.SendMessageAsync(Convert.ToBase64String(Encoding.UTF8.GetBytes(message)));

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync("Message written to Azure Queue Storage.");
            return response;
        }

        [Function("WriteToAzureFiles")]
        public async Task<HttpResponseData> WriteToAzureFiles(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
        {
            var shareClient = new ShareClient(connectionString, "eventeasefiles");
            await shareClient.CreateIfNotExistsAsync();

            var directoryClient = shareClient.GetRootDirectoryClient();

            string fileName = $"eventease-report-{Guid.NewGuid()}.txt";
            var fileClient = directoryClient.GetFileClient(fileName);

            string content = "This file was created and saved to Azure Files by the EventEase Azure Function.";
            byte[] bytes = Encoding.UTF8.GetBytes(content);

            await fileClient.CreateAsync(bytes.Length);

            using var stream = new MemoryStream(bytes);
            await fileClient.UploadRangeAsync(
                Azure.Storage.Files.Shares.Models.ShareFileRangeWriteType.Update,
                new HttpRange(0, bytes.Length),
                stream);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"File written to Azure Files: {fileName}");
            return response;
        }
    }
}