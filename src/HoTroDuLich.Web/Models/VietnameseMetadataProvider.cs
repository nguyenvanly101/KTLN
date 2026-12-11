using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace HoTroDuLich.Web.Models;
public class VietnameseMetadataProvider : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.Attributes.OfType<ValidationAttribute>()) Localize(attribute);
        // [Required] ngầm định cho chuỗi không null (vd. CommandInput.Text) được MVC thêm thẳng vào ValidatorMetadata,
        // không có trong Attributes, nên trước đây vẫn báo tiếng Anh "The ... field is required.".
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>()) Localize(attribute);
    }

    // Gan thong bao tieng Viet cho mot thuoc tinh kiem tra chua co thong bao rieng.
    public static void Localize(ValidationAttribute attribute)
    {
        if (attribute.ErrorMessage != null || attribute.ErrorMessageResourceType != null) return;
        attribute.ErrorMessage = attribute switch
        {
            RequiredAttribute => "Vui lòng nhập {0}.",
            EmailAddressAttribute => "Vui lòng nhập địa chỉ email hợp lệ.",
            MinLengthAttribute => "{0} cần có ít nhất {1} ký tự.",
            MaxLengthAttribute => "{0} không được vượt quá {1} ký tự.",
            StringLengthAttribute => "{0} không được vượt quá {1} ký tự.",
            RangeAttribute => "{0} phải nằm trong khoảng từ {1} đến {2}.",
            CompareAttribute => "Thông tin xác nhận không khớp. Vui lòng kiểm tra lại.",
            RegularExpressionAttribute => "{0} không đúng định dạng. Vui lòng kiểm tra lại.",
            _ => "{0} không hợp lệ. Vui lòng kiểm tra lại."
        };
    }

    // Validator.TryValidateObject (dung o cac service) doc thuoc tinh qua TypeDescriptor, la ban khac voi ban MVC da dich:
    // dich luon cac ban nay mot lan luc khoi dong de moi thong bao kiem tra deu la tieng Viet.
    public static void LocalizeValidators(System.Reflection.Assembly assembly)
    {
        foreach (var type in assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition && t.Namespace?.StartsWith("HoTroDuLich.Web") == true))
        {
            try
            {
                foreach (var a in System.ComponentModel.TypeDescriptor.GetAttributes(type).OfType<ValidationAttribute>()) Localize(a);
                foreach (System.ComponentModel.PropertyDescriptor p in System.ComponentModel.TypeDescriptor.GetProperties(type))
                    foreach (var a in p.Attributes.OfType<ValidationAttribute>()) Localize(a);
            }
            catch { }
        }
    }
}
