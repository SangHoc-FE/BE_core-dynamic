using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http.ModelBinding;
using System.Web.Http;
using ClassLibrary.Helpers;
using ClassLibrary.Handle;
using ClassLibrary.Common;

namespace ClassLibrary.Controllers
{
    public class DynamicsController : ApiController
    {
        [HttpPost]
        public IHttpActionResult Post([FromBody] ApiPostParameter inputData)
        {
            APIReturn rs = new APIReturn();
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Select(x => x.Value.Errors)
                    .Where(y => y.Count > 0)
                    .ToList();
                List<string> listError = new List<string>();
                ModelState.Values.SelectMany(v => v.Errors).ToList().ForEach(x => listError.Add(x.ErrorMessage));
                List<string> keyList = new List<string>(ModelState.Keys);
                int codeIndex = 222;
                for (int i = 0; i < keyList.Count; i++)
                {
                    listError[i] = keyList[i] + " | " + listError[i];
                    if (keyList[i].Contains("ServiceName"))
                    {
                        codeIndex = 160;
                    }
                    else if (keyList[i].Contains("ActionName"))
                    {
                        codeIndex = 161;
                    }
                    else if (keyList[i].Contains("Condition"))
                    {
                        codeIndex = 162;
                    }
                }

                ColorConsole.WriteLine(" | Query data: Invalid input");
                rs.code = codeIndex;
                rs.message = "Query data: Invalid input";
                rs.data = listError.Cast<object>().ToList();
                return Ok(rs);
            }

            //rs = NewDynamicsHandle.QueryData(inputData);
            rs = OracleDynamicHandle.QueryData(inputData);
            return Ok(rs);
        }

    }
}
