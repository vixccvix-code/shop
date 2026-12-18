namespace Shop.Application.Common.Interfaces;

/// <summary>06 §3 names ICurrentUser: the use cases need who is acting, without knowing about HTTP.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
