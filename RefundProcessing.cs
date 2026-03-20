using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace NavPostingWorker
{
    public class Refund
    {
        public List<RefundLines> coRefund { get; set; }
    }

    public class RefundLines
    {
        public string orderNo { get; set; }
        public DateTime date { get; set; }
        public string refundAmount { get; set; }
        public string refundCode { get; set; }
        public string refundNo { get; set; }
    }

    public class RefundLinesValidated
    {
        public string orderNo { get; set; }
        public DateTime date { get; set; }
        public string refundAmount { get; set; }
        public string refundCode { get; set; }
        public string refundNo { get; set; }
        public string isCouponRefound { get; set; }
    }
    public static class RefundProcessing
    {
        public static Refund ReadPendingRefund(Parameters parameters)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };

            var builder = new SqlConnectionStringBuilder
            {
                ConnectionString = parameters.connectionString
            };

            Console.WriteLine("\nQuery Refund Process:");
            Console.WriteLine("=========================================\n");
            LogWriter.LogWrite("\nQuery Refund Process:");
            LogWriter.LogWrite("=========================================\n");

            try
            {
                using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
                {
                    var store = "dbo.Merlin_SP_Qry_Refund";
                    LogWriter.LogWrite(store);

                    using (SqlCommand command = new SqlCommand(store, connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        using (SqlDataAdapter da = new SqlDataAdapter(command))
                        {
                            DataSet ds = new DataSet();
                            da.Fill(ds);

                            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                            {
                                LogWriter.LogWrite("No refunds found.");
                                return null;
                            }

                            var dat = ds.Tables[0];
                            var list = (from DataRow dr in dat.Rows
                                        select new RefundLinesValidated()
                                        {
                                            orderNo = getOrder(dr, "increment_id"),
                                            date = getDateTime(dr, "updated_at"),
                                            isCouponRefound = getString(dr, "isCouponRefund"),
                                            refundAmount = getString(dr, "refundAmount"),
                                            refundCode = getCoupon(dr, "refundCode"),
                                            refundNo = getString(dr, "refundNo")
                                        }).ToList();

                            LogWriter.LogWrite("Refund object obtained");

                            var response = list.Where(r => r.isCouponRefound == "1")
                                               .Select(r => new RefundLines()
                                               {
                                                   refundAmount = r.refundAmount,
                                                   date = r.date,
                                                   orderNo = r.orderNo,
                                                   refundCode = r.refundCode,
                                                   refundNo = r.refundNo
                                               }).ToList();

                            var data = new Refund
                            {
                                coRefund = response
                            };

                            return data;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
                LogWriter.LogWrite(e.ToString());
                return null;
            }
        }


        private static readonly HttpClient httpClient = new HttpClient();

        public static async Task RequestRefund(Parameters parameters, List<RefundLines> list)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                };

                var root = new Refund { coRefund = list };
                string jsonBody = JsonSerializer.Serialize(root, options);
                Console.WriteLine("jsonBody" + jsonBody);
                LogWriter.LogWrite("jsonBody" + jsonBody);

                httpClient.DefaultRequestHeaders.Accept.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", parameters.token);

                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(new Uri(parameters.refundEndpoint), content);
                var responseString = await response.Content.ReadAsStringAsync();

                LogWriter.LogWrite("Response" + responseString);
                Console.WriteLine("Response" + responseString);

                if (response.IsSuccessStatusCode)
                {
                    if (ShouldRetry(responseString))
                    {
                        await RetryRequestRefund(parameters, list, responseString);
                    }
                    else
                    {
                        await HandleRefundResponse(list, responseString, true);
                    }
                }
                else
                {
                    await HandleRefundResponse(list, responseString, false);
                }
            }
            catch (Exception ex)
            {
                LogWriter.LogWrite($"The service did not respond, it will try to process the order again. Error: {ex.Message}");
                Console.WriteLine($"The service did not respond, it will try to process the order again. Error: {ex.Message}");
                await RequestRefund(parameters, list);
            }
        }

        private static bool ShouldRetry(string responseString)
        {
            string[] retryKeywords = { "Retry activity due to locking", "timed out", "nother user" };
            return retryKeywords.Any(keyword => responseString.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task RetryRequestRefund(Parameters parameters, List<RefundLines> list, string responseString)
        {
            LogWriter.LogWrite("The Tenting API didn't respond, it will try to process the order again");
            Console.WriteLine("The Tenting API didn't respond, it will try to process the order again");
            await RequestRefund(parameters, list);
        }

        private static async Task HandleRefundResponse(List<RefundLines> list, string responseString, bool isSuccess)
        {
            foreach (var en in list)
            {
                var log = new eCommerceFulfillmentExtended
                {
                    Attempts = 1,
                    created_ts = DateTime.Now,
                    eCommerceFulfillmentID = 0,
                    isProcessed = isSuccess,
                    OrderNumber = en.orderNo,
                    Response = responseString,
                    ActionDate = en.date,
                    Type = "Refund",
                    Sku = "Refund"
                };
                var insert = await MagentoSupport.InsertIntoDB(log);
                LogWriter.LogWrite($"Field inserted {insert}");
                Console.WriteLine($"Field inserted {insert}");
            }

            string resultMessage = isSuccess ? "Successful response" : "Failure response";
            LogWriter.LogWrite(resultMessage);
            Console.WriteLine(resultMessage);
        }


        #region Gets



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

        private static string getCoupon(DataRow data, string param)
        {
            if (data[$"{param}"] == DBNull.Value)
            {
                return "DEFAULT";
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

        private static string getShipment(DataRow data, string param)
        {
            var shipment = Convert.ToString(data[$"{param}"]);
            if (shipment == "0")
            {
                return "false";
            }
            else
            {
                return "true";
            }
        }
        #endregion
    }
}
