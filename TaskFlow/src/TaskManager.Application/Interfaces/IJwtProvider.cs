namespace TaskManager.Application.Interfaces;

public interface IJwtProvider
{
    string CreateToken(Guid userId, string email, string name);
}
