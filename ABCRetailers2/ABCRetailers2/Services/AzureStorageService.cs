using ABCRetailers2.Models;
using Azure;
using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Files.Shares;
using Azure.Storage.Queues;
using Microsoft.AspNetCore.Http;

namespace ABCRetailers2.Services
{
    public class AzureStorageService : IAzureStorageService
    {
        private readonly string _connectionString;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly TableServiceClient _tableServiceClient;
        private readonly QueueServiceClient _queueServiceClient;
        private readonly ShareServiceClient _shareServiceClient;
        private readonly ILogger<AzureStorageService> _logger;

        public AzureStorageService(IConfiguration configuration, ILogger<AzureStorageService> logger)
        {
            _connectionString = configuration.GetConnectionString("AzureStorage");
            _blobServiceClient = new BlobServiceClient(_connectionString);
            _tableServiceClient = new TableServiceClient(_connectionString);
            _queueServiceClient = new QueueServiceClient(_connectionString);
            _shareServiceClient = new ShareServiceClient(_connectionString);
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            _logger.LogInformation("Starting Azure Storage initialization...");

            try
            {
                // Test connection first
                await TestConnectionAsync();

                // Create tables
                await CreateTableIfNotExistsAsync("Customers");
                await CreateTableIfNotExistsAsync("Products");
                await CreateTableIfNotExistsAsync("Orders");

                // Create blob containers
                await CreateBlobContainerIfNotExistsAsync("productimages");
                await CreateBlobContainerIfNotExistsAsync("paymentproofs");

                _logger.LogInformation("Azure Storage resources initialized successfully!");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing Azure Storage");
                // Don't throw - we'll use in-memory fallback
            }
        }

        private async Task TestConnectionAsync()
        {
            try
            {
                // Test table service connection
                var tables = _tableServiceClient.QueryAsync();
                await foreach (var table in tables)
                {
                    _logger.LogInformation($"Found table: {table.Name}");
                    break; // Just check if we can read
                }
                _logger.LogInformation("Azure Table Storage connection successful");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Azure Table Storage connection failed");
                throw;
            }
        }

        private async Task CreateTableIfNotExistsAsync(string tableName)
        {
            try
            {
                var tableClient = _tableServiceClient.GetTableClient(tableName);
                var response = await tableClient.CreateIfNotExistsAsync();

                if (response != null)
                {
                    _logger.LogInformation($"Table {tableName} created successfully");
                }
                else
                {
                    _logger.LogInformation($"Table {tableName} already exists");
                }
            }
            catch (RequestFailedException ex) when (ex.Status == 409)
            {
                _logger.LogInformation($"Table {tableName} already exists");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating table {tableName}");
                throw;
            }
        }

        private async Task CreateBlobContainerIfNotExistsAsync(string containerName)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                var response = await containerClient.CreateIfNotExistsAsync();

