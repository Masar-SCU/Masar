using System.Text.Json;
using FluentValidation;
using MediatR;
using Masar.Application.Common.Exceptions;
using ValidationException = Masar.Application.Common.Exceptions.ValidationException;

namespace Masar.Application.Common.Behaviors;

/// <summary>
/// Runs every registered FluentValidation validator for a request before its
/// handler executes. A failure short-circuits the pipeline and throws the
/// Application-level ValidationException, which the Api's exception
/// middleware turns into a 400 VALIDATION_FAILED envelope. Handlers never
/// validate their own input.
/// </summary>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    // Not IRequest<TResponse>: commands that return nothing implement plain
    // IRequest, and the container silently skips a behavior they do not satisfy.
    where TRequest : IBaseRequest
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);

        var failures = (await Task.WhenAll(
                _validators.Select(v => v.ValidateAsync(context, cancellationToken))))
            .SelectMany(result => result.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count > 0)
        {
            var details = failures
                .Select(f => new ErrorDetail(ToFieldPath(f.PropertyName), f.ErrorMessage))
                .ToList();

            throw new ValidationException(details);
        }

        return await next();
    }

    // "Claims[0].SkillId" -> "claims[0].skillId": every segment of a nested
    // path is camelCased, matching the JSON the client sent.
    private static string ToFieldPath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
