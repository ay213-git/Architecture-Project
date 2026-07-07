using System.Security.Claims;

public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        return int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    }

    public static bool IsAdmin(this ClaimsPrincipal user)
    {
        return user.IsInRole("manager");
    }
}
