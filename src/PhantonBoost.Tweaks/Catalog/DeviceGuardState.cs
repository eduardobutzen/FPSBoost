using System.Management;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// Le do Windows se a Integridade de Memoria esta de fato rodando agora.
/// O registro sozinho nao responde isso: a chave pode estar ausente com o recurso ligado
/// por politica, e depois de desligar a chave o recurso continua ativo ate o reinicio.
/// Como este e o item de maior impacto do catalogo, vale consultar a fonte certa.
/// </summary>
internal static class DeviceGuardState
{
    /// <summary>Codigo de HVCI na lista SecurityServicesRunning do Win32_DeviceGuard.</summary>
    private const uint HypervisorEnforcedCodeIntegrity = 2;

    /// <summary>
    /// <c>true</c> se a Integridade de Memoria esta rodando, <c>false</c> se nao esta,
    /// <c>null</c> se o Windows nao soube responder.
    /// </summary>
    public static bool? IsMemoryIntegrityRunning()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                new ManagementScope(@"\\.\root\Microsoft\Windows\DeviceGuard"),
                new ObjectQuery("SELECT SecurityServicesRunning FROM Win32_DeviceGuard"));

            foreach (var item in searcher.Get().Cast<ManagementObject>())
            {
                using (item)
                {
                    if (item["SecurityServicesRunning"] is not uint[] running)
                    {
                        continue;
                    }

                    return running.Contains(HypervisorEnforcedCodeIntegrity);
                }
            }

            // Edicoes sem Device Guard nao expoem a classe: nao ha HVCI para rodar.
            return false;
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Win32_DeviceGuard indisponivel: {ex.Message}");
            return null;
        }
    }
}
