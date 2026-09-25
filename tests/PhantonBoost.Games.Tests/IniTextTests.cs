using PhantonBoost.Games;
using Xunit;

namespace PhantonBoost.Games.Tests;

/// <summary>
/// Testes da edicao do GameUserSettings.ini do Fortnite. O arquivo pertence ao jogador:
/// o painel troca valores de chaves que ja existem e nao mexe em mais nada.
/// </summary>
public sealed class IniTextTests
{
    private const string Settings =
        """
        [/Script/FortniteGame.FortGameUserSettings]
        FrameRateLimit=60.000000
        bUseVSync=True
        PreferredRHI=dx11

        [ScalabilityGroups]
        sg.ResolutionQuality=75.000000
        sg.ShadowQuality=2
        sg.PostProcessQuality=2

        [/Script/Engine.GameUserSettings]
        Version=5
        """;

    [Fact]
    public void Le_valor_de_qualquer_secao()
    {
        // A busca ignora a secao de proposito: o Unreal move as mesmas chaves entre
        // secoes de uma versao para outra.
        Assert.Equal("60.000000", IniText.ReadValue(Settings, "FrameRateLimit"));
        Assert.Equal("2", IniText.ReadValue(Settings, "sg.ShadowQuality"));
    }

    [Fact]
    public void Troca_valor_preservando_o_resto_do_arquivo()
    {
        var text = Settings;

        Assert.True(IniText.TryReplaceValue(ref text, "FrameRateLimit", "0.000000"));
        Assert.True(IniText.TryReplaceValue(ref text, "bUseVSync", "False"));

        Assert.Equal("0.000000", IniText.ReadValue(text, "FrameRateLimit"));
        Assert.Equal("False", IniText.ReadValue(text, "bUseVSync"));

        // Secoes, chaves nao tocadas e linhas em branco continuam no lugar.
        Assert.Contains("[ScalabilityGroups]", text);
        Assert.Contains("Version=5", text);
        Assert.Equal("dx11", IniText.ReadValue(text, "PreferredRHI"));
        Assert.Equal(Settings.Split('\n').Length, text.Split('\n').Length);
    }

    [Fact]
    public void Chave_ausente_nao_e_criada()
    {
        var text = Settings;

        // Chave que o jogo nao escreveu costuma ser chave que o jogo nao le: inventar
        // so suja o arquivo e cria suporte para explicar por que "nao funcionou".
        Assert.False(IniText.TryReplaceValue(ref text, "sg.FoliageQuality", "0"));
        Assert.Equal(Settings, text);
    }

    [Fact]
    public void Ignora_linha_comentada()
    {
        const string comComentario =
            """
            [ScalabilityGroups]
            ;sg.ShadowQuality=3
            sg.ShadowQuality=2
            """;

        Assert.Equal("2", IniText.ReadValue(comComentario, "sg.ShadowQuality"));

        var text = comComentario;
        IniText.TryReplaceValue(ref text, "sg.ShadowQuality", "0");

        Assert.Contains(";sg.ShadowQuality=3", text);
        Assert.Contains("sg.ShadowQuality=0", text);
    }

    [Fact]
    public void Nao_casa_chave_por_prefixo()
    {
        const string parecidas =
            """
            [ScalabilityGroups]
            sg.ShadowQuality=2
            sg.ShadowQualityExtra=3
            """;

        var text = parecidas;
        Assert.True(IniText.TryReplaceValue(ref text, "sg.ShadowQuality", "0"));

        Assert.Contains("sg.ShadowQuality=0", text);
        Assert.Contains("sg.ShadowQualityExtra=3", text);
    }
}
