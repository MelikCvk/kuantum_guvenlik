using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Guvenlik.Services;

/// <summary>
/// Kendi mesajı yazılmamış doğrulama kurallarına (uzunluk, aralık, zorunlu alan, e-posta) ve
/// form bağlama hatalarına Türkçe mesaj verir. Özel mesajı olan alanlara dokunmaz.
/// </summary>
public sealed class TurkceDogrulama : IValidationMetadataProvider
{
    public static void Ekle(MvcOptions o)
    {
        o.ModelMetadataDetailsProviders.Add(new TurkceDogrulama());
        var m = o.ModelBindingMessageProvider;
        m.SetValueMustNotBeNullAccessor(_ => "Bu alan boş olamaz.");
        m.SetMissingBindRequiredValueAccessor(_ => "Bu alan boş olamaz.");
        m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' {alan} için geçerli değil.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' geçerli değil.");
        m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
        m.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli değil.");
        m.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalı.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan bir sayı olmalı.");
    }

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var kural in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (kural.ErrorMessage is not null || kural.ErrorMessageResourceName is not null) continue;
            kural.ErrorMessage = kural switch
            {
                StringLengthAttribute u when u.MinimumLength > 0 => "{0} en az {2}, en fazla {1} karakter olmalı.",
                StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                MaxLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                MinLengthAttribute => "{0} en az {1} karakter olmalı.",
                RangeAttribute => "{0} {1} ile {2} arasında olmalı.",
                RequiredAttribute => "{0} boş olamaz.",
                EmailAddressAttribute => "{0} geçerli bir e-posta adresi değil.",
                UrlAttribute => "{0} geçerli bir adres (https://...) değil.",
                PhoneAttribute => "{0} geçerli bir telefon numarası değil.",
                CompareAttribute => "{0} ile {1} birbirini tutmuyor.",
                _ => null,
            };
        }
    }
}
