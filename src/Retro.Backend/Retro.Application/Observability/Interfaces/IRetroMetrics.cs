namespace Retro.Application.Observability.Interfaces;

public interface IRetroMetrics
{
    void AuthSignedIn(string provider, bool isNewUser);

    void WorkspaceCreated();

    void WorkspaceMemberAdded();

    void WorkspaceMemberRemoved();

    void WorkspacePlanChanged(string plan);

    void TeamCreated();

    void TeamUpdated();

    void TeamDeleted();

    void RetrospectiveCreated();

    void RetrospectiveStatusChanged(string status);

    void InvitationGenerated();

    void InvitationRevoked();

    void ParticipantJoined(bool isFacilitator, bool isAnonymous);

    void FeedbackCreated(bool isAnonymous);

    void FeedbackUpdated();

    void FeedbackDeleted();

    void FeedbackMoved();

    void FeedbackGrouped();

    void FeedbackGroupCreated();

    void FeedbackGroupUpdated();

    void FeedbackGroupDeleted();

    void ReactionAdded();

    void ReactionRemoved();

    void VoteAdded();

    void VoteRemoved();

    void ActionItemCreated();

    void ActionItemUpdated();

    void ActionItemDeleted();

    void SummaryGenerated();

    void ExportGenerated(string format);

    void HttpRequestCompleted(string method, string endpoint, int statusCode, double durationMilliseconds);

    void SignalRConnected();

    void SignalRDisconnected();
}
