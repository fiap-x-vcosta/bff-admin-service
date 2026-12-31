using Application.Options;

namespace UnitTests.Options;

public sealed class OptionsTests
{
    [Fact]
    public void Cors_Defaults_EmptyOrigins()
    {
        var options = new CorsOptions();
        Assert.Empty(options.AllowedOrigins);
        Assert.Equal("Cors", CorsOptions.SectionName);
    }

    [Fact]
    public void Downstream_Defaults_AreSensible()
    {
        var options = new DownstreamOptions();
        Assert.Equal(string.Empty, options.Autenticacao.BaseUrl);
        Assert.Equal(5, options.Autenticacao.TimeoutSeconds);
        Assert.Equal(5, options.Assinatura.TimeoutSeconds);
        Assert.Equal(5, options.Upload.TimeoutSeconds);
        Assert.Equal("Downstream", DownstreamOptions.SectionName);
    }

    [Fact]
    public void ProxyResult_SuccessRange()
    {
        Assert.True(new Application.Models.ProxyResult(200, null, []).IsSuccessStatusCode);
        Assert.False(new Application.Models.ProxyResult(199, null, []).IsSuccessStatusCode);
        Assert.False(new Application.Models.ProxyResult(300, null, []).IsSuccessStatusCode);
    }
}
