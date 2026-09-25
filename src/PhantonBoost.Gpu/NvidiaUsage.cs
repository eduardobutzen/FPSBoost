using PhantonBoost.Core.Infrastructure;
using NvAPIWrapper.GPU;

namespace PhantonBoost.Gpu;

/// <summary>
/// Uso da placa de video pela API oficial da NVIDIA, a mesma que o Painel de Controle usa.
/// <para>
/// Fica aqui, e nao na camada de hardware, porque ler uso de GPU depende do fabricante.
/// Quem monta o monitor de uso passa esta funcao adiante; em maquina sem NVIDIA ela
/// devolve nulo e o grafico avisa que aquela aba nao esta disponivel.
/// </para>
/// </summary>
public static class NvidiaUsage
{
    private static bool _indisponivel;
    private static PhysicalGPU? _gpu;

    public static double? Read()
    {
        if (_indisponivel)
        {
            return null;
        }

        try
        {
            // A GPU fica em cache: enumerar a cada leitura custa dez vezes mais
            // (2,8 ms contra 0,3 ms, medido nesta maquina) e o resultado e o mesmo.
            _gpu ??= PhysicalGPU.GetPhysicalGPUs().FirstOrDefault();

            if (_gpu is null)
            {
                _indisponivel = true;
                return null;
            }

            return _gpu.UsageInformation.GPU.Percentage;
        }
        catch (Exception ex)
        {
            // Uma falha basta para desistir: insistir a cada segundo encheria o registro
            // e gastaria tempo numa maquina que simplesmente nao tem placa NVIDIA.
            _indisponivel = true;
            AppLog.Debug($"Uso da GPU indisponivel: {ex.Message}");

            return null;
        }
    }
}
