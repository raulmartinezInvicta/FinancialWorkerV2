using System;
using System.Linq;
using System.Threading.Tasks;

namespace NavPostingWorker
{

    public static class MainProcessing
    {
        public static async Task Process(Parameters parameters)
        {

            LogWriter.LogWrite("Main Process exec");
            LogWriter.LogWrite("=========================================\n");
            Console.WriteLine("Main Process exec");
            Console.WriteLine("=========================================\n");

            var shipments = ShipmentProcessing.ReadPendingShipments(parameters);

            //var returns = ReturnProcessing.GetReturns(parameters);

            //var refunds = RefundProcessing.ReadPendingRefund(parameters);

            var startTime = DateTime.Now;
            startTime = startTime.AddDays(-60);
            var endTime = DateTime.Now;
            endTime = endTime.AddDays(1);
            var time = startTime;
            
            do
            {
                var sh = shipments.shippingConfirmation.Where(x => x.shipmentDate >= time && x.shipmentDate < endTime).ToList();
                //var sh = shipments.shippingConfirmation.Where(x => x.shipmentDate >= time && x.shipmentDate < time.AddDays(1)).ToList();
                if (sh.Count() != 0)
                {
                    var orders = sh.Select(x => x.orderNo).Distinct().ToList();
                    if (orders.Count > 0)
                    {
                        foreach (var o in orders)
                        {
                            var dataItems = sh.Where(x => x.orderNo == o).ToList();
                            Console.WriteLine("Request Shipment");
                            await ShipmentProcessing.RequestShipment(parameters, dataItems);
                        }
                    }
                }

                //var rf = refunds.coRefund.Where(x => x.date >= time && x.date < time.AddDays(1)).ToList();
                //if (rf.Count() != 0)
                //{
                //    var orders = rf.Select(x => x.orderNo).Distinct().ToList();
                //    if (orders.Count > 0)
                //    {
                //        foreach (var o in orders)
                //        {
                //            var dataItems = rf.Where(x => x.orderNo == o).ToList();
                //            Console.WriteLine("Request refund");
                //            await RefundProcessing.RequestRefund(parameters, dataItems);
                //        }
                //    }

                //}

                //var rt = returns.Where(x => x.date >= time && x.date < time.AddDays(1)).ToList();
                //if (rt.Count() != 0)
                //{
                //    //foreach (SalesCreditArr rti in rt)
                //    //{
                //        //if (rti.lineType == "1" && rti.returnShipment == "false")
                //        //{
                //        //    rti.returnShipment = "true";
                //        //} 

                //        //if (rti.lineType == "1" && rti.quantity != "1")
                //        //{
                //        //    rti.quantity = "1";
                //        //}



                //        //var data = shipments.shippingConfirmation.Where(x => x.orderNo == rti.orderNo).FirstOrDefault();
                //        //if (data == null && rti.lineType == "1")
                //        //{
                //        //    rti.returnShipment = "false";
                //        //}
                //    //}
                //    var orders = rt.Select(x => x.orderNo).Distinct().ToList();
                //    if (orders.Count > 0)
                //    {

                //        foreach (var o in orders)
                //        {
                //            var dataItems = rt.Where(x => x.orderNo == o && x.returnShipment == "false").ToList();
                //            Console.WriteLine("Request Cancellations");
                //            if (dataItems.Count > 0)
                //            {
                //                await ReturnProcessing.RequestReturn(parameters, dataItems);
                //            }

                //            var dataItems2 = rt.Where(x => x.orderNo == o).ToList();
                //            Console.WriteLine("Request Returns");
                //            if (dataItems2.Count > 0)
                //            {
                //                await ReturnProcessing.RequestReturn(parameters, dataItems2);
                //            }
                //        }
                //    }

                //}
                time = time.AddDays(1);
            } while (time >= startTime && time <= endTime);

            
            
        }
    }
}
