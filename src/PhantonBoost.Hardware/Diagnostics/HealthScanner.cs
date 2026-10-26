namespace PhantonBoost.Hardware.Diagnostics;

/// <summary>
/// Traduz o retrato da maquina em achados acionaveis. Roda antes de qualquer otimizacao:
/// o diagnostico e o que o usuario ve primeiro, e e o que justifica o produto.
/// </summary>
public sealed class HealthScanner
{
    public IReadOnlyList<Finding> Scan(SystemProfile profile)
    {
        var findings = new List<Finding>();

        AddMemoryFindings(profile, findings);
        AddDisplayFindings(profile, findings);
        AddGpuFindings(profile, findings);
        AddStorageFindings(profile, findings);

        return findings
            .OrderByDescending(f => f.Severity)
            .ToList();
    }

    /// <summary>
    /// XMP/EXPO desligado e o maior ganho isolado que existe e nenhum software consegue
    /// ativar por conta propria - e uma configuracao de BIOS. Por isso vira um card que
    /// ensina, nao um botao que mente.
    /// </summary>
    private static void AddMemoryFindings(SystemProfile profile, List<Finding> findings)
    {
        var memory = profile.Memory;

        const string xmpAction =
            "Entre na BIOS (tecla Del ou F2 ao ligar o PC) e ative o perfil XMP, DOCP ou EXPO. "
            + "Em jogos limitados pelo processador, como CS2 e Fortnite, o ganho chega a 35%.";

        if (memory.XmpConfirmedDisabled)
        {
            findings.Add(new Finding(
                Id: "hw.xmp-disabled",
                Severity: FindingSeverity.Critical,
                Title: "Memoria RAM rodando abaixo da velocidade de fabrica",
                Detail: $"Seus pentes declaram suportar {memory.RatedSpeedMhz} MHz, mas estao rodando a "
                        + $"{memory.ConfiguredSpeedMhz} MHz. Isso significa que o perfil XMP/EXPO "
                        + "esta desativado na BIOS.",
                ActionHint: xmpAction,
                FixableInApp: false));
        }
        else if (memory.XmpProbablyDisabled)
        {
            findings.Add(new Finding(
                Id: "hw.xmp-probably-disabled",
                Severity: FindingSeverity.Critical,
                Title: $"Memoria {memory.TypeLabel} parada em {memory.ConfiguredSpeedMhz} MHz",
                Detail: $"Essa e a frequencia padrao de fabrica do {memory.TypeLabel}, a que o pente assume "
                        + "quando nenhum perfil de desempenho esta ativo. Pentes vendidos para jogo "
                        + "costumam ser bem mais rapidos que isso.",
                ActionHint: "Verifique na BIOS se o perfil XMP, DOCP ou EXPO esta ativado, e confira a "
                            + "velocidade impressa na etiqueta do seu pente. " + xmpAction,
                FixableInApp: false));
        }

        if (memory.TotalGb is > 0 and < 15.5)
        {
            findings.Add(new Finding(
                Id: "hw.low-ram",
                Severity: FindingSeverity.Warning,
                Title: $"Apenas {memory.TotalGb:0} GB de memoria RAM",
                Detail: "CS2, Fortnite e GTA V Enhanced trabalham folgados a partir de 16 GB. "
                        + "Abaixo disso o Windows recorre ao disco e aparecem travadas curtas.",
                ActionHint: "O painel libera o maximo de RAM possivel fechando processos em segundo plano, "
                            + "mas o ganho real vem de um upgrade para 16 GB.",
                FixableInApp: false));
        }

        if (memory.Modules.Count == 1 && memory.TotalGb >= 8)
        {
            findings.Add(new Finding(
                Id: "hw.single-channel",
                Severity: FindingSeverity.Warning,
                Title: "Memoria em canal unico (single channel)",
                Detail: "Apenas um pente de memoria instalado. Em dual channel a banda dobra.",
                ActionHint: "Instalar um segundo pente identico costuma render de 10% a 20% de FPS "
                            + "em jogos, especialmente com grafico integrado.",
                FixableInApp: false));
        }
    }

    private static void AddDisplayFindings(SystemProfile profile, List<Finding> findings)
    {
        foreach (var display in profile.Displays.Where(d => d.IsBelowMaxRefresh))
        {
            findings.Add(new Finding(
                Id: $"hw.refresh-below-max:{display.DeviceName}",
                Severity: FindingSeverity.Critical,
                Title: $"Monitor em {display.CurrentRefreshHz} Hz podendo rodar a {display.MaxRefreshHz} Hz",
                Detail: $"{display.FriendlyName} esta configurado em {display.Width}x{display.Height} "
                        + $"@ {display.CurrentRefreshHz} Hz, mas suporta {display.MaxRefreshHz} Hz nessa mesma resolucao.",
                ActionHint: "O painel corrige isso com um clique. E a diferenca mais perceptivel "
                            + "que existe em jogo competitivo.",
                FixableInApp: true));
        }
    }

