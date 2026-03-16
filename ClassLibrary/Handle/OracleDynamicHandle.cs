using ClassLibrary.Common;
using ClassLibrary.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ClassLibrary.Handle
{
    public class OracleDynamicHandle
    {
        private static readonly string MES_CORE = EditAppConfig.GetSetting("MES_CORE");

        public OracleDynamicHandle()
        {

        }

        private class Obj
        {
            public Obj(string name, string value, int length)
            {
                Name = name;
                Value = value;
                LengthName = length;
            }
            public int LengthName { get; set; }
            public string Name { get; set; }
            public string Value { get; set; }
        }

        static string HandleStringPrecededByQuote(string substring, string input, string valToReplace)
        {
            int index = input.IndexOf(substring);

            if (index > 0 && input[index - 1] == '\'')
            {
                return EncloseInSingleQuote(valToReplace);
            }
            else if (index > 0 && input[index - 1] == '"')
            {
                return EncloseInDoubleQuotes(valToReplace);
            }

            return valToReplace;
        }

        public static string EncloseInSingleQuote(string valToReplace)
        {
            StringBuilder escapedBuilder = new StringBuilder();

            foreach (char c in valToReplace)
            {
                if (c == '\\' || c == '\'')
                {
                    escapedBuilder.Append('\\');
                }

                escapedBuilder.Append(c);
            }

            return escapedBuilder.ToString();
        }
        public static string EncloseInDoubleQuotes(string substring)
        {
            StringBuilder escapedBuilder = new StringBuilder();

            foreach (char c in substring)
            {
                if (c == '\\' || c == '"')
                {
                    escapedBuilder.Append('\\');
                }

                escapedBuilder.Append(c);
            }

            return escapedBuilder.ToString();
        }

        public static APIReturn QueryData(ApiPostParameter apiPostParameter)
        {
            string serviceName = apiPostParameter.ServiceName;
            string actionName = apiPostParameter.ActionName;
            dynamic conditionObj = apiPostParameter.Condition;

            ColorConsole.WriteLine($@" | Service name: {serviceName}, action name: {actionName}, condition: {Convert.ToString(conditionObj)}");

            List<Obj> conditionList = new List<Obj>();
            List<Obj> listObj = new List<Obj>();
            try
            {
                if (conditionObj != null && ((object)conditionObj).GetType() != typeof(string) && ((object)conditionObj).GetType() != typeof(int))
                {
                    // sort condition desc by propName
                    foreach (var prop in conditionObj)
                    {
                        string propName = prop.Name;
                        string propValue = prop.Value.ToString();
                        listObj.Add(new Obj(propName, propValue, propName.Length));
                    }
                }
                //var xxx = listObj.OrderBy(x => x.LengthName).ToList();
                conditionList = (from x in listObj select x).OrderByDescending(c => c.LengthName).ToList();
            }
            catch (Exception ex)
            {
                ColorConsole.Error(" | " + JsonConvert.SerializeObject(ex));
                return new APIReturn(172, "Could not query data: condition was invalid", null);
            }

            try
            {

                var oracleInstance = ConnectOracle.Instance();
                string cmdStr = $@"select * from {MES_CORE}.api where Service_Name = '{serviceName}' and Action_Name = '{actionName}'";
                List<dynamic> objList = oracleInstance.GetData(cmdStr);

                if (objList == null || objList.Count == 0)
                {
                    return new APIReturn(163, "Could not query data: no data row in api table match with input", null);
                }
                else
                {
                    // get sql cmd string value:
                    string sqlCmdVal = "";
                    string validateVal = "";
                    string sqlCmdInputCheckVal = "";
                    for (int i = 0; i < objList.Count; i++)
                    {
                        foreach (var prop in objList[i])
                        {
                            string propName = prop.Key;
                            var propValue = prop.Value;
                            if (propName.ToUpper().Equals("SQL_CMD"))
                            {
                                sqlCmdVal = propValue.ToString();
                                //sqlCmdVal = sqlCmdVal.Replace("\r", "");
                            }
                            if (propName.ToUpper().Equals("VALIDATE_VALUE"))
                            {
                                validateVal = propValue.ToString();
                            }
                            if (propName.ToLower().Equals("sql_cmd_input_check"))
                            {
                                sqlCmdInputCheckVal = propValue.ToString();
                                //sqlCmdInputCheckVal = sqlCmdVal.Replace("\r", "");
                            }
                        }
                    }

                    if (sqlCmdVal == null || sqlCmdVal.Trim().Length == 0)
                    {
                        return new APIReturn(164, "could not query data: no data in Sql_Cmd", null);
                    }

                    if (sqlCmdVal.Contains("$") || (sqlCmdInputCheckVal != null && sqlCmdInputCheckVal.Contains("$")))
                    {
                        if (conditionObj == null)
                        {
                            return new APIReturn(165, "could not query data: sql cmd has variable but condition is null", null);
                        }
                        if (validateVal != null && validateVal.Trim().Length > 0)
                        {
                            // convert validate object string to object
                            int count = 0;
                            List<string> errorList = new List<string>();
                            List<dynamic> validateList = new List<dynamic>();
                            try
                            {
                                validateList = JsonConvert.DeserializeObject<List<dynamic>>(validateVal);
                            }
                            catch (Exception ex)
                            {
                                ColorConsole.WriteLine(" | Error query data: " + ex.ToString());
                                return new APIReturn(171, "could not query data: validate value was wrong format", null);
                            }
                            for (int i = 0; i < validateList.Count; i++)
                            {
                                string validateKey = null;
                                string validatePattern = null;
                                string validateMessage = null;
                                foreach (var prop in validateList[i])
                                {
                                    string propName = prop.Name;
                                    var propValue = prop.Value;
                                    if (propName.ToUpper().Equals("KEY"))
                                    {
                                        validateKey = propValue.ToString();
                                    }
                                    if (propName.ToUpper().Equals("PATTERN"))
                                    {
                                        validatePattern = propValue.ToString();
                                    }
                                    if (propName.ToUpper().Equals("MESSAGE"))
                                    {
                                        validateMessage = propValue.ToString();
                                    }
                                }
                                if (validateKey == null || validatePattern == null || validateMessage == null)
                                {
                                    return new APIReturn(166, "could not query data: validate must be object array includes key, pattern and message", null);
                                }
                                foreach (var prop in conditionObj)
                                {
                                    string propName = prop.Name;
                                    var propValue = prop.Value;
                                    if (propName.Equals(validateKey))
                                    {
                                        count++;
                                        // check regex in validate with value of condition object
                                        var reg = new Regex(validatePattern);
                                        if (!reg.IsMatch(propValue.ToString()))
                                        {
                                            //return new APIReturn(153, validateMessage, null);
                                            errorList.Add(validateMessage);
                                        }
                                    }
                                }
                            }
                            //if(errorList.Count > 0)
                            //{
                            //    return new APIReturn(153, "Input value was invalid", errorList.Cast<object>().ToList());
                            //}

                            if (count == validateList.Count)
                            {
                                // insert value into sql_cmd
                                if (sqlCmdVal.Contains("$"))
                                {
                                    //foreach (var prop in conditionObj)
                                    //{
                                    //    string propName = prop.Name;
                                    //    string propValue = prop.Value.ToString();
                                    //    sqlCmdVal = sqlCmdVal.Replace($@"${propName}", propValue);
                                    //}
                                    for (int o = 0; o < conditionList.Count; o++)
                                    {

                                        sqlCmdVal = sqlCmdVal.Replace($@"${conditionList[o].Name}", HandleStringPrecededByQuote($@"${conditionList[o].Name}", sqlCmdVal, conditionList[o].Value));
                                    }
                                }
                                // replace value into sql_cmd_input_check
                                bool isCallProcedure = false;
                                if (sqlCmdInputCheckVal != null && sqlCmdInputCheckVal.Length > 0 && sqlCmdInputCheckVal.Contains("$"))
                                {
                                    //foreach (var prop in conditionObj)
                                    //{
                                    //    string propName = prop.Name;
                                    //    string propValue = prop.Value.ToString();
                                    //    sqlCmdInputCheckVal = sqlCmdInputCheckVal.Replace($@"${propName}", propValue);
                                    //}
                                    for (int o = 0; o < conditionList.Count; o++)
                                    {
                                        sqlCmdInputCheckVal = sqlCmdInputCheckVal.Replace($@"${conditionList[o].Name}", HandleStringPrecededByQuote($@"${conditionList[o].Name}", sqlCmdVal, conditionList[o].Value));
                                    }
                                    isCallProcedure = true;
                                }
                                if (isCallProcedure)
                                {
                                    // call procesdure
                                    List<dynamic> rs1Obj = oracleInstance.GetData(sqlCmdInputCheckVal, new ResultDb());
                                    //List<ResultDb> rs1 = convertObj(rs1Obj, new ResultDb()).Cast<ResultDb>().ToList();
                                    List<ResultDb> rs1 = rs1Obj.Cast<ResultDb>().ToList();
                                    if (rs1.Count == 0)
                                    {
                                        return new APIReturn(168, "could not query data: could not call procedure input check", null);
                                    }
                                    if (rs1[0].Result.Equals("1"))
                                    {
                                        if (errorList.Count > 0)
                                        {
                                            return new APIReturn(153, "Input value was invalid", errorList.Cast<object>().ToList());
                                        }
                                        // query sql_cmd
                                        return queryDbByCmdType(sqlCmdVal);
                                    }
                                    else
                                    {
                                        //return new APIReturn(155, rs1[0].Result, null);
                                        //List<string> eList = new List<string>();
                                        for (int e = 0; e < rs1.Count; e++)
                                        {
                                            //eList.Add(rs1[e].Result);
                                            errorList.Add(rs1[e].Result);
                                        }
                                        return new APIReturn(155, "Input value was invalid", errorList.Cast<object>().ToList());
                                    }
                                }
                                else
                                {
                                    if (errorList.Count > 0)
                                    {
                                        return new APIReturn(153, "Input value was invalid", errorList.Cast<object>().ToList());
                                    }
                                    // query sql_cmd
                                    return queryDbByCmdType(sqlCmdVal);
                                }
                            }
                            else
                            {
                                return new APIReturn(167, "could not query data: qty property of condition is not enough with qty of item in Validate column", null);
                            }

                        }
                        // no validate
                        else
                        {
                            if (sqlCmdVal.Contains("$"))
                            {
                                //foreach (var prop in conditionObj)
                                //{
                                //    string propName = prop.Name;
                                //    string propValue = prop.Value.ToString();
                                //    sqlCmdVal = sqlCmdVal.Replace($@"${propName}", propValue);
                                //}
                                for (int o = 0; o < conditionList.Count; o++)
                                {
                                    sqlCmdVal = sqlCmdVal.Replace($@"${conditionList[o].Name}", HandleStringPrecededByQuote($@"${conditionList[o].Name}", sqlCmdVal, conditionList[o].Value));
                                }
                            }

                            bool isCallProcedure = false;
                            if (sqlCmdInputCheckVal != null && sqlCmdInputCheckVal.Length > 0 && sqlCmdInputCheckVal.Contains("$"))
                            {
                                //foreach (var prop in conditionObj)
                                //{
                                //    string propName = prop.Name;
                                //    string propValue = prop.Value.ToString();
                                //    sqlCmdInputCheckVal = sqlCmdInputCheckVal.Replace($@"${propName}", propValue);
                                //}
                                for (int o = 0; o < conditionList.Count; o++)
                                {
                                    sqlCmdInputCheckVal = sqlCmdInputCheckVal.Replace($@"${conditionList[o].Name}", HandleStringPrecededByQuote($@"${conditionList[o].Name}", sqlCmdVal, conditionList[o].Value));
                                }
                                isCallProcedure = true;
                            }
                            if (isCallProcedure)
                            {
                                // call procesdure
                                List<dynamic> rs1Obj = oracleInstance.GetData(sqlCmdInputCheckVal, new ResultDb());
                                //List<ResultDb> rs1 = convertObj(rs1Obj, new ResultDb()).Cast<ResultDb>().ToList();
                                List<ResultDb> rs1 = rs1Obj.Cast<ResultDb>().ToList();
                                if (rs1.Count == 0)
                                {
                                    return new APIReturn(168, "could not query data: could not call procedure input check", null);
                                }
                                if (rs1[0].Result.Equals("1"))
                                {
                                    // query sql_cmd
                                    return queryDbByCmdType(sqlCmdVal);
                                }
                                else
                                {
                                    return new APIReturn(155, rs1[0].Result, null);
                                }
                            }
                            else
                            {
                                // query sql_cmd
                                return queryDbByCmdType(sqlCmdVal);
                            }
                        }
                    }
                    else
                    {
                        // query sql_cmd
                        return queryDbByCmdType(sqlCmdVal);
                    }
                }
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine(" | Error query data: " + ex.ToString());
                return new APIReturn(170, "Could not query data", null);
            }
        }

        private static APIReturn queryDbByCmdType(string cmd)
        {
            try
            {
                var oracleInstance = ConnectOracle.Instance();
                string str = cmd.Substring(0, 10);
                if (str.ToLower().Contains("select") || str.ToLower().Contains("call") || str.ToLower().Contains("with"))
                {
                    List<dynamic> rs = oracleInstance.GetData(cmd);
                    // trả content lỗi khi truy vấn có exception
                    if(rs != null && rs.Count == 1)
                    {
                        var ee = rs[0].GetType().GetProperty("Error_Exception");
                        if(ee != null)
                        {
                            return new APIReturn(400, "NG", new List<object>() { new { Error_Content = ee.GetValue(rs[0])?.ToString() } }.Cast<object>().ToList());
                        }
                    }

                    return new APIReturn(200, "ok", rs);
                }
                else
                {
                    List<string> cmdList = new List<string>() { cmd };
                    bool rsHoldLot = oracleInstance.RunTransaction(cmdList);
                    if (rsHoldLot)
                    {
                        return new APIReturn(200, "ok", null);
                    }
                    else
                    {
                        ColorConsole.WriteLine(" | Could not run transaction");
                        return new APIReturn(222, "Could not run transaction", null);
                    }
                }
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine(" | Could not query data: sql_cmd has problem. " + ex.ToString());
                return new APIReturn(169, "Could not query data: sql_cmd has problem", null);
            }
        }

        private static List<object> convertObj(List<dynamic> objList, object dynamicObjectInput)
        {
            List<object> returnObj = new List<object>();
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
                                ColorConsole.WriteLine(" | Error getTable - convert content to object: " + ex.ToString());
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

    }
}
