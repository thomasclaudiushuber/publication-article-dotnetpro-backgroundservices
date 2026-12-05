using CustomerImporter.Model;
using System.Text.Json;

namespace CustomerImporter.BackgroundServices;

public class CustomerImportBackgroundService(
    ILogger<CustomerImportBackgroundService> logger)
    : BackgroundService
{
    private string ImportBaseDirectory => Path.Combine(AppContext.BaseDirectory, "CustomerImport");
    private string IncomingFolder => Path.Combine(ImportBaseDirectory, "01_Incoming");
    private string ProcessingFolder => Path.Combine(ImportBaseDirectory, "02_Processing");
    private string ProcessedFolder => Path.Combine(ImportBaseDirectory, "03_Processed");
    private string FailedFolder => Path.Combine(ImportBaseDirectory, "04_Failed");
    private string CustomersFile => Path.Combine(AppContext.BaseDirectory, "customers.json");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        EnsureDirectoriesExist();

        logger.LogInformation("Customer Import Background Service starting and writing to {CustomersFile}.", CustomersFile);

        while (!stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Checking {IncomingFolder} for new files...", IncomingFolder);

            var incomingFile = Directory.GetFiles(IncomingFolder, "*.json").FirstOrDefault();

            if (incomingFile is not null)
            {
                logger.LogInformation("Found file: {FilePath}", incomingFile);

                await ProcessFileAsync(
                    incomingFile,
                    stoppingToken);

                continue;
            }

            await Task.Delay(
                TimeSpan.FromSeconds(5),
                stoppingToken);
        }
    }

    private void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(ImportBaseDirectory);

        Directory.CreateDirectory(IncomingFolder);
        Directory.CreateDirectory(ProcessingFolder);
        Directory.CreateDirectory(ProcessedFolder);
        Directory.CreateDirectory(FailedFolder);
    }

    private async Task ProcessFileAsync(string incomingFile, CancellationToken cancellationToken)
    {
        var processingFile = MoveFile(incomingFile, ProcessingFolder);

        try
        {
            logger.LogInformation("Processing file: {FilePath}", processingFile);

            var json = await File.ReadAllTextAsync(processingFile, cancellationToken);

            var customer = JsonSerializer.Deserialize<Customer>(json);

            if (customer is null)
            {
                throw new InvalidOperationException("Invalid file.");
            }

            await ImportCustomerAsync(customer, cancellationToken);

            MoveFile(processingFile, ProcessedFolder, appendTimestamp: true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Import failed.");

            MoveFile(processingFile, FailedFolder, appendTimestamp: true);
        }
    }

    private string MoveFile(string sourceFile, string targetFolder, bool appendTimestamp = false)
    {
        var fileName = Path.GetFileNameWithoutExtension(sourceFile);

        var extension = Path.GetExtension(sourceFile);

        var targetFileName = appendTimestamp
                ? $"{fileName}_{DateTime.Now:yyyyMMdd_HHmmss}{extension}"
                : $"{fileName}{extension}";

        var targetFile = Path.Combine(targetFolder, targetFileName);

        File.Move(sourceFile, targetFile);

        logger.LogInformation("Moved file {File} to {Folder}", Path.GetFileName(targetFile), targetFolder);

        return targetFile;
    }

    private async Task ImportCustomerAsync(Customer customer, CancellationToken cancellationToken)
    {
        List<Customer> customers = [];

        if (File.Exists(CustomersFile))
        {
            var json = await File.ReadAllTextAsync(CustomersFile, cancellationToken);

            customers = JsonSerializer.Deserialize<List<Customer>>(json) ?? [];
        }

        customers.Add(customer);

        var jsonSerializerOptions = new JsonSerializerOptions { WriteIndented = true };

        var customersJson = JsonSerializer.Serialize(customers, jsonSerializerOptions);

        await File.WriteAllTextAsync(CustomersFile, customersJson, cancellationToken);
    }
}
