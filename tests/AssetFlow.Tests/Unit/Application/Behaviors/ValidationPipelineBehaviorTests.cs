using AssetFlow.Application;
using AssetFlow.Application.Behaviors;
using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Tests.Unit.Application.Behaviors;

/// <summary>
/// Tests for <see cref="ValidationPipelineBehavior{TRequest, TResponse}"/>
/// and the <see cref="ApplicationServiceExtensions.AddApplicationServices"/> DI wiring.
/// </summary>
public class ValidationPipelineBehaviorTests
{
    // Lightweight request type used only by these tests.
    public record SampleRequest(string Name) : IRequest<string>;

    [Fact]
    public async Task Handle_WithNoValidators_ShouldInvokeNextAndReturn()
    {
        // No IValidator<SampleRequest> is registered.
        var behavior = new ValidationPipelineBehavior<SampleRequest, string>(
            Array.Empty<IValidator<SampleRequest>>());

        RequestHandlerDelegate<string> next = _ => Task.FromResult("ok");
        var result = await behavior.Handle(new SampleRequest("anything"), next, default);

        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_WhenValidatorFails_ShouldThrowValidationExceptionAndNotInvokeNext()
    {
        var validators = new IValidator<SampleRequest>[] { new NameRequiredValidator() };
        var behavior = new ValidationPipelineBehavior<SampleRequest, string>(validators);

        var nextCalled = false;
        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("ok");
        };

        var act = async () => await behavior.Handle(new SampleRequest(""), next, default);

        await act.Should().ThrowAsync<ValidationException>();
        nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenAllValidatorsPass_ShouldInvokeNext()
    {
        var validators = new IValidator<SampleRequest>[] { new NameRequiredValidator() };
        var behavior = new ValidationPipelineBehavior<SampleRequest, string>(validators);

        RequestHandlerDelegate<string> next = _ => Task.FromResult("ok");
        var result = await behavior.Handle(new SampleRequest("valid"), next, default);

        result.Should().Be("ok");
    }

    [Fact]
    public void ApplicationServiceExtensions_ShouldRegisterMediatorAndAllValidators()
    {
        // Smoke test: building the service collection must not throw,
        // and the wiring must produce a working IMediator + at least one validator
        // for the CreateAssetCommand.
        var services = new ServiceCollection();
        services.AddLogging(); // MediatR 14.x requires ILoggerFactory
        services.AddApplicationServices();

        using var sp = services.BuildServiceProvider();
        var mediator = sp.GetService<IMediator>();
        var createAssetValidators = sp.GetServices<IValidator<CreateAssetCommand>>().ToList();

        mediator.Should().NotBeNull();
        createAssetValidators.Should().NotBeEmpty();
    }

    // Test-only validator: requires SampleRequest.Name to be non-empty.
    private class NameRequiredValidator : AbstractValidator<SampleRequest>
    {
        public NameRequiredValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
        }
    }
}