namespace SharedKernel.Authentication
{
    public interface IJwtService
    {
        string GenerateToken(JwtUser user);
    }
}
