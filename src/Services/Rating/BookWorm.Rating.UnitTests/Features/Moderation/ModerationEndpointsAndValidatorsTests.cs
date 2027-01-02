using BookWorm.Constants.Core;
using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;
using BookWorm.Rating.Features;
using BookWorm.Rating.Features.Moderation.Approve;
using BookWorm.Rating.Features.Moderation.List;
using BookWorm.Rating.Features.Moderation.Reject;
using BookWorm.SharedKernel.Results;
using FluentValidation.TestHelper;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Rating.UnitTests.Features.Moderation;

public sealed class ModerationEndpointsAndValidatorsTests
{
    private readonly ListModerationQueueValidator _listValidator = new();
    private readonly RejectFeedbackValidator _rejectValidator = new();
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public void GivenValidModerationQueueQuery_WhenValidating_ThenShouldNotHaveErrors()
    {
        var result = _listValidator.TestValidate(new ListModerationQueueQuery());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    [Arguments(0, 20)]
    [Arguments(-1, 20)]
    [Arguments(1, 0)]
    [Arguments(1, Pagination.DefaultQueryLimit + 1)]
    public void GivenInvalidPaging_WhenValidatingModerationQueueQuery_ThenShouldFail(
        int pageIndex,
        int pageSize
    )
    {
        var result = _listValidator.TestValidate(
            new ListModerationQueueQuery(ModerationStatus.Flagged, pageIndex, pageSize)
        );

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void GivenInvalidStatus_WhenValidatingModerationQueueQuery_ThenShouldFail()
    {
        var result = _listValidator.TestValidate(
            new ListModerationQueueQuery((ModerationStatus)99)
        );

        result.ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Test]
    public void GivenNullOrValidRejectReason_WhenValidating_ThenShouldNotHaveErrors()
    {
        var id = FeedbackId.From(Guid.CreateVersion7());

        _rejectValidator
            .TestValidate(new RejectFeedbackCommand(id))
            .ShouldNotHaveAnyValidationErrors();
        _rejectValidator
            .TestValidate(new RejectFeedbackCommand(id, Body: new("Confirmed spam")))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void GivenOverlyLongRejectReason_WhenValidating_ThenShouldFail()
    {
        var id = FeedbackId.From(Guid.CreateVersion7());
        var tooLong = new string('a', DataSchemaLength.Large + 1);

        var result = _rejectValidator.TestValidate(
            new RejectFeedbackCommand(id, Body: new(tooLong))
        );

        result.ShouldHaveValidationErrorFor("Body.Reason");
    }

    [Test]
    public async Task GivenApproveCommand_WhenHandlingEndpoint_ThenShouldSendAndReturnNoContent()
    {
        var command = new ApproveFeedbackCommand(FeedbackId.From(Guid.CreateVersion7()));
        var endpoint = new ApproveFeedbackEndpoint();

        var result = await endpoint.HandleAsync(command, _senderMock.Object);

        result.ShouldBeOfType<NoContent>();
        _senderMock.Verify(s => s.Send(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenRejectCommand_WhenHandlingEndpoint_ThenShouldSendAndReturnNoContent()
    {
        var command = new RejectFeedbackCommand(
            FeedbackId.From(Guid.CreateVersion7()),
            Body: new("Spam")
        );
        var endpoint = new RejectFeedbackEndpoint();

        var result = await endpoint.HandleAsync(command, _senderMock.Object);

        result.ShouldBeOfType<NoContent>();
        _senderMock.Verify(s => s.Send(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenListModerationQueueQuery_WhenHandlingEndpoint_ThenShouldSendAndReturnOk()
    {
        var query = new ListModerationQueueQuery(ModerationStatus.Flagged, 1, 10);
        var paged = new PagedResult<FeedbackDto>([], 1, 10, 0);
        _senderMock.Setup(s => s.Send(query, It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        var endpoint = new ListModerationQueueEndpoint();

        var result = await endpoint.HandleAsync(query, _senderMock.Object);

        result.ShouldBeOfType<Ok<PagedResult<FeedbackDto>>>();
        result.Value.ShouldBe(paged);
    }
}
