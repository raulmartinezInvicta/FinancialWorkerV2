using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace NavPostingWorker
{
    public class ShipmentRoot
    {
        public List<ShipmentConfirmArr> shippingConfirmation { get; set; }
    }
    public class ShipmentConfirmArr
    {
        public string trackNo { get; set; }
        public int lineNo { get; set; }
        public string orderNo { get; set; }
        public string itemNo { get; set; }
        public int quantity { get; set; }
        public DateTime shipmentDate { get; set; }
    }

    public static class ShipmentProcessing
    {
        public static ShipmentRoot ReadPendingShipments(Parameters parameters)
        {
            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder
                {
                    ConnectionString = parameters.connectionString
                };

                Console.WriteLine("\nQuery Pending Posting Shipments:");
                Console.WriteLine("=========================================\n");
                LogWriter.LogWrite("\nQuery Pending Posting Shipments:");
                LogWriter.LogWrite("=========================================\n");

                using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
                {
                    var store = "dbo.Merlin_SP_Qry_ShipConfirm";
                    LogWriter.LogWrite(store);

                    using (SqlCommand command = new SqlCommand(store, connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandTimeout = 0;

                        using (SqlDataAdapter da = new SqlDataAdapter(command))
                        {
                            DataSet ds = new DataSet();
                            da.Fill(ds);

                            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                            {
                                LogWriter.LogWrite("No pending shipments found.");
                                return null;
                            }

                            var dat = ds.Tables[0];
                            var list = (from DataRow dr in dat.Rows
                                        select new ShipmentConfirmArr()
                                        {
                                            itemNo = getString(dr, "ItemCode"),
                                            lineNo = getInt(dr, "LineNumber") * 10000,
                                            orderNo = getOrder(dr, "OrderNumber"),
                                            quantity = getInt(dr, "ShippedQty"),
                                            shipmentDate = getDateTime(dr, "ActualShippedDate"),
                                            trackNo = getString(dr, "TrackingNumber")
                                        }).ToList();

                            var data = new ShipmentRoot()
                            {
                                shippingConfirmation = list
                            };

                            LogWriter.LogWrite("Shipment object obtained");
                            return data;
                        }
                    }
                }
            }
            catch (SqlException e)
            {
                Console.WriteLine(e.ToString());
                LogWriter.LogWrite(e.ToString());
                return null;
            }
        }


        public static async Task RequestShipment(Parameters parameters, List<ShipmentConfirmArr> shipmentConfirmArrs)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                };

                var root = new ShipmentRoot
                {
                    shippingConfirmation = shipmentConfirmArrs
                };

                LogWriter.LogWrite("Preparing Shipment request");
                Console.WriteLine("Preparing Shipment request");

                Uri uPost = new Uri(parameters.shippingConfirmationEndpoint);
                string jsonBody = System.Text.Json.JsonSerializer.Serialize(root, options);
                LogWriter.LogWrite("jsonBody" + jsonBody);
                Console.WriteLine("jsonBody" + jsonBody);
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Accept.Clear();
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", parameters.token);
                    HttpContent cPost = new StringContent(jsonBody, System.Text.Encoding.UTF8, "application/json");
                    HttpResponseMessage contentPost = await httpClient.PostAsync(uPost, cPost);
                    string responseString = await contentPost.Content.ReadAsStringAsync();

                    LogWriter.LogWrite("Response" + responseString);
                    Console.WriteLine("Response" + responseString);

                    if (contentPost.IsSuccessStatusCode && !ShouldRetry(responseString))
                    {
                        await HandleResponse(parameters, shipmentConfirmArrs, responseString, true);
                    }
                    else if (ShouldRetry(responseString))
                    {
                        LogWriter.LogWrite("The Tenting API didn't respond, it will try to process the order again");
                        Console.WriteLine("The Tenting API didn't respond, it will try to process the order again");
                        await RequestShipment(parameters, shipmentConfirmArrs);
                    }
                    else
                    {
                        await HandleResponse(parameters, shipmentConfirmArrs, responseString, false);
                    }
                }
            }
            catch (Exception ex)
            {
                LogWriter.LogWrite($"The service did not respond, it will try to process the order again. Error: {ex.Message}");
                Console.WriteLine($"The service did not respond, it will try to process the order again. Error: {ex.Message}");
                await RequestShipment(parameters, shipmentConfirmArrs);
            }
        }

        private static bool ShouldRetry(string responseString)
        {
            string[] retryKeywords = { "Retry activity due to locking", "timed out", "nother user" };
            return retryKeywords.Any(keyword => responseString.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task HandleResponse(Parameters parameters, List<ShipmentConfirmArr> shipmentConfirmArrs, string responseString, bool isSuccess)
        {
            foreach (var en in shipmentConfirmArrs)
            {
                var log = new eCommerceFulfillmentExtended
                {
                    Attempts = 1,
                    created_ts = DateTime.Now,
                    eCommerceFulfillmentID = 0,
                    isProcessed = isSuccess,
                    OrderNumber = en.orderNo,
                    Response = responseString,
                    ActionDate = en.shipmentDate,
                    Type = "ShipmentConfirm",
                    Sku = en.itemNo
                };
                var insert = await MagentoSupport.InsertIntoDB(log);
                LogWriter.LogWrite($"Field inserted {insert}");
                Console.WriteLine($"Field inserted {insert}");
            }

            LogWriter.LogWrite(isSuccess ? "Successful response" : "Failure response");
            Console.WriteLine(isSuccess ? "Successful response" : "Failure response");
        }


        #region Gets

        private static int getInt(DataRow data, string param)
        {
            if (data[$"{param}"] == DBNull.Value)
            {
                return 0;
            }
            else
            {
                return Convert.ToInt32(data[$"{param}"]);
            }
        }

        private static DateTime getDateTime(DataRow data, string param)
        {
            if (data[$"{param}"] == DBNull.Value)
            {
                return DateTime.UtcNow;
            }
            else
            {
                return Convert.ToDateTime(data[$"{param}"]);
            }
        }

        private static string getString(DataRow data, string param)
        {
            if (data[$"{param}"] == DBNull.Value)
            {
                return "";
            }
            else
            {
                return Convert.ToString(data[$"{param}"]);
            }
        }

        private static string getOrder(DataRow data, string param)
        {
            if (data[$"{param}"] == DBNull.Value)
            {
                return "";
            }
            else
            {
                var r = Convert.ToString(data[$"{param}"]);
                return r;
            }
        }
        #endregion

    }
}
