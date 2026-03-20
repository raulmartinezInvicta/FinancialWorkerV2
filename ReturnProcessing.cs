using Dapper;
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
    public class SalesCreditArr
    {
        public string orderNo { get; set; }
        public int lineNo { get; set; }
        public string lineType { get; set; }
        public DateTime date { get; set; }
        public string number { get; set; }
        public string description { get; set; }
        public string quantity { get; set; }
        public string amount { get; set; }
        public string returnShipment { get; set; }
        public string returnComments { get; set; }
        public string returnNo { get; set; }
    }

    public class SalesOrder
    {
        public string orderNo { get; set; }
    }

    public class SalesCreditArrProt
    {
        public string orderNo { get; set; }
        public int lineNo { get; set; }
        public DateTime date { get; set; }
        public string number { get; set; }
        public string qty_ordered { get; set; }
        public string qty_shipped { get; set; }
        public string qty_refunded { get; set; }
        public string qty_cancelled { get; set; }
        public string description { get; set; }
        public string amount { get; set; }
        public string returnShipment { get; set; }
        public string returnComments { get; set; }
        public string returnNo { get; set; }
    }


    public class SalesCreditRoot
    {
        public List<SalesCreditArr> coReturn { get; set; }
    }

    public static class ReturnProcessing
    {
        public static IEnumerable<SalesCreditArr> GetReturns(Parameters parameters)
        {
            using (IDbConnection db = new SqlConnection(parameters.connectionString))
            {
                try
                {
                    var returns = db.Query<SalesCreditArr>("usp_GetRecentReturnsAndCancellations", commandType: CommandType.StoredProcedure, commandTimeout: 0);
                    return returns;
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                    throw;
                }
                
            }
        }
        public static SalesCreditRoot ReadPendingReturns(Parameters parameters)
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();

            builder.ConnectionString = parameters.connectionString;

            Console.WriteLine("\nQuery Return Process:");
            Console.WriteLine("=========================================\n");
            LogWriter.LogWrite("\nQuery Return Process:");
            LogWriter.LogWrite("=========================================\n");
            try
            {
                using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
                {
                    var store = "dbo.Merlin_SP_Qry_Return";
                    LogWriter.LogWrite(store);
                    SqlDataAdapter da = new SqlDataAdapter();
                    DataSet ds = new DataSet();
                    SqlCommand command = new SqlCommand(store, connection);
                    command.CommandType = CommandType.StoredProcedure;

                    da = new SqlDataAdapter(command);
                    da.Fill(ds);
                    var dat = ds.Tables[0];
                    List<SalesCreditArrProt> origin = new List<SalesCreditArrProt>();
                    origin = (from DataRow dr in dat.Rows
                            select new SalesCreditArrProt()
                            {
                                orderNo = getOrder(dr, "orderNo"),
                                lineNo = getInt(dr, "lineNo")*10000,
                                qty_ordered = getQty(dr, "qty_ordered"),
                                qty_shipped = getQty(dr, "qty_shipped"),
                                qty_refunded = getQty(dr, "qty_refunded"),
                                qty_cancelled = getQty(dr, "qty_cancelled"),
                                date = getDateTime(dr, "date"),
                                number = getString(dr, "number"),
                                description = getString(dr, "description"),
                                amount = "0",
                                returnShipment = getShipment(dr, "returnShipment"),
                                returnComments = getString(dr, "number"),
                                returnNo = getString(dr, "returnNo")
                            }).ToList();

                    List<SalesCreditArr> list = new List<SalesCreditArr>();

                    foreach(SalesCreditArrProt scp in origin)
                    {
                        if(Convert.ToDouble(scp.qty_cancelled)> 0)
                        {
                            if (Convert.ToDouble(scp.qty_refunded) == Convert.ToDouble(scp.qty_cancelled))
                            {
                                var itemList = new SalesCreditArr()
                                {
                                    orderNo = scp.orderNo,
                                    lineNo = scp.lineNo,
                                    lineType = "0",
                                    date = scp.date,
                                    amount = "0",
                                    description = scp.description,
                                    number = scp.number,
                                    quantity = scp.qty_cancelled,
                                    returnComments = scp.returnComments,
                                    returnNo = scp.returnNo,
                                    returnShipment = "false"
                                };
                                list.Add(itemList);

                            }
                            else if (Convert.ToDouble(scp.qty_refunded) > Convert.ToDouble(scp.qty_cancelled))
                            {
                                var realCancel = Convert.ToDouble(scp.qty_refunded) - Convert.ToDouble(scp.qty_shipped);
                                if(realCancel > 0)
                                {
                                    var itemList = new SalesCreditArr()
                                    {
                                        orderNo = scp.orderNo,
                                        lineNo = scp.lineNo,
                                        lineType = "0",
                                        date = scp.date,
                                        amount = "0",
                                        description = scp.description,
                                        number = scp.number,
                                        quantity = realCancel.ToString(),
                                        returnComments = scp.returnComments,
                                        returnNo = scp.returnNo,
                                        returnShipment = "false"
                                    };
                                    if(Convert.ToDouble(scp.qty_shipped) != 0)
                                    {
                                        var itemList2 = new SalesCreditArr()
                                        {
                                            orderNo = scp.orderNo,
                                            lineNo = scp.lineNo,
                                            lineType = "0",
                                            date = scp.date,
                                            amount = "0",
                                            description = scp.description,
                                            number = scp.number,
                                            quantity = scp.qty_shipped,
                                            returnComments = scp.returnComments,
                                            returnNo = scp.returnNo,
                                            returnShipment = "true"
                                        };
                                        list.Add(itemList2);    
                                    }
                                   
                                    list.Add(itemList);
                                    
                                }
                                else
                                {
                                    var itemList = new SalesCreditArr()
                                    {
                                        orderNo = scp.orderNo,
                                        lineNo = scp.lineNo,
                                        lineType = "0",
                                        date = scp.date,
                                        amount = "0",
                                        description = scp.description,
                                        number = scp.number,
                                        quantity = scp.qty_refunded,
                                        returnComments = scp.returnComments,
                                        returnNo = scp.returnNo,
                                        returnShipment = scp.returnShipment
                                    };
                                    list.Add(itemList);
                                }

                            }
                        }
                        
                        
                        else
                        {
                            var realCancel = Convert.ToDouble(scp.qty_refunded) - Convert.ToDouble(scp.qty_shipped);
                            if (realCancel > 0)
                            {
                                var itemList = new SalesCreditArr()
                                {
                                    orderNo = scp.orderNo,
                                    lineNo = scp.lineNo,
                                    lineType = "0",
                                    date = scp.date,
                                    amount = "0",
                                    description = scp.description,
                                    number = scp.number,
                                    quantity = realCancel.ToString(),
                                    returnComments = scp.returnComments,
                                    returnNo = scp.returnNo,
                                    returnShipment = "false"
                                };
                                if (Convert.ToDouble(scp.qty_shipped) != 0)
                                {
                                    var itemList2 = new SalesCreditArr()
                                    {
                                        orderNo = scp.orderNo,
                                        lineNo = scp.lineNo,
                                        lineType = "0",
                                        date = scp.date,
                                        amount = "0",
                                        description = scp.description,
                                        number = scp.number,
                                        quantity = scp.qty_shipped,
                                        returnComments = scp.returnComments,
                                        returnNo = scp.returnNo,
                                        returnShipment = "true"
                                    };
                                    list.Add(itemList2);
                                }
                                    
                                list.Add(itemList);
                                
                            }
                            else
                            {
                                var itemList = new SalesCreditArr()
                                {
                                    orderNo = scp.orderNo,
                                    lineNo = scp.lineNo,
                                    lineType = "0",
                                    date = scp.date,
                                    amount = "0",
                                    description = scp.description,
                                    number = scp.number,
                                    quantity = scp.qty_refunded,
                                    returnComments = scp.returnComments,
                                    returnNo = scp.returnNo,
                                    returnShipment = scp.returnShipment
                                };
                                list.Add(itemList);
                            }
                        }
                    }

                    List<SalesCreditArr> list2 = new List<SalesCreditArr>();
                    list2 = (from DataRow dr in dat.Rows
                             select new SalesCreditArr()
                             {
                                 orderNo = getOrder(dr, "orderNo"),
                                 lineNo = getInt(dr, "lineNo")*10000,
                                 lineType = "1",
                                 date = getDateTime(dr, "date"),
                                 number = "41660",
                                 quantity = getString(dr, "qty_refunded"),
                                 description = "adjustment refund",
                                 amount = getAmount(dr, "adjustmentRefund"),
                                 returnShipment = getShipment(dr, "returnShipment"),
                                 returnComments = getString(dr, "number"),
                                 returnNo = getString(dr, "returnNo")
                             }).ToList();

                    List<SalesCreditArr> list3 = new List<SalesCreditArr>();
                    list3 = (from DataRow dr in dat.Rows
                             select new SalesCreditArr()
                             {
                                 orderNo = getOrder(dr, "orderNo"),
                                 lineNo = getInt(dr, "lineNo")*10000,
                                 lineType = "1",
                                 date = getDateTime(dr, "date"),
                                 number = "41640",
                                 quantity = getString(dr, "qty_refunded"),
                                 description = "adjustment refund for shipping",
                                 amount = Convert.ToString(getDouble(dr, "shipping_refunded")),
                                 returnShipment = getShipment(dr, "returnShipment"),
                                 returnComments = getString(dr, "number"),
                                 returnNo = getString(dr, "returnNo")
                             }).ToList();

                    List<SalesCreditArr> list4 = new List<SalesCreditArr>();
                    list4 = (from DataRow dr in dat.Rows
                             select new SalesCreditArr()
                             {
                                 orderNo = getOrder(dr, "orderNo"),
                                 lineNo = getInt(dr, "lineNo")*10000,
                                 lineType = "1",
                                 date = getDateTime(dr, "date"),
                                 number = "41651",
                                 quantity = getString(dr, "qty_refunded"),
                                 description = "adjustment fee / Tax fee",
                                 amount = getAmount(dr, "adjustmentFee"),
                                 returnShipment = getShipment(dr, "returnShipment"),
                                 returnComments = getString(dr, "number"),
                                 returnNo = getString(dr, "returnNo")
                             }).ToList();

                    List<SalesCreditArr> list5 = new List<SalesCreditArr>();
                    list5 = (from DataRow dr in dat.Rows
                             select new SalesCreditArr()
                             {
                                 orderNo = getOrder(dr, "orderNo"),
                                 lineNo = getInt(dr, "lineNo")*10000,
                                 lineType = "1",
                                 date = getDateTime(dr, "date"),
                                 number = "20530",
                                 quantity = getString(dr, "qty_refunded"),
                                 description = "adjustment refund for shipping tax",
                                 amount = Convert.ToString(getDouble(dr, "shipping_tax_refunded")),
                                 returnShipment = getShipment(dr, "returnShipment"),
                                 returnComments = getString(dr, "number"),
                                 returnNo = getString(dr, "returnNo")
                             }).ToList();

                    foreach (SalesCreditArr l4 in list4)
                    {
                        l4.amount = "-"+ l4.amount;
                        if (Convert.ToDouble(l4.amount) == 7.5)
                        {
                            l4.number = "41641";
                            l4.amount = "-7.5";
                            l4.description = "adjustment fee / Restocking fee";
                        }
                    }

                    var nl2 = new List<SalesCreditArr>();
                    foreach (SalesCreditArr sl2 in list2)
                    {

                        var d = nl2.Find(x => x.orderNo == sl2.orderNo && x.returnNo == sl2.returnNo);
                        if(d == null)
                        {
                            nl2.Add(sl2);
                        }
                    }

                    var nl4 = new List<SalesCreditArr>();
                    foreach (SalesCreditArr sl4 in list4)
                    {
                        var d = nl4.FirstOrDefault(x => x.orderNo == sl4.orderNo && x.returnNo == sl4.returnNo);
                        if (d == null)
                        {
                            nl4.Add(sl4);
                        }
                    }

                    list.AddRange(nl2);
                    list.AddRange(list3);
                    list.AddRange(list5);
                    list.AddRange(nl4);

                    var nl = new List<SalesCreditArr>();
                    var orders = new List<SalesOrder>();
                    foreach (SalesCreditArr i in list)
                    {
                        var order = orders.Find(x => x.orderNo == i.orderNo);
                        if(order == null)
                        {
                            var item = new SalesOrder()
                            {
                                orderNo = i.orderNo
                            };
                            orders.Add(item);
                        }
                    }
                    foreach (var o in orders)
                    {
                        var items = list.Where(x => x.orderNo == o.orderNo).ToList();
                        foreach(var sl in items)
                        {
                            var flag = false;
                            var cont = sl.lineNo;
                            do
                            {
                                var sequence = nl.FirstOrDefault(x => x.lineNo == cont && x.orderNo == sl.orderNo);
                                if (sequence != null)
                                {
                                    cont++;
                                }
                                else
                                {
                                    flag = true;
                                }

                            } while (flag == false);

                            sl.lineNo = cont;

                            if (sl.lineType == "1" && Convert.ToDouble(sl.amount) != 0)
                            {

                                if (sl.description == "adjustment refund for shipping tax")
                                {
                                    var r = nl.FirstOrDefault(x => x.description == "adjustment refund for shipping tax" && x.orderNo == sl.orderNo);
                                    if (r == null)
                                    {
                                        sl.returnShipment = "true";
                                        nl.Add(sl);
                                    }
                                }
                                else if (sl.description == "adjustment refund for shipping")
                                {
                                    var r = nl.FirstOrDefault(x => x.description == "adjustment refund for shipping" && x.orderNo == sl.orderNo);
                                    if (r == null)
                                    {
                                        sl.returnShipment = "true";
                                        nl.Add(sl);
                                    }
                                }
                                else
                                {
                                    nl.Add(sl);
                                }

                            }
                            else if (sl.lineType == "0")
                            {
                                nl.Add(sl);
                            }
                        }
                    }

                    var data = new SalesCreditRoot()
                    {
                        coReturn = nl
                    };
                    LogWriter.LogWrite("Return object obtained");
                    return (data);
                }  
            }
            catch (Exception e)
            {
                
                Console.WriteLine(e.ToString());
                LogWriter.LogWrite(e.ToString());
                return null;
            }
        }

        public static async Task RequestReturn(Parameters parameters,List<SalesCreditArr> list)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                };

                var root = new SalesCreditRoot()
                {
                    coReturn = new List<SalesCreditArr>()
                };
                root.coReturn.AddRange(list);
                Uri uPost = new Uri(parameters.returnEndpoint);
                string jsonBody = System.Text.Json.JsonSerializer.Serialize(root, options);
                Console.WriteLine("jsonBody" + jsonBody);
                LogWriter.LogWrite("jsonBody" + jsonBody);
                HttpClient httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Accept.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", parameters.token);
                HttpContent cPost = new StringContent(jsonBody, System.Text.Encoding.UTF8, "application/json");
                HttpResponseMessage contentPost = await httpClient.PostAsync(uPost, cPost);
                var responseString = await contentPost.Content.ReadAsStringAsync();
                LogWriter.LogWrite("Response" + responseString);
                Console.WriteLine("Response" + responseString);
                var first = list.FirstOrDefault();
                if (contentPost.IsSuccessStatusCode)
                {
                    if (responseString.Contains("Retry activity due to locking"))
                    {
                        LogWriter.LogWrite("The Tenting API didn't respond,it will try to process the order again");
                        Console.WriteLine("The Tenting API didn't respond,it will try to process the order again");
                        await RequestReturn(parameters, list);
                    }
                    if (responseString.Contains("timed out"))
                    {
                        LogWriter.LogWrite("The Tenging API didn't respond,it will try to process the order again");
                        Console.WriteLine("The Tenging API didn't respond,it will try to process the order again");
                        await RequestReturn(parameters, list);
                    }
                    if (responseString.Contains("nother user"))
                    {
                        LogWriter.LogWrite("The Tenging API didn't respond,it will try to process the order again");
                        Console.WriteLine("The Tenging API didn't respond,it will try to process the order again");
                        await RequestReturn(parameters, list);
                    }
                    if (responseString.Contains("Success"))
                    {
                        foreach (var en in list)
                        {
                            var log = new eCommerceFulfillmentExtended()
                            {
                                Attempts = 1,
                                created_ts = DateTime.Now,
                                eCommerceFulfillmentID = 0,
                                isProcessed = true,
                                OrderNumber = en.orderNo,
                                Response = responseString,
                                ActionDate = en.date,
                                Type = en.returnShipment == "true" ? "Return" : "Return/Cancellation",
                                Sku = en.number
                            };
                            var insert = await MagentoSupport.InsertIntoDB(log);
                            LogWriter.LogWrite($"Field inserted {insert}");
                            Console.WriteLine($"Field inserted {insert}");

                            LogWriter.LogWrite("Successful response");
                            Console.WriteLine("Successful response");
                        }
                    }
                    else
                    {
                        foreach (var en in list)
                        {
                            var log = new eCommerceFulfillmentExtended()
                            {
                                Attempts = 1,
                                created_ts = DateTime.Now,
                                eCommerceFulfillmentID = 0,
                                isProcessed = false,
                                OrderNumber = en.orderNo,
                                Response = responseString,
                                ActionDate = en.date,
                                Type = en.returnShipment == "true" ? "Return" : "Return/Cancellation",
                                Sku = en.number
                            };
                            var insert = await MagentoSupport.InsertIntoDB(log);
                            LogWriter.LogWrite($"Field inserted {insert}");
                            Console.WriteLine($"Field inserted {insert}");

                            LogWriter.LogWrite("Failure response");
                            Console.WriteLine("Failure response");
                        }
                    }
                }
                else
                {
                    foreach (var en in list)
                    {
                        var log = new eCommerceFulfillmentExtended()
                        {
                            Attempts = 1,
                            created_ts = DateTime.Now,
                            eCommerceFulfillmentID = 0,
                            isProcessed = false,
                            OrderNumber = en.orderNo,
                            Response = responseString,
                            ActionDate = en.date,
                            Type = en.returnShipment == "true" ? "Return" : "Return/Cancellation",
                            Sku = en.number
                        };
                        var insert = await MagentoSupport.InsertIntoDB(log);
                        LogWriter.LogWrite($"Field inserted {insert}");
                        Console.WriteLine($"Field inserted {insert}");

                        LogWriter.LogWrite("Failure response");
                        Console.WriteLine("Failure response");
                    }
                }
            }
            catch (Exception)
            {

                LogWriter.LogWrite("The service did not respond, it will try to process the order again");
                Console.WriteLine("The service did not respond, it will try to process the order again");
                await RequestReturn(parameters, list);
            }
            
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

        private static string getAmount(DataRow data, string param)
        {
            if (data[$"{param}"] == DBNull.Value)
            {
                return "0";
            }
            else
            {
                return Convert.ToString(data[$"{param}"]);
            }
        }

        private static string getQty(DataRow data, string param)
            {
                if (data[$"{param}"] == DBNull.Value)
                {
                    return "0";
                }
                else
                {
                    return Convert.ToString(data[$"{param}"]);
                }
            }

        private static double getDouble(DataRow data, string param)
            {
                if (data[$"{param}"] == DBNull.Value)
                {
                    return 0;
                }
                else
                {
                    return Convert.ToDouble(data[$"{param}"]);
                }
            }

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

