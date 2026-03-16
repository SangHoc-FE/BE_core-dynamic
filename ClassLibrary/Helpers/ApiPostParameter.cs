using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Helpers
{
    public class ApiPostParameter
    {
        public ApiPostParameter()
        {

        }

        [Required(ErrorMessage = "Service name is required!")]
        [MaxLength(50)]
        [MinLength(2)]
        [RegularExpression(@"^([a-zA-Z0-9_]+)$")]
        public string ServiceName { get; set; }

        [Required(ErrorMessage = "Action name is required!")]
        [MaxLength(500)]
        [MinLength(2)]
        [RegularExpression(@"^([a-zA-Z0-9_]+)$")]
        public string ActionName { get; set; }

        //[Required(ErrorMessage = "Condition is required!")]
        //[StringArrayRequired(ErrorMessage = "Condition is required")]
        public object Condition { get; set; }


    }

    //public class StringArrayRequiredAttribute : ValidationAttribute
    //{
    //    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    //    {
    //        string[] array = value as string[];

    //        if (array == null || array.Any(item => string.IsNullOrEmpty(item)) || array.Length > 10)
    //        {
    //            return new ValidationResult(this.ErrorMessage);
    //        }
    //        else
    //        {
    //            return ValidationResult.Success;
    //        }
    //    }
    //}
}
