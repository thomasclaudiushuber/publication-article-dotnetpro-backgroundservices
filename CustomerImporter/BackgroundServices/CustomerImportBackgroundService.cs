using CustomerImporter.Model;
using System.Text.Json;

namespace CustomerImporter.BackgroundServices;

public class CustomerImportBackgroundService(
    ILogger<CustomerImportBackgroundService> logger)
    : FileQueueBackgroundService<Customer>(logger)
{
    protected override string ImportBaseDirectory => Path.Combine(AppContext.BaseDirectory, "CustomerImport");
    private string CustomersFile => Path.Combine(AppContext.BaseDirectory, "customers.json");

    protected override async Task ProcessItemAsync(Customer item, CancellationToken cancellationToken)
    {
        List<Customer> customers = [];

        if (File.Exists(CustomersFile))
        {
            var json = await File.ReadAllTextAsync(CustomersFile, cancellationToken);

            customers = JsonSerializer.Deserialize<List<Customer>>(json) ?? [];
        }

        customers.Add(item);

        var jsonSerializerOptions = new JsonSerializerOptions { WriteIndented = true };

        var customersJson = JsonSerializer.Serialize(customers, jsonSerializerOptions);

        await File.WriteAllTextAsync(CustomersFile, customersJson, cancellationToken);
    }
}
