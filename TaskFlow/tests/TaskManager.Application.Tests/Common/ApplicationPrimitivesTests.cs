using System;
using FluentAssertions;
using TaskManager.Application.Common;
using Xunit;

namespace TaskManager.Application.Tests.Common;

public class ApplicationPrimitivesTests
{
    [Fact]
    public void Ok_WhenCalledOnResult_ReturnsSuccessWithNullError()
    {
        var result = Result.Ok();

        result.IsSuccess.Should().BeTrue();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Fail_WhenCalledOnResult_ReturnsFailurePreservingError()
    {
        var error = AppError.Validation("Invalid payload.");

        var result = Result.Fail(error);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().BeSameAs(error);
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Invalid payload.");
    }

    [Fact]
    public void Ok_WithValueOnGenericResult_ReturnsSuccessWithValueAndNullError()
    {
        var value = 42;

        var result = Result<int>.Ok(value);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(value);
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Fail_OnGenericResult_ReturnsFailureWithDefaultValueAndGivenError()
    {
        var error = AppError.Conflict("Task already exists.");

        var result = Result<string>.Fail(error);

        result.IsSuccess.Should().BeFalse();
        result.Value.Should().BeNull();
        result.Error.Should().BeSameAs(error);
    }

    [Fact]
    public void NotFound_WhenCalledWithoutMessage_UsesDefaultTypeAndMessage()
    {
        var error = AppError.NotFound();

        error.Type.Should().Be(ErrorType.NotFound);
        error.Message.Should().Be("Resource not found.");
    }

    [Fact]
    public void NotFound_WithCustomMessage_UsesCustomMessage()
    {
        var error = AppError.NotFound("Task not found.");

        error.Type.Should().Be(ErrorType.NotFound);
        error.Message.Should().Be("Task not found.");
    }

    [Fact]
    public void Conflict_WithCustomMessage_UsesConflictTypeAndCustomMessage()
    {
        var error = AppError.Conflict("Duplicate task title.");

        error.Type.Should().Be(ErrorType.Conflict);
        error.Message.Should().Be("Duplicate task title.");
    }

    [Fact]
    public void Unauthorized_WhenCalledWithoutMessage_UsesDefaultTypeAndMessage()
    {
        var error = AppError.Unauthorized();

        error.Type.Should().Be(ErrorType.Unauthorized);
        error.Message.Should().Be("Invalid credentials.");
    }

    [Fact]
    public void Unauthorized_WithCustomMessage_UsesCustomMessage()
    {
        var error = AppError.Unauthorized("Token expired.");

        error.Type.Should().Be(ErrorType.Unauthorized);
        error.Message.Should().Be("Token expired.");
    }

    [Fact]
    public void Validation_WithCustomMessage_UsesValidationTypeAndCustomMessage()
    {
        var error = AppError.Validation("Title is required.");

        error.Type.Should().Be(ErrorType.Validation);
        error.Message.Should().Be("Title is required.");
    }

    [Fact]
    public void DomainRule_WithCustomMessage_UsesDomainRuleTypeAndCustomMessage()
    {
        var error = AppError.DomainRule("Cannot complete archived task.");

        error.Type.Should().Be(ErrorType.DomainRule);
        error.Message.Should().Be("Cannot complete archived task.");
    }

    [Fact]
    public void ErrorType_WhenEnumerated_ContainsExactlyExpectedValues()
    {
        var values = Enum.GetValues<ErrorType>();
        var expected = new[]
        {
            ErrorType.NotFound,
            ErrorType.Conflict,
            ErrorType.Unauthorized,
            ErrorType.Validation,
            ErrorType.DomainRule
        };

        values.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering());
    }

    [Fact]
    public void HasNextPage_WhenPageTimesSizeEqualsTotal_ReturnsFalse()
    {
        var result = new PagedResult<int>
        {
            Items = new[] { 1, 2, 3 },
            TotalCount = 6,
            Page = 2,
            PageSize = 3
        };

        result.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public void HasNextPage_WhenPageTimesSizeLessThanTotal_ReturnsTrue()
    {
        var result = new PagedResult<int>
        {
            Items = new[] { 1, 2, 3 },
            TotalCount = 7,
            Page = 2,
            PageSize = 3
        };

        result.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public void HasPreviousPage_OnFirstPage_ReturnsFalse()
    {
        var result = new PagedResult<int>
        {
            Items = Array.Empty<int>(),
            TotalCount = 0,
            Page = 1,
            PageSize = 10
        };

        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public void HasPreviousPage_WhenPageGreaterThanOne_ReturnsTrue()
    {
        var result = new PagedResult<int>
        {
            Items = Array.Empty<int>(),
            TotalCount = 0,
            Page = 2,
            PageSize = 10
        };

        result.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public void ConstructorAssignment_WhenValuesProvided_MapsAllProperties()
    {
        var items = new[] { "a", "b" };
        var result = new PagedResult<string>
        {
            Items = items,
            TotalCount = 25,
            Page = 3,
            PageSize = 10
        };

        result.Items.Should().Equal(items);
        result.TotalCount.Should().Be(25);
        result.Page.Should().Be(3);
        result.PageSize.Should().Be(10);
    }
}
