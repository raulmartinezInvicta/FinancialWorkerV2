using Dapper;
using System;
using System.Data.SqlClient;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace NavPostingWorker
{

    public static class MagentoSupport
    {

        
        public static async Task<string> GetMagentoToken(Parameters parameters)
        {
            var uri = parameters.magentobaseurl+"integration/admin/token";
            var user = parameters.magentouser;
            var password = parameters.magentopassword;
            Console.WriteLine("uri:"+uri);
            Uri u = new Uri(uri);
            var payload = "{\"username\": \"" + user + "\",\"password\": \"" + password + "\"}";

            HttpContent c = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");

            var t = await SendURI(u, c, null);
            return "{\"token\": " + t + " }";
        }
        public static async Task<string> SendURI(Uri u, HttpContent c, string token)
        {
            string email = "";
            var response = string.Empty;
            using (var client = new HttpClient())            
            {
                Console.WriteLine("Token:"+token);
                Console.WriteLine("Uri:"+u.ToString());
                Console.WriteLine("Content:"+c.ToString());
                email = email + "Token:"+token+"\r\n";
                email = email + "Uri:"+u.ToString()+"\r\n";
                email = email + "Content:"+c.ToString()+"\r\n";

                if(!String.IsNullOrEmpty(token)){  //use the token as authorization if provided
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    Console.WriteLine("autorization added to client");
                }


                HttpResponseMessage result = await client.PostAsync(u, c);
                Console.WriteLine("Result:"+result.Headers.ToString());
                Console.WriteLine("Response Code:"+result.StatusCode);
                email = email + "Result:"+result.Headers.ToString()+"\r\n";
                email = email + "Response Code:"+result.StatusCode+"\r\n";
                if (result.IsSuccessStatusCode)
                {
                    response = await result.Content.ReadAsStringAsync();

                }

            }
            
            return response;
        }

        public static async Task<JsonDocument> GetMagentoCreditMemos(string token, Parameters parameters, string startDate, string endDate )
        {

            JsonDocument response = JsonDocument.Parse("{}");

            using (var client = new HttpClient())            
            {
                var uri = parameters.magentobaseurl+"creditmemos?searchCriteria[filter_groups][0][filters][0][field]=created_at&searchCriteria[filter_groups][0][filters][0][value]="+startDate+"&searchCriteria[filter_groups][0][filters][0][condition_type]=gt&searchCriteria[filter_groups][1][filters][1][field]=created_at&searchCriteria[filter_groups][1][filters][1][value]="+endDate+"&searchCriteria[filter_groups][1][filters][1][condition_type]=lt";
                Console.WriteLine("CreditMemoURL:"+uri.ToString());
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                Uri u = new Uri(uri);
                HttpResponseMessage result = await client.GetAsync(u);
                if (result.IsSuccessStatusCode)
                {
                    response = JsonDocument.Parse(await result.Content.ReadAsStringAsync());
                    Console.Write("GetMagentoCreditMemo Ok "+response.RootElement.ToString());
                } else {
                    Console.WriteLine("GetMagentoCreditMemo Failed "+result.StatusCode.ToString());
                }
            }
            return response;
        }

        public static async Task<int> InsertIntoDB(eCommerceFulfillmentExtended log)
        {
            try
            {
                using (var connection = new SqlConnection("server=127.0.0.1;Database=Merlin;User=sa;Password=Rte123456;MultipleActiveResultSets=true"))
                {
                    var script = "INSERT INTO InvictaAUX.dbo.eCommerceFulfillmentNAVAgents (eCommerceFulfillment, Type, OrderNumber, isProcessed, created_ts, Attempts, Response, ActionDate, Sku) VALUES(@eCommerceFulfillment, @Type, @OrderNumber, @isProcessed, @created_ts, @Attempts, @Response, @ActionDate, @Sku)";
                    var data = await connection.ExecuteAsync(script, new
                    {
                        eCommerceFulfillment = log.eCommerceFulfillmentID,
                        Type = log.Type,
                        OrderNumber = log.OrderNumber,
                        isProcessed = log.isProcessed,
                        created_ts = log.created_ts,
                        Attempts = log.Attempts,
                        Response = log.Response,
                        ActionDate =log.ActionDate,
                        Sku = log.Sku
                    });
                    return data;
                }
            }
            catch (Exception e)
            {

                return 0;
            }
        }


    }

}
