namespace RentHome.Auth;

public sealed record CurrentUser(int UserId, string FullName, string Email, string? Phone, string Role, string? AvatarPath = null)
{
    public string RoleDisplayName => Role switch
    {
        "Tenant" => "Арендатор",
        "Landlord" => "Арендодатель",
        "Admin" => "Администратор",
        _ => "Гость"
    };

    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => "?",
                1 => parts[0][..1].ToUpperInvariant(),
                _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant()
            };
        }
    }
}