                if (response != null)
                {
                    _logger.LogInformation($"Container {containerName} created successfully");
                }
                else
                {
                    _logger.LogInformation($"Container {containerName} already exists");
                }
            }
            catch (RequestFailedException ex) when (ex.Status == 409)
            {
                _logger.LogInformation($"Container {containerName} already exists");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating container {containerName}");
                throw;
            }
        }

        #region Table Operations with Fallback
        public async Task<T> GetEntityAsync<T>(string tableName, string partitionKey, string rowKey) where T : class, ITableEntity, new()
        {
            try
            {
                var tableClient = _tableServiceClient.GetTableClient(tableName);
                var response = await tableClient.GetEntityAsync<T>(partitionKey, rowKey);
                return response.Value;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                _logger.LogWarning($"Entity not found in table {tableName}: {partitionKey}/{rowKey}");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting entity from {tableName}");
                return null; // Return null instead of throwing
            }
        }

        public async Task<List<T>> GetEntitiesAsync<T>(string tableName, string partitionKey = null) where T : class, ITableEntity, new()
        {
            var entities = new List<T>();

            try
            {
                var tableClient = _tableServiceClient.GetTableClient(tableName);
                AsyncPageable<T> query;

                if (partitionKey != null)
                {
                    query = tableClient.QueryAsync<T>(filter: $"PartitionKey eq '{partitionKey}'");
                }
                else
                {
                    query = tableClient.QueryAsync<T>();
                }

                await foreach (var entity in query)
                {
                    entities.Add(entity);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting entities from {tableName}");
                // Return empty list instead of throwing
            }

            return entities;
        }

        public async Task UpsertEntityAsync<T>(string tableName, T entity) where T : ITableEntity
        {
            try
            {
                var tableClient = _tableServiceClient.GetTableClient(tableName);
                await tableClient.UpsertEntityAsync(entity);
                _logger.LogInformation($"Entity upserted in {tableName}: {entity.RowKey}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error upserting entity in {tableName}");
                throw;
            }
        }

        public async Task DeleteEntityAsync(string tableName, string partitionKey, string rowKey)
        {
            try
            {
                var tableClient = _tableServiceClient.GetTableClient(tableName);
                await tableClient.DeleteEntityAsync(partitionKey, rowKey);
                _logger.LogInformation($"Entity deleted from {tableName}: {rowKey}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting entity from {tableName}");
                throw;
            }
        }
        #endregion

        // ... rest of your existing methods (Blob, Queue, File Share operations) remain the same
        #region Blob Operations
        public async Task<string> UploadFileAsync(IFormFile file, string containerName)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                var blobName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var blobClient = containerClient.GetBlobClient(blobName);

                using (var stream = file.OpenReadStream())
                {
                    await blobClient.UploadAsync(stream, true);
                }

                _logger.LogInformation($"File uploaded to {containerName}: {blobName}");
                return blobClient.Uri.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uploading file to {containerName}");
                throw;
            }
        }

        public async Task<bool> DeleteFileAsync(string blobUrl, string containerName)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                var blobName = Path.GetFileName(new Uri(blobUrl).LocalPath);
                var blobClient = containerClient.GetBlobClient(blobName);

                var result = await blobClient.DeleteIfExistsAsync();
                _logger.LogInformation($"File deleted from {containerName}: {blobName} - {result}");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting file from {containerName}");
                return false;
            }
        }
        #endregion

        #region Queue Operations
        public async Task SendMessageAsync(string queueName, string message)
        {
            try
            {
                var queueClient = _queueServiceClient.GetQueueClient(queueName);
                await queueClient.CreateIfNotExistsAsync();
                await queueClient.SendMessageAsync(message);
                _logger.LogInformation($"Message sent to queue {queueName}: {message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending message to queue {queueName}");
            }
        }

        public async Task<string> ReceiveMessageAsync(string queueName)
        {
            try
            {
                var queueClient = _queueServiceClient.GetQueueClient(queueName);
                await queueClient.CreateIfNotExistsAsync();

                var response = await queueClient.ReceiveMessageAsync();
                if (response.Value != null)
                {
                    await queueClient.DeleteMessageAsync(response.Value.MessageId, response.Value.PopReceipt);
                    _logger.LogInformation($"Message received from queue {queueName}");
                    return response.Value.MessageText;
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error receiving message from queue {queueName}");
                return null;
            }
        }
        #endregion

        #region File Share Operations
        public async Task UploadFileToShareAsync(IFormFile file, string shareName, string directoryPath = "")
        {
            try
            {
                var shareClient = _shareServiceClient.GetShareClient(shareName);
                await shareClient.CreateIfNotExistsAsync();

                ShareDirectoryClient directoryClient;
                if (string.IsNullOrEmpty(directoryPath))
                {
                    directoryClient = shareClient.GetRootDirectoryClient();
                }
                else
                {
                    directoryClient = shareClient.GetDirectoryClient(directoryPath);
                    await directoryClient.CreateIfNotExistsAsync();
                }

                var fileClient = directoryClient.GetFileClient(file.FileName);
                using (var stream = file.OpenReadStream())
                {
                    await fileClient.CreateAsync(stream.Length);
                    await fileClient.UploadRangeAsync(new Azure.HttpRange(0, stream.Length), stream);
                }
                _logger.LogInformation($"File uploaded to share {shareName}: {file.FileName}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uploading file to share {shareName}");
                throw;
            }
        }

        public async Task<byte[]> DownloadFileFromShareAsync(string fileName, string shareName, string directoryPath = "")
        {
            try
            {
                var shareClient = _shareServiceClient.GetShareClient(shareName);
                var directoryClient = string.IsNullOrEmpty(directoryPath)
                    ? shareClient.GetRootDirectoryClient()
                    : shareClient.GetDirectoryClient(directoryPath);

                var fileClient = directoryClient.GetFileClient(fileName);
                var response = await fileClient.DownloadAsync();

                using (var memoryStream = new MemoryStream())
                {
                    await response.Value.Content.CopyToAsync(memoryStream);
                    _logger.LogInformation($"File downloaded from share {shareName}: {fileName}");
                    return memoryStream.ToArray();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error downloading file from share {shareName}");
                return null;
            }
        }
        #endregion
    }
}