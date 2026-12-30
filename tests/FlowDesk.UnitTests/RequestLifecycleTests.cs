using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;

namespace FlowDesk.UnitTests;

public class RequestLifecycleTests
{
    // The lifecycle in docs/SRS.md. Any pair that is not listed must be refused.
    private static readonly Dictionary<string, RequestStatus[]> Allowed = new()
    {
        ["edit"] = [RequestStatus.Draft],
        ["submit"] = [RequestStatus.Draft],
        ["approve"] = [RequestStatus.Submitted, RequestStatus.InReview],
        ["reject"] = [RequestStatus.Submitted, RequestStatus.InReview],
        ["cancel"] = [RequestStatus.Draft, RequestStatus.Submitted],
        ["assign"] = [RequestStatus.Approved, RequestStatus.InProgress],
        ["start"] = [RequestStatus.Approved],
        ["complete"] = [RequestStatus.InProgress],
    };

    public static TheoryData<string, RequestStatus> EveryActionInEveryStatus()
    {
        var data = new TheoryData<string, RequestStatus>();
        foreach (var action in Allowed.Keys)
        {
            foreach (var status in Enum.GetValues<RequestStatus>())
            {
                data.Add(action, status);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryActionInEveryStatus))]
    public void Only_the_documented_transitions_are_possible(string action, RequestStatus status)
    {
        var request = Build.InStatus(status);
        Assert.Equal(status, request.Status);
        var historyBefore = request.Activities.Count;
        var approver = status == RequestStatus.InReview ? Build.Finance : Build.Manager;

        // Starting or completing needs an assignee, which only exists after approval.
        Action act = action switch
        {
            "edit" => () => request.Edit(Build.RequesterId, Priority.High, Build.Answers(new { reason = "Changed" })),
            "submit" => () => request.Submit(Build.RequesterId, Build.AllRoles, Build.Start),
            "approve" => () => request.Approve(approver, null, Build.Start),
            "reject" => () => request.Reject(approver, "Reason", Build.Start),
            "cancel" => () => request.Cancel(Build.RequesterId, Build.Start),
            "assign" => () => request.Assign(Build.Admin, Guid.NewGuid(), Build.Start),
            "start" => () => request.Start(Build.Agent, Build.Start),
            _ => () => request.Complete(Build.Agent, Build.Start),
        };

        if (Allowed[action].Contains(status))
        {
            act();
            return;
        }

        var refusal = Assert.ThrowsAny<DomainException>(act);
        Assert.True(refusal is ConflictException { Code: "invalid-transition" } || request.AssigneeId is null, refusal.Message);
        Assert.Equal(status, request.Status);
        Assert.Equal(historyBefore, request.Activities.Count);
    }

    [Theory]
    [MemberData(nameof(EveryStatus))]
    public void Offered_actions_are_exactly_the_ones_that_work(RequestStatus status)
    {
        var requester = new Actor(Build.RequesterId, IsAdmin: true, IsAgent: true, IsApprover: true, Build.AllRoles);
        foreach (var actor in new[] { requester, Build.Manager, Build.Finance, Build.Admin, Build.Agent, Build.Approver() })
        {
            var offered = Build.InStatus(status).ActionsFor(actor);
            var working = Enum.GetValues<RequestAction>().Where(action => Works(Build.InStatus(status), actor, action));
            Assert.Equal(working, offered.Order());
        }
    }

    public static TheoryData<RequestStatus> EveryStatus() => [.. Enum.GetValues<RequestStatus>()];

