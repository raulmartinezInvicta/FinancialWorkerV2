using System;
using System.Data.SqlClient;

namespace NavPostingWorker
{


    public class JsonEntry {
        public int PayloadType {get;set;}
        public string JSON{get;set;}
        public int wasProcessed {get;set;}
        public string responseString{get;set;}
        public string urlString {get;set;}
        public Int64 EntityID {get;set;} 
    }

    public static class JsonLoggerSupport
    {
        public static DateTime GetLatestPost(Parameters parameters, int payloadtype)
        {
            DateTime lastPost=DateTime.Now;
            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();

                builder.ConnectionString = parameters.connectionString;

                using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
                {
                    Console.WriteLine("\nQuery Max Date for Payload Type:");
                    Console.WriteLine("=========================================\n");


                    String sql = @"	select ISNULL(max(AddedDate),GETDATE()) from DataLogJSON where PayloadType = "+payloadtype;

                    connection.Open();

                    Console.WriteLine("SQL: " + sql);
                    LogWriter.LogWrite("SQL: " + sql);                    

                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 20000;
                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            while (reader.Read())
                            {
                                lastPost=reader.GetDateTime(0);                                
                            }
                        }
                    }
                }
                return lastPost;
            }

            catch (SqlException e)
            {
                Console.WriteLine(e.ToString());
                LogWriter.LogWrite(e.ToString());
                return lastPost;
            }

        }

        public static bool CheckEntityId(int entityID, int payloadType, Parameters parameters)
        {
            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();

                builder.ConnectionString = parameters.connectionString;

                using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
                {
                    Console.WriteLine("\nQuery Entity ID in JSOn Log:");
                    Console.WriteLine("=========================================\n");


                    String sql = "	select count(*) from DataLogJSON where PayloadType = "+payloadType+ " and EntityID="+entityID;

                    connection.Open();

                    Console.WriteLine("SQL: " + sql);
                    LogWriter.LogWrite("SQL: " + sql);                    

                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 20000;
                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            while (reader.Read())
                            {
                                var count = reader.GetInt32(0);
                                if (count>0) return true;                                
                            }
                        }
                    }
                }
                return false;
            }

            catch (SqlException e)
            {
                Console.WriteLine(e.ToString());
                LogWriter.LogWrite(e.ToString());
                return false;
            }

        }

        public static void SaveJSONLog (JsonEntry entry, Parameters parameters, String urlString) {

            // INSERT STATEMENT
            String sql2 = string.Format(" insert into DataLogJSON (PayloadType,JSON,AddedDate,wasProcessed,responseString, EntityID,urlString) values ({0},'{1}',GETDATE(),{2},'{3}',{4},'{5}'); ",
            entry.PayloadType,entry.JSON,entry.wasProcessed,entry.responseString,entry.EntityID,urlString );

            using (SqlConnection connection2 = new SqlConnection(parameters.connectionString))
            {
                connection2.Open();
                Console.WriteLine("sql2:" + sql2);
                LogWriter.LogWrite("sql2:" + sql2);

                using (SqlCommand command2 = new SqlCommand(sql2, connection2))
                {
                    try
                    {
                        command2.ExecuteNonQuery();
                    }
                    catch (SqlException e)
                    {
                        Console.WriteLine(e);
                        LogWriter.LogWrite(e.ToString());
                    }
                }

            }


        }
 
    }
}
