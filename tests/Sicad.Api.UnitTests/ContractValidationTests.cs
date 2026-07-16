using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json.Serialization;
using Sicad.Api.Contracts;
using Sicad.Api.Controllers;

namespace Sicad.Api.UnitTests;

public sealed class ContractValidationTests
{
    [Fact]
    public void CrearUsuarioRequest_RejectsWeakPasswordAndInvalidEmail()
    {
        var request = new CrearUsuarioRequest("adm", "not-an-email", "short", "Administrador", null);
        var errors = Validate(request);

        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Email)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Password)));
    }

    [Fact]
    public void CambiarClaveRequest_RejectsOversizedCurrentPassword()
    {
        var request = new CambiarClaveRequest(new string('x', 129), "Nueva-Segura-2026!");
        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.PasswordActual)));
    }

    [Fact]
    public void GuardarDocenteRequest_RejectsNonNumericDni()
    {
        var request = new GuardarDocenteRequest(
            "12AB5678", "D001", "Ada", "Lovelace", "ada@example.edu", null,
            "Contratada", null, true);

        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Dni)));
    }

    [Fact]
    public void PaginationQuery_RejectsUnboundedPageAndPageSize()
    {
        var request = new PaginationQuery { Page = 100001, PageSize = 101 };
        var errors = Validate(request);
        Assert.Equal(2, errors.Count);
    }

    [Theory]
    [InlineData(typeof(GuardarDocenteRequest))]
    [InlineData(typeof(GuardarCursoRequest))]
    [InlineData(typeof(GuardarAulaRequest))]
    [InlineData(typeof(GuardarGrupoRequest))]
    [InlineData(typeof(GuardarHorarioRequest))]
    public void SaveContracts_RequireExplicitState(Type contractType)
    {
        var activeProperty = contractType.GetProperty("Activo");

        Assert.NotNull(activeProperty);
        Assert.NotNull(activeProperty.GetCustomAttribute<JsonRequiredAttribute>());
    }

    [Theory]
    [InlineData("Teoría", "Teoria")]
    [InlineData("Práctica", "Practica")]
    [InlineData("Laboratorio", "Laboratorio")]
    public void ScheduleType_IsStoredInCanonicalForm(string input, string expected)
    {
        Assert.Equal(expected, SeccionesController.NormalizeType(input));
    }

    [Theory]
    [InlineData("Crítica", "Critica")]
    [InlineData("Advertencia", "Advertencia")]
    public void AlertLevel_IsStoredInCanonicalForm(string input, string expected)
    {
        Assert.Equal(expected, AlertasController.NormalizeLevel(input));
    }

    private static List<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, true);

        // ASP.NET Core record DTOs keep their validation metadata on primary-constructor
        // parameters. Validator.TryValidateObject only inspects properties, so mirror the
        // MVC record-validation behavior here instead of producing false-positive tests.
        var type = instance.GetType();
        var constructor = type.GetConstructors()
            .OrderByDescending(candidate => candidate.GetParameters().Length)
            .FirstOrDefault();
        if (constructor is null) return results;

        foreach (var parameter in constructor.GetParameters())
        {
            var property = type.GetProperty(
                parameter.Name ?? string.Empty,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            var memberName = property?.Name ?? parameter.Name ?? string.Empty;
            var value = property?.GetValue(instance);
            var context = new ValidationContext(instance) { MemberName = memberName };

            foreach (var attribute in parameter.GetCustomAttributes<ValidationAttribute>())
            {
                var result = attribute.GetValidationResult(value, context);
                if (result != ValidationResult.Success)
                {
                    results.Add(new ValidationResult(result?.ErrorMessage, [memberName]));
                }
            }
        }

        return results;
    }
}