    private static bool Works(Request request, Actor actor, RequestAction action)
    {
        try
        {
            switch (action)
            {
                case RequestAction.Edit: request.Edit(actor.Id, Priority.Low, request.Payload); break;
                case RequestAction.Submit: request.Submit(actor.Id, Build.AllRoles, Build.Start); break;
                case RequestAction.Cancel: request.Cancel(actor.Id, Build.Start); break;
                case RequestAction.Approve: request.Approve(actor, null, Build.Start); break;
                case RequestAction.Reject: request.Reject(actor, "Reason", Build.Start); break;
                case RequestAction.Assign: request.Assign(actor, Guid.NewGuid(), Build.Start); break;
                case RequestAction.Start: request.Start(actor, Build.Start); break;
                case RequestAction.Complete: request.Complete(actor, Build.Start); break;
            }

            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    [Fact]
    public void Steps_are_approved_in_order_and_every_move_is_recorded()
    {
        var request = Build.Draft(Build.Type(ApproverRole.Manager, ApproverRole.Finance));
        request.Submit(Build.RequesterId, Build.AllRoles, Build.Start);

        Assert.Throws<ForbiddenException>(() => request.Approve(Build.Finance, null, Build.Start));
        request.Approve(Build.Manager, null, Build.Start);
        Assert.Equal(RequestStatus.InReview, request.Status);
        Assert.Throws<ForbiddenException>(() => request.Approve(Build.Manager, null, Build.Start));
        request.Approve(Build.Finance, "Within budget", Build.Start);

        Assert.Equal(RequestStatus.Approved, request.Status);
        Assert.Null(request.CurrentStepSequence);
        Assert.Equal(
            [
                (null, RequestStatus.Draft),
                (RequestStatus.Draft, RequestStatus.Submitted),
                (RequestStatus.Submitted, RequestStatus.InReview),
                (RequestStatus.InReview, RequestStatus.InReview),
                (RequestStatus.InReview, RequestStatus.Approved),
            ],
            request.Activities.Select(a => (a.FromStatus, a.ToStatus!.Value)));
        Assert.Equal([1, 2, 3, 4, 5], request.Activities.Select(a => a.Sequence));
    }

    [Fact]
    public void Nobody_can_decide_their_own_request()
    {
        var request = Build.InStatus(RequestStatus.Submitted);
        var requesterWithEveryRole = new Actor(Build.RequesterId, IsAdmin: true, IsAgent: true, IsApprover: true, Build.AllRoles);

        Assert.Throws<ForbiddenException>(() => request.Approve(requesterWithEveryRole, null, Build.Start));
        Assert.Throws<ForbiddenException>(() => request.Reject(requesterWithEveryRole, "Reason", Build.Start));
        Assert.Empty(request.Approvals);
    }

    [Fact]
    public void An_admin_without_the_approver_role_cannot_approve()
    {
        Assert.Throws<ForbiddenException>(() => Build.InStatus(RequestStatus.Submitted).Approve(Build.Admin, null, Build.Start));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejection_needs_a_reason(string? reason)
    {
        var request = Build.InStatus(RequestStatus.Submitted);

        var refusal = Assert.Throws<InvalidInputException>(() => request.Reject(Build.Manager, reason, Build.Start));

        Assert.Contains("comment", refusal.Errors.Keys);
        Assert.Equal(RequestStatus.Submitted, request.Status);
    }

    [Fact]
    public void Submission_is_refused_when_a_step_has_no_other_approver()
    {
        var request = Build.Draft(Build.Type(ApproverRole.Manager, ApproverRole.Finance));

        var refusal = Assert.Throws<ConflictException>(() =>
            request.Submit(Build.RequesterId, new HashSet<ApproverRole> { ApproverRole.Manager }, Build.Start));

        Assert.Equal("no-eligible-approver", refusal.Code);
        Assert.Equal(RequestStatus.Draft, request.Status);
    }

    [Fact]
    public void A_submitted_request_keeps_its_version_and_a_draft_moves_to_the_new_one()
    {
        var type = Build.Type(ApproverRole.Manager);
        var submitted = Build.Draft(type);
        submitted.Submit(Build.RequesterId, Build.AllRoles, Build.Start);
        var draft = Build.Draft(type);

        type.Publish(Build.Definition(ApproverRole.Finance), Build.Start);
        draft.Submit(Build.RequesterId, Build.AllRoles, Build.Start);

        Assert.Equal((1, ApproverRole.Manager), (submitted.Version.Version, submitted.CurrentStep!.ApproverRole));
        Assert.Equal((2, ApproverRole.Finance), (draft.Version.Version, draft.CurrentStep!.ApproverRole));
    }

    [Fact]
    public void An_inactive_type_accepts_no_new_requests_or_submissions()
    {
        var type = Build.Type(ApproverRole.Manager);
        var draft = Build.Draft(type);
        type.SetActive(false);

        Assert.Equal("type-inactive", Assert.Throws<ConflictException>(() => Build.Draft(type)).Code);
        Assert.Equal("type-inactive", Assert.Throws<ConflictException>(() =>
            draft.Submit(Build.RequesterId, Build.AllRoles, Build.Start)).Code);
    }

    [Fact]
    public void Only_the_requester_assigned_agent_or_admin_can_use_their_actions()
    {
        var stranger = new Actor(Guid.NewGuid(), IsAdmin: false, IsAgent: true, IsApprover: true, Build.AllRoles);

        Assert.Throws<ForbiddenException>(() => Build.InStatus(RequestStatus.Draft).Submit(stranger.Id, Build.AllRoles, Build.Start));
        Assert.Throws<ForbiddenException>(() => Build.InStatus(RequestStatus.Submitted).Cancel(stranger.Id, Build.Start));
        Assert.Throws<ForbiddenException>(() => Build.InStatus(RequestStatus.Approved).Assign(stranger, stranger.Id, Build.Start));
        Assert.Throws<ForbiddenException>(() => Build.InStatus(RequestStatus.Approved).Start(stranger, Build.Start));
        Assert.Throws<ForbiddenException>(() => Build.InStatus(RequestStatus.InProgress).Complete(stranger, Build.Start));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void A_request_is_overdue_only_after_its_due_time(long ticksFromDue, bool overdue)
    {
        var request = Build.InStatus(RequestStatus.Submitted);

        Assert.Equal(Build.Start.AddHours(24), request.DueAt);
        Assert.Equal(overdue, request.IsOverdue(request.DueAt!.Value.AddTicks(ticksFromDue)));
    }

    [Theory]
    [InlineData(RequestStatus.Draft, false)]
    [InlineData(RequestStatus.InReview, true)]
    [InlineData(RequestStatus.Approved, true)]
    [InlineData(RequestStatus.InProgress, true)]
    [InlineData(RequestStatus.Completed, false)]
    [InlineData(RequestStatus.Rejected, false)]
    [InlineData(RequestStatus.Cancelled, false)]
    public void Only_open_requests_can_be_overdue(RequestStatus status, bool overdue)
    {
        Assert.Equal(overdue, Build.InStatus(status).IsOverdue(Build.Start.AddYears(1)));
    }
}
