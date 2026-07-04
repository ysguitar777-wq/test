using DataInsight.Data;

namespace DataInsight.Data.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void 正しいパスワードは検証に成功する()
    {
        var (hash, salt) = PasswordHasher.Hash("secret123");
        Assert.True(PasswordHasher.Verify("secret123", hash, salt));
    }

    [Fact]
    public void 間違ったパスワードは検証に失敗する()
    {
        var (hash, salt) = PasswordHasher.Hash("secret123");
        Assert.False(PasswordHasher.Verify("secret124", hash, salt));
    }

    [Fact]
    public void 同じパスワードでもソルトが異なればハッシュも異なる()
    {
        var (hash1, salt1) = PasswordHasher.Hash("secret123");
        var (hash2, salt2) = PasswordHasher.Hash("secret123");
        Assert.NotEqual(salt1, salt2);
        Assert.NotEqual(hash1, hash2);
    }
}
