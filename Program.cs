using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace NavPostingWorker
{
    class Program
    {
        static async Task Main(string[] args)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };
            if (!System.IO.Directory.Exists(".\\log")) {
                System.IO.Directory.CreateDirectory(".\\log");
            }
            var jsonParameters = File.ReadAllText("appsettings.json");
            var jsonParamModel = JsonSerializer.Deserialize<Parameters>(jsonParameters, options);

            await MainProcessing.Process(jsonParamModel);
            
        }
    }
}
