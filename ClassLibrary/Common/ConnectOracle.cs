using Newtonsoft.Json;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Common
{
    public class ConnectOracle
    {
        DataSet ds;
        public ConnectOracle()
        {

        }

        private OracleConnection conn = null;
        public OracleConnection Connection
        {
            get { return conn; }
        }

        private static ConnectOracle _instance = null;
        public static ConnectOracle Instance()
        {
            _instance = new ConnectOracle();
            return _instance;
        }

        static private string GetConnectionString()
        {
            string v_CnnString;
            string DB_Host = EditAppConfig.GetSetting("ORACLE_DB_Host");
            string DB_User = EditAppConfig.GetSetting("ORACLE_DB_User");
            string DB_Password = EditAppConfig.GetSetting("ORACLE_DB_Password");

            // string connectionString = "Data Source={0}:{1}/{2};User Id={3};Password={4};Pooling=true; Max Pool Size=40; Connection Timeout=60;";
            // string connectionString = "Data Source=YourOracleServerAddress:YourPort/YourServiceName;User Id=YourUsername;Password=YourPassword;";
            v_CnnString = "Data Source={0}; User ID={1}; Password={2}; Pooling=true; Max Pool Size=40; Connection Timeout=60;";
            v_CnnString = string.Format(v_CnnString, DB_Host, DB_User, DB_Password);
            return v_CnnString;
        }

        public void ExecuteCommmandNonQuery(string SqlCommand)
        {
            string connectionString = GetConnectionString();
            using (var connection = new OracleConnection(connectionString))
            {
                connection.Open();
                OracleCommand command = connection.CreateCommand();
                command.CommandText = SqlCommand;
                command.CommandType = CommandType.Text;
                command.ExecuteNonQuery();
                connection.Close();
                connection.Dispose();
            }
        }

        // get return data is a list specific object, if dynamicObjectInput = null or no value => return list object by sql query
        public List<object> GetData(string SqlCommand, object dynamicObjectInput = null)
        {
            try
            {
                string connectionString = GetConnectionString();
                using (var connection = new OracleConnection(connectionString))
                {
                    try
                    {
                        connection.Open();
                        OracleCommand command = connection.CreateCommand();
                        command.CommandText = SqlCommand;
                        command.CommandType = CommandType.Text;
                        OracleDataAdapter Adapter = new OracleDataAdapter(command) { SuppressGetDecimalInvalidCastException = true };
                        ds = new DataSet();
                        Adapter.Fill(ds);
                        connection.Close();
                        connection.Dispose();
                    }
                    catch (Exception ex)
                    {
                        connection?.Close();
                        connection?.Dispose();
                        ColorConsole.WriteLine("ORACLE connection | Error - could not get data::: " + ex.ToString());
                        //return null;
                        return new List<object>()
                        {
                            new { Error_Exception = ex.ToString() }
                        };
                    }
                }
                List<dynamic> objList = ConverDataTableToList(ds.Tables[0]);
                // 1.convert prop to camel case prop name
                List<dynamic> newObjList = ConvertToCamelCaseListObj(objList);
                if (dynamicObjectInput == null)
                {
                    return newObjList;
                }
                return ConvertObj(newObjList, dynamicObjectInput);
                // 2. return pure object in db
                //if (dynamicObjectInput == null)
                //{
                //    return objList;
                //}
                //return ConvertObj(objList, dynamicObjectInput);
            }
            catch (Exception exx)
            {
                ColorConsole.WriteLine("ORACLE connection | Error - could not get data: " + exx.ToString());
                //return null;
                return new List<object>()
                {
                    new { Error_Exception = exx.ToString() }
                };
            }

        }

        private List<dynamic> ConverDataTableToList(DataTable dt)
        {
            List<dynamic> objList = new List<dynamic>();
            List<string> nameColTb = new List<string>();
            for (int row = 0; row < dt.Rows.Count; row++)
            {
                var x = new ExpandoObject() as IDictionary<string, Object>;
                for (int col = 0; col < dt.Columns.Count; col++)
                {
                    // Không dùng Trim() để giữ lại khoảng trắng đầu và cuối
                    x.Add(
                        dt.Columns[col].ColumnName
                            .Replace($@" ", "_").Replace("/", "_").Replace("(", "")
                            .Replace(")", "_").Replace(".", "").Replace("-", "_"),
                        dt.Rows[row][col].ToString() // Loại bỏ .Trim() để giữ lại khoảng trắng
                    );
                }
                objList.Add(x);
            }
            return objList;
        }

        private List<object> ConvertObj(List<dynamic> objList, object dynamicObjectInput)
        {
            List<object> returnObj = new List<object>();

            try
            {
                for (int i = 0; i < objList.Count; i++)
                {
                    foreach (var prop in objList[i])
                    {
                        string propName = prop.Key;
                        var propValue = prop.Value;
                        foreach (var pp in dynamicObjectInput.GetType().GetProperties())
                        {
                            if (propName.ToUpper().Equals(pp.Name.ToUpper()))
                            {
                                try
                                {
                                    dynamicObjectInput.GetType().GetProperty(pp.Name).SetValue(
                                        dynamicObjectInput,
                                        Convert.ChangeType(propValue, ((dynamicObjectInput.GetType().GetProperty(pp.Name)).PropertyType)));
                                }
                                catch (Exception ex)
                                {
                                    ColorConsole.WriteLine("ORACLE connection | Error convert content to object::: " + ex.ToString());
                                    return null;
                                }
                            }
                        }
                    }
                    var cloneObj = JsonConvert.DeserializeObject(JsonConvert.SerializeObject(dynamicObjectInput), dynamicObjectInput.GetType());
                    returnObj.Add(cloneObj);
                }
                return returnObj;
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine("ORACLE connection | Error convert content to object: " + ex.ToString());
                return null;
            }            
        }

        public bool RunTransaction(List<string> queryList)
        {
            string sqlTemp = "";
            int indexTemp = -1;

            try
            {
                string connectionString = GetConnectionString();
                using (OracleConnection connection = new OracleConnection(connectionString))
                {
                    connection.Open();
                    OracleTransaction transaction = connection.BeginTransaction();
                    try
                    {
                        for (int i = 0; i < queryList.Count; i++)
                        {
                            sqlTemp = queryList[i];
                            indexTemp = i;

                            OracleCommand command = connection.CreateCommand();
                            command.Transaction = transaction;
                            command.CommandText = queryList[i];
                            command.ExecuteNonQuery();
                        }
                        
                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        ColorConsole.WriteLine("Run transaction: Error occurred. Rolling back transaction.");
                        ColorConsole.WriteLine(ex.Message);
                        ColorConsole.WriteLine($@" | Error transaction: {Environment.NewLine}(1)-index: {indexTemp} {Environment.NewLine}(2)-sql cmd:{Environment.NewLine}{sqlTemp}{Environment.NewLine}");

                        try
                        {
                            transaction.Rollback();
                        }
                        catch (Exception rollbackEx)
                        {
                            ColorConsole.WriteLine("Run transaction: Rollback failed: " + rollbackEx.Message);
                        }
                        return false;
                    }
                }
            }
            catch (Exception ex1)
            {
                ColorConsole.WriteLine("Run transaction: could not execute: " + ex1.Message);
                return false;
            }                        
        }

        private List<dynamic> ConvertToCamelCaseListObj(List<dynamic> input)
        {
            try
            {
                List<dynamic> output = new List<dynamic>();
                for (int i = 0; i < input.Count; i++)
                {
                    var newItem = new ExpandoObject() as IDictionary<string, Object>;
                    foreach (var item in input[i])
                    {
                        string itemPropName = ConvertToCamelCaseStr(item.Key);
                        var itemValue = item.Value;
                        
                        newItem.Add(itemPropName, itemValue);
                    }
                    output.Add(newItem);
                }

                return output;
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine("ORACLE connection | Error - could not convert to camel case object: " + ex.ToString());
                throw;
            }
        }

        private string ConvertToCamelCaseStr(string input)
        {
            try
            {
                input = input.ToLower();
                string output = "";
                if (input.Contains("_"))
                {
                    List<string> list = input.Split('_').ToList();
                    List<string> newList = new List<string>();
                    for (int i = 0; i < list.Count; i++)
                    {
                        newList.Add($@"{list[i].Substring(0, 1).ToUpper()}{list[i].Substring(1)}");
                    }
                    output = String.Join("_", newList);
                }
                else
                {
                    output = $@"{input.Substring(0, 1).ToUpper()}{input.Substring(1)}";
                }

                return output;
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine("ORACLE connection | Error - could not convert to camel case string: " + ex.ToString());
                throw;
            }
        }
    }

}
