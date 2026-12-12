namespace Social_Media.Services
{
    public interface ITokenService
    {
        string CreateToken(ApplicationUser user);
    }
}