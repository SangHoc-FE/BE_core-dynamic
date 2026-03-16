using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Common
{
    public class ConnectMySQL
    {
        private ConnectMySQL()
        {

        }

        private MySqlConnection conn = null;
        public MySqlConnection Connection
        {
            get { return conn; }
        }

        private static ConnectMySQL _instance = null;
        public static ConnectMySQL Instance()
        {
            _instance = new ConnectMySQL();
            return _instance;
        }
        public bool IsConnect(string dbName)
        {
            if (Connection == null)
            {

                string dbHost = EditAppConfig.GetSetting("DB_Host");
                string dbPort = EditAppConfig.GetSetting("DB_Port");
                string dbUser = EditAppConfig.GetSetting("DB_User");
                string dbPassword = EditAppConfig.GetSetting("DB_Password");

                string connstring = string.Format("Server=" + dbHost + "; port=" + dbPort + "; database={0}; UID=" + dbUser + "; password=" + dbPassword + "; SslMode = none; Allow User Variables=True; Character Set=UTF8", dbName);

                try
                {
                    conn = new MySqlConnection(connstring);
                    conn.Open();
                }
                catch (Exception ex)
                {
                    ColorConsole.WriteLine(" | Error open connection MySQL: " + ex.ToString());
                    throw ex;
                    //return false;
                }
            }
            return true;
        }

        public void Close()
        {
            conn.Close();
            conn.Dispose();
        }

        public List<object> getTable(string cmdStr, string dbName)
        {
            List<dynamic> objList = new List<dynamic>();
            try
            {
                var dbCon = Instance();
                if (dbCon.IsConnect(dbName))
                {
                    var cmd1 = new MySqlCommand(cmdStr, dbCon.Connection);
                    var reader = cmd1.ExecuteReader();

                    List<string> nameColTb = new List<string>();
                    for (int col = 0; col < reader.FieldCount; col++)
                    {
                        var nameVal = reader.GetName(col).ToString();
                        //var fieldTypeVal = reader.GetFieldType(col).ToString();
                        //var dataTypeVal = reader.GetDataTypeName(col).ToString();
                        nameColTb.Add(nameVal);
                    }

                    while (reader.Read())
                    {
                        var x = new ExpandoObject() as IDictionary<string, Object>;
                        for (int i = 0; i < nameColTb.Count(); i++)
                        {
                            x.Add(nameColTb[i], (reader.IsDBNull(i)) ? "" : reader.GetString(nameColTb[i]));
                        }
                        objList.Add(x);
                    }
                    reader.Close();
                    reader.Dispose();
                    dbCon.Connection.Close();
                }
            }
            catch (Exception ex)
            {
                if (Connection != null)
                {
                    Connection.Close();
                }
                ColorConsole.WriteLine(" | Error getTable: " + ex.ToString());
                //return null;
                throw ex;
            }
            return objList;

            //List<object> returnObj = new List<object>();
            //for (int i = 0; i < objList.Count; i++)
            //{
            //    foreach (var prop in objList[i])
            //    {
            //        string propName = prop.Key;
            //        var propValue = prop.Value;
            //        foreach (var pp in dynamicObjectInput.GetType().GetProperties())
            //        {
            //            if (propName.ToUpper().Equals(pp.Name.ToUpper()))
            //            {
            //                try
            //                {
            //                    dynamicObjectInput.GetType().GetProperty(pp.Name).SetValue(
            //                        dynamicObjectInput,
            //                        Convert.ChangeType(propValue, ((dynamicObjectInput.GetType().GetProperty(pp.Name)).PropertyType)));

            //                }
            //                catch (Exception ex)
            //                {
            //                    Console.WriteLine(" | Error getTable - convert content to object: " + ex.ToString());
            //                    return null;
            //                }
            //            }
            //        }
            //    }
            //    var cloneObj = JsonConvert.DeserializeObject(JsonConvert.SerializeObject(dynamicObjectInput), dynamicObjectInput.GetType());
            //    returnObj.Add(cloneObj);
            //}
            //return returnObj;
        }

        public bool RunTransaction(List<string> queryList, string dbName)
        {
            string dbHost = EditAppConfig.GetSetting("DB_Host");
            string dbPort = EditAppConfig.GetSetting("DB_Port");
            string dbUser = EditAppConfig.GetSetting("DB_User");
            string dbPassword = EditAppConfig.GetSetting("DB_Password");

            //string connstring = string.Format("Server=" + dbHost + "; database={0}; UID=" + dbUser + "; password=" + dbPassword + "; SslMode = none; Allow User Variables=True; Character Set=UTF8", dbName);
            string connstring = string.Format("Server=" + dbHost + "; port=" + dbPort + "; database={0}; UID=" + dbUser + "; password=" + dbPassword + "; SslMode = none; Allow User Variables=True; Character Set=UTF8", dbName);

            MySqlConnection myConnection = new MySqlConnection(connstring);
            myConnection.Open();

            MySqlCommand myCommand = myConnection.CreateCommand();
            MySqlTransaction myTrans;

            // Start a local transaction
            myTrans = myConnection.BeginTransaction();
            // Must assign both transaction object and connection
            // to Command object for a pending local transaction
            myCommand.Connection = myConnection;
            myCommand.Transaction = myTrans;
            string sqlTemp = "";
            int indexTemp = -1;
            try
            {
                for (int i = 0; i < queryList.Count; i++)
                {
                    sqlTemp = queryList[i];
                    indexTemp = i;
                    myCommand.CommandText = queryList[i];
                    myCommand.ExecuteNonQuery();
                }

                myTrans.Commit();
                Console.WriteLine(" | Mysql transaction: Both records are written to database.");
                return true;
            }
            catch (Exception e)
            {
                try
                {
                    ColorConsole.WriteLine($@" | Error transaction: {Environment.NewLine}(1)-index: {indexTemp} {Environment.NewLine}(2)-sql cmd:{Environment.NewLine}{sqlTemp}{Environment.NewLine}");
                    ColorConsole.WriteLine($@" | Error transaction: {e.ToString()}");
                    myTrans.Rollback();
                }
                catch (SqlException ex)
                {
                    if (myTrans.Connection != null)
                    {
                        ColorConsole.WriteLine("An exception of type " + ex.GetType() +
                        " was encountered while attempting to roll back the transaction.");
                    }
                }

                Console.WriteLine("An exception of type " + e.GetType() +
                " was encountered while inserting the data.");
                Console.WriteLine("Neither record was written to database.");
                return false;
            }
            finally
            {
                myConnection.Close();
            }
        }
    }
}
