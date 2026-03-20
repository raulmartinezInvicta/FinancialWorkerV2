using System;

namespace NavPostingWorker
{
    public class eCommerceFulfillmentExtended
    {
        public int ID { get; set; }
        public int eCommerceFulfillmentID { get; set; }
        public string Type { get; set; }
        public string OrderNumber { get; set; }
        public bool isProcessed { get; set; }
        public DateTime created_ts { get; set; }
        public int Attempts { get; set; }
        public string Response { get; set; }
        public DateTime? ActionDate { get; set; }
        public string Sku { get; set; }

    }
}
