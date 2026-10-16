namespace Taklifnoma.Application.Security;

public interface IIpHasher
{
    string Hash(string ip, Guid invitationId);
}
