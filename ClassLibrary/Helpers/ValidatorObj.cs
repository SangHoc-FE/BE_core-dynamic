using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Helpers
{
    public class ValidatorObj
    {
        public ValidatorObj(string pattern, string message)
        {
            this.pattern = pattern;
            this.message = message;
        }

        public string pattern { get; set; }
        public string message { get; set; }
    }
}
