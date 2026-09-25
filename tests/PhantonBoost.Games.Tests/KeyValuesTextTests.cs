using PhantonBoost.Games;
using Xunit;

namespace PhantonBoost.Games.Tests;

/// <summary>
/// Testes da edicao de arquivos KeyValues. Esse codigo escreve dentro do localconfig.vdf,
/// que guarda a configuracao inteira da Steam do usuario: errar aqui nao e perder uma
/// otimizacao, e corromper a conta Steam de quem comprou o painel.
/// </summary>
public sealed class KeyValuesTextTests
{
    /// <summary>
    /// Recorte fiel de um localconfig.vdf real, com as duas armadilhas que ele tem:
    /// um "730" fora da secao de apps que e valor e nao bloco, e um LaunchOptions
    /// pertencente a outro jogo.
    /// </summary>
    private const string LocalConfig =
        """
        "UserLocalConfigStore"
        {
        	"Software"
        	{
        		"Valve"
        		{
        			"Steam"
        			{
        				"apps"
        				{
        					"730"
        					{
        						"LastPlayed"		"1790192531"
        						"LaunchOptions"		"-w 1280"
        					}
        					"920490"
        					{
        						"LaunchOptions"		"-dx11"
        					}
        				}
        			}
        		}
        	}
        	"depots"
        	{
        		"730"		"4a00000004000000334e966f"
        	}
        }
        """;

    [Fact]
    public void Encontra_o_bloco_do_jogo_certo_dentro_de_apps()
    {
        var block = KeyValuesText.FindBlock(LocalConfig, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", "730");

        Assert.NotNull(block);
        Assert.Equal("-w 1280", KeyValuesText.ReadValue(LocalConfig, "LaunchOptions", block));
    }

    [Fact]
    public void Nao_confunde_chave_de_valor_com_chave_de_bloco()
    {
        // Em depots existe "730" como valor. Procurar o bloco 730 ali dentro nao pode
        // devolver um bloco qualquer que venha depois no arquivo.
        var block = KeyValuesText.FindBlock(LocalConfig, "UserLocalConfigStore", "depots", "730");

        Assert.Null(block);
    }

    [Fact]
    public void Le_a_opcao_do_jogo_certo_e_nao_a_do_vizinho()
    {
        var outro = KeyValuesText.FindBlock(LocalConfig, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", "920490");

        Assert.Equal("-dx11", KeyValuesText.ReadValue(LocalConfig, "LaunchOptions", outro));
    }

    [Fact]
    public void Trocar_valor_mexe_so_naquele_valor()
    {
        var text = LocalConfig;
        var block = KeyValuesText.FindBlock(text, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", "730");

        Assert.True(KeyValuesText.TryReplaceValue(ref text, "LaunchOptions", "-w 1280 -novid", block));

        // O jogo vizinho nao pode ter sido tocado.
        Assert.Contains("\"920490\"", text);
        Assert.Contains("\"-dx11\"", text);
        Assert.Contains("\"-w 1280 -novid\"", text);

        // E o resto do arquivo precisa continuar identico, linha por linha.
        Assert.Equal(
            LocalConfig.Replace("\"-w 1280\"", "\"-w 1280 -novid\""),
            text);
    }

    [Fact]
    public void Chave_inexistente_nao_e_inventada()
    {
        var text = LocalConfig;

        Assert.False(KeyValuesText.TryReplaceValue(ref text, "ChaveQueNaoExiste", "1"));
        Assert.Equal(LocalConfig, text);
    }

    [Fact]
    public void Insere_opcao_em_jogo_que_nunca_teve_nenhuma()
    {
        const string semOpcoes =
            """
            "UserLocalConfigStore"
            {
            	"Software"
            	{
            		"Valve"
            		{
            			"Steam"
            			{
            				"apps"
            				{
            					"730"
            					{
            						"LastPlayed"		"1790192531"
            					}
            				}
            			}
            		}
            	}
            }
            """;

        var text = semOpcoes;
        var block = KeyValuesText.FindBlock(text, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", "730");

        Assert.NotNull(block);
        Assert.Null(KeyValuesText.ReadValue(text, "LaunchOptions", block));

        KeyValuesText.InsertIntoBlock(ref text, block.Value, "LaunchOptions", "-novid -nojoy");

        var recarregado = KeyValuesText.FindBlock(text, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", "730");
        Assert.Equal("-novid -nojoy", KeyValuesText.ReadValue(text, "LaunchOptions", recarregado));
        Assert.Contains("\"LastPlayed\"", text);
    }

    [Fact]
    public void Nao_casa_com_texto_que_esta_dentro_de_um_valor()
    {
        const string armadilha =
            """
            "config"
            {
            	"comentario"		"aqui tem a palavra setting.msaa_samples no meio do valor"
            	"setting.msaa_samples"		"4"
            }
            """;

        var text = armadilha;
        Assert.Equal("4", KeyValuesText.ReadValue(text, "setting.msaa_samples"));

        Assert.True(KeyValuesText.TryReplaceValue(ref text, "setting.msaa_samples", "0"));

        // O valor do comentario tem que ter sobrevivido inteiro.
        Assert.Contains("aqui tem a palavra setting.msaa_samples no meio do valor", text);
        Assert.Contains("\"setting.msaa_samples\"\t\t\"0\"", text);
    }

    [Fact]
    public void Preserva_aspas_escapadas_no_valor()
    {
        const string comEscape =
            """
            "config"
            {
            	"LaunchOptions"		"-console -name \"jogador\""
            }
            """;

        Assert.Equal("-console -name \"jogador\"", KeyValuesText.ReadValue(comEscape, "LaunchOptions"));

        var text = comEscape;
        Assert.True(KeyValuesText.TryReplaceValue(ref text, "LaunchOptions", "-console -name \"outro\""));
        Assert.Contains(@"\""outro\""", text);
    }
}
