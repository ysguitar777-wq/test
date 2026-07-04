using DataInsight.Data;

namespace DataInsight.Data.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _auth = new AuthService(_db.ContextFactory);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task 登録してログインできる()
    {
        await _auth.RegisterAsync("taro", "password1");
        var user = await _auth.LoginAsync("taro", "password1");
        Assert.Equal("taro", user.UserName);
    }

    [Fact]
    public async Task 重複ユーザー名は登録できない()
    {
        await _auth.RegisterAsync("taro", "password1");
        await Assert.ThrowsAsync<AuthException>(() => _auth.RegisterAsync("taro", "password2"));
    }

    [Fact]
    public async Task 間違ったパスワードではログインできない()
    {
        await _auth.RegisterAsync("taro", "password1");
        await Assert.ThrowsAsync<AuthException>(() => _auth.LoginAsync("taro", "wrong"));
    }

    [Fact]
    public async Task 存在しないユーザーはログインできない()
    {
        await Assert.ThrowsAsync<AuthException>(() => _auth.LoginAsync("nobody", "password1"));
    }

    [Fact]
    public async Task 短すぎるパスワードは登録できない()
    {
        await Assert.ThrowsAsync<AuthException>(() => _auth.RegisterAsync("taro", "abc"));
    }

    [Fact]
    public async Task ユーザー有無を確認できる()
    {
        Assert.False(await _auth.HasAnyUserAsync());
        await _auth.RegisterAsync("taro", "password1");
        Assert.True(await _auth.HasAnyUserAsync());
    }
}
