using Microsoft.EntityFrameworkCore;

namespace DataInsight.Data;

public sealed class AuthException : Exception
{
    public AuthException(string message) : base(message)
    {
    }
}

/// <summary>
/// ローカルアカウントの認証サービス。
/// 将来クラウド認証（OIDC 等）に差し替えられるよう、UI からはこのクラスのみを参照する。
/// </summary>
public class AuthService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public AuthService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<UserEntity> RegisterAsync(string userName, string password)
    {
        userName = userName.Trim();
        if (userName.Length < 2)
        {
            throw new AuthException("ユーザー名は2文字以上で入力してください。");
        }

        if (password.Length < 6)
        {
            throw new AuthException("パスワードは6文字以上で入力してください。");
        }

        await using var db = await _contextFactory.CreateDbContextAsync();
        if (await db.Users.AnyAsync(u => u.UserName == userName))
        {
            throw new AuthException($"ユーザー名「{userName}」は既に使われています。");
        }

        var (hash, salt) = PasswordHasher.Hash(password);
        var user = new UserEntity { UserName = userName, PasswordHash = hash, PasswordSalt = salt };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<UserEntity> LoginAsync(string userName, string password)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserName == userName.Trim());
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
        {
            throw new AuthException("ユーザー名またはパスワードが正しくありません。");
        }

        return user;
    }

    public async Task<bool> HasAnyUserAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Users.AnyAsync();
    }
}