    private static void AddGpuFindings(SystemProfile profile, List<Finding> findings)
    {
        var gpu = profile.PrimaryGpu;

        if (gpu is null)
        {
            return;
        }

        if (gpu.IsDriverStale && gpu.DriverDate is { } date)
        {
            var months = (int)((DateTime.Now - date).TotalDays / 30);

            findings.Add(new Finding(
                Id: "hw.driver-stale",
                Severity: FindingSeverity.Warning,
                Title: $"Driver de video com cerca de {months} meses",
                Detail: $"{gpu.Name} esta com o driver {gpu.DriverVersion}, de {date:dd/MM/yyyy}.",
                ActionHint: "Atualize pelo site da NVIDIA ou AMD. O painel nunca instala driver sozinho - "
                            + "instalacao de driver e coisa que voce precisa acompanhar.",
                FixableInApp: false));
        }

        if (gpu.Vendor == GpuVendor.Intel && profile.Gpus.Count == 1)
        {
            findings.Add(new Finding(
                Id: "hw.igpu-only",
                Severity: FindingSeverity.Info,
                Title: "Somente video integrado detectado",
                Detail: $"A unica GPU encontrada foi {gpu.Name}.",
                ActionHint: "Os presets de jogo vao priorizar Modo Desempenho e resolucao reduzida. "
                            + "De GTA V Enhanced nao espere muito nesse hardware.",
                FixableInApp: false));
        }
    }

    private static void AddStorageFindings(SystemProfile profile, List<Finding> findings)
    {
        var systemDrive = Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\');

        var systemDisk = profile.Disks.FirstOrDefault(d =>
            systemDrive is not null &&
            d.DriveLetters.Any(l => l.Equals(systemDrive, StringComparison.OrdinalIgnoreCase)));

        if (systemDisk is { Media: MediaKind.Hdd })
        {
            findings.Add(new Finding(
                Id: "hw.system-on-hdd",
                Severity: FindingSeverity.Critical,
                Title: "Windows instalado em disco mecanico (HD)",
                Detail: $"O sistema esta em {systemDisk.Model}, que e um HD comum, nao um SSD.",
                ActionHint: "Nenhuma otimizacao de software compensa isso. Migrar o Windows e os jogos "
                            + "para um SSD e o upgrade de maior impacto que existe hoje no seu PC.",
                FixableInApp: false));
        }

        AddFreeSpaceFinding(systemDisk, findings);
    }

    /// <summary>
    /// Disco do sistema quase cheio.
    /// <para>
    /// Faltava, e e um dos achados mais uteis que existem. Um SSD lotado nao fica so
    /// "sem espaco": ele fica <b>lento</b>. O cache rapido dele mora nas celulas vazias,
    /// e sem elas toda escrita passa a custar leitura-modificacao-escrita. Em jogo isso
    /// aparece como travada curta - exatamente o 1% low que o benchmark mede e que
    /// nenhuma otimizacao de registro conserta.
    /// </para>
    /// <para>
    /// Soma-se a isso o que o Windows deixa de fazer sem espaco: ponto de restauracao
    /// nao e criado, restauracao agendada falha no meio do boot, cache de shader do jogo
    /// nao persiste. Uma maquina com 1% livre tem um problema maior que qualquer tweak
    /// deste painel resolve, e o painel precisa dizer isso em vez de otimizar por cima.
    /// </para>
    /// </summary>
    private static void AddFreeSpaceFinding(DiskInfo? systemDisk, List<Finding> findings)
    {
        if (systemDisk?.FreeFraction is not { } fracao || systemDisk.FreeBytes <= 0)
        {
            return;
        }

        // Dois gatilhos, porque nenhum sozinho serve: 10% de um disco de 2 TB ainda sao
        // 200 GB, e 25 GB livres num disco de 240 GB ja apertam o cache do SSD.
        var critico = fracao < 0.05 || systemDisk.FreeGb < 15;
        var atencao = fracao < 0.12 || systemDisk.FreeGb < 30;

        if (!critico && !atencao)
        {
            return;
        }

        var quanto = $"{systemDisk.FreeGb:0.#} GB livres de {systemDisk.SizeGb:0} GB ({fracao:P0})";

        findings.Add(new Finding(
            Id: "hw.disk-almost-full",
            Severity: critico ? FindingSeverity.Critical : FindingSeverity.Warning,
            Title: $"Disco do Windows quase cheio: {quanto}",
            Detail: systemDisk.Media == MediaKind.Ssd
                ? "SSD cheio perde velocidade de escrita, porque o cache rapido dele depende de "
                  + "celulas vazias. O efeito em jogo e travada curta, nao FPS medio menor - e e o "
                  + "tipo de travada que nenhuma otimizacao de sistema resolve."
                : "Com o disco quase cheio o Windows nao consegue trabalhar direito: arquivo de "
                  + "paginacao sem espaco para crescer, cache de jogo descartado e gravacao mais lenta.",
            ActionHint: "Libere espaco antes de otimizar. A aba Limpeza do painel ajuda, mas o que "
                        + "costuma ocupar de verdade sao jogos instalados e a pasta de downloads. "
                        + "Mire em deixar pelo menos 15% do disco livre.",
            FixableInApp: false));
    }
}
