using Nebula.Domain.Common;

namespace Nebula.Domain.Groups;

public sealed class GroupMembership : Entity
{
    private GroupMembership()
    {
    }

    private GroupMembership(Guid studyGroupId, Guid accountId)
    {
        StudyGroupId = studyGroupId;
        AccountId = accountId;
    }

    public Guid StudyGroupId { get; private set; }

    public Guid AccountId { get; private set; }

    public static GroupMembership Create(Guid studyGroupId, Guid accountId) =>
        new(Guard.NotEmpty(studyGroupId, "studyGroupId"), Guard.NotEmpty(accountId, "accountId"));
}
