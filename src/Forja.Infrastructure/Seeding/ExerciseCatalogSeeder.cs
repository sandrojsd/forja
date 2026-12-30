using Forja.Application.Common;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Forja.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forja.Infrastructure.Seeding;

public static class ExerciseCatalogSeeder
{
    /// <summary>
    /// Insere apenas os exercícios globais ainda ausentes (comparação por slug),
    /// sem duplicar nem alterar os já existentes. Em seguida retira do catálogo
    /// os itens descontinuados que não estejam em uso. Retorna a quantidade inserida.
    /// </summary>
    public static async Task<int> EnsureGlobalCatalogAsync(ApplicationDbContext db, CancellationToken ct = default)
    {
        var existing = await db.Exercises.IgnoreQueryFilters()
            .Where(e => e.TenantId == null)
            .Select(e => e.Name)
            .ToListAsync(ct);

        var known = existing.Select(SlugHelper.ToSlug).ToHashSet(StringComparer.Ordinal);
        var missing = CreateGlobalCatalog()
            .Where(e => known.Add(SlugHelper.ToSlug(e.Name)))
            .ToList();

        var inserted = 0;
        if (missing.Count > 0)
        {
            db.Exercises.AddRange(missing);
            await db.SaveChangesAsync(ct);
            inserted = missing.Count;
        }

        await RetireRemovedGlobalExercisesAsync(db, ct);
        return inserted;
    }

    /// <summary>
    /// Remove exercícios globais descontinuados quando nenhum treino ou registro
    /// de série os referencia. Se houver uso, a linha permanece para não quebrar
    /// planos e histórico já gravados. Overrides de vídeo sem uso são apagados
    /// junto com o exercício.
    /// </summary>
    public static async Task<int> RetireRemovedGlobalExercisesAsync(
        ApplicationDbContext db,
        CancellationToken ct = default)
    {
        var globals = await db.Exercises.IgnoreQueryFilters()
            .Where(e => e.TenantId == null)
            .ToListAsync(ct);

        var candidates = globals
            .Where(e => RetiredCatalogExercises.IsRetiredGlobal(e.TenantId, e.Name))
            .ToList();

        if (candidates.Count == 0)
        {
            return 0;
        }

        var candidateIds = candidates.Select(e => e.Id).ToList();
        var referencedIds = await db.WorkoutExercises.IgnoreQueryFilters()
            .Where(w => candidateIds.Contains(w.ExerciseId))
            .Select(w => w.ExerciseId)
            .Union(db.WorkoutSetLogs.IgnoreQueryFilters()
                .Where(l => candidateIds.Contains(l.ExerciseId))
                .Select(l => l.ExerciseId))
            .Distinct()
            .ToListAsync(ct);

        var referenced = referencedIds.ToHashSet();
        var removable = candidates.Where(e => !referenced.Contains(e.Id)).ToList();
        if (removable.Count == 0)
        {
            return 0;
        }

        var removableIds = removable.Select(e => e.Id).ToList();
        var overrides = await db.TenantExerciseOverrides.IgnoreQueryFilters()
            .Where(o => removableIds.Contains(o.ExerciseId))
            .ToListAsync(ct);

        db.TenantExerciseOverrides.RemoveRange(overrides);
        db.Exercises.RemoveRange(removable);
        await db.SaveChangesAsync(ct);
        return removable.Count;
    }

    public static IReadOnlyList<Exercise> CreateGlobalCatalog()
    {
        Exercise E(
            string name,
            string muscleGroup,
            string? subMuscle,
            BodySide side,
            string instructions,
            string tips,
            string loadHint) =>
            new()
            {
                TenantId = null,
                Name = name,
                MuscleGroup = muscleGroup,
                SubMuscle = subMuscle,
                BodySide = side,
                Instructions = instructions,
                Tips = tips,
                DefaultLoadHint = loadHint,
                VideoStatus = VideoStatus.InReview,
                VideoUrl = null,
                ThumbnailUrl = null
            };

        return
        [
            E("Desenvolvimento com halteres", "Ombros", "Deltoide lateral", BodySide.Front,
                "Sentado ou em pé, eleve os halteres acima da cabeça até a extensão quase completa dos cotovelos e desça com controle.",
                "Evite arquear a lombar; mantenha o core firme.", "Halteres leves a moderados"),
            E("Elevação lateral", "Ombros", "Deltoide lateral", BodySide.Front,
                "Com os cotovelos levemente flexionados, eleve os braços até a linha dos ombros e retorne sem balanço.",
                "Não suba acima da linha dos ombros para reduzir impacto articular.", "Halter mais leve"),
            E("Elevação frontal", "Ombros", "Deltoide anterior", BodySide.Front,
                "Eleve o haltere à frente até a altura dos ombros, com o tronco estável, e desça de forma controlada.",
                "Alterne os braços se preferir mais estabilidade.", "Halter mais leve"),
            E("Crucifixo invertido", "Ombros", "Deltoide posterior", BodySide.Back,
                "Incline o tronco, abra os braços para os lados com cotovelos semiflexionados e contraia a parte posterior dos ombros.",
                "Foque na contração escapular, não na carga.", "Halteres leves"),

            E("Supino reto com barra", "Peito", "Peitoral médio", BodySide.Front,
                "Deite no banco, desça a barra até o peito com controle e empurre até quase estender os cotovelos.",
                "Mantenha as escápulas retraídas e os pés firmes no chão.", "Barra com anilhas"),
            E("Supino reto com halteres", "Peito", "Peitoral médio", BodySide.Front,
                "Deite no banco reto, desça os halteres ao lado do peito com controle e empurre até quase estender os cotovelos.",
                "Mantenha os punhos firmes e os ombros estáveis no banco.", "Halteres moderados"),
            E("Supino inclinado com halteres", "Peito", "Peitoral superior", BodySide.Front,
                "No banco inclinado, desça os halteres ao lado do peito e empurre para cima em trajetória ligeiramente convergente.",
                "Não encoste os halteres no topo; mantenha tensão contínua.", "Halteres moderados"),
            E("Crucifixo no banco", "Peito", "Peitoral médio", BodySide.Front,
                "Com cotovelos semiflexionados, abra os braços em arco e volte juntando os halteres acima do peito.",
                "Amplitude confortável — sem forçar o ombro.", "Halter mais leve"),
            E("Flexão de braço", "Peito", "Peitoral médio", BodySide.Front,
                "Corpo alinhado, desça o peito em direção ao chão e empurre até estender os braços.",
                "Ajuste a dificuldade com joelhos no chão se necessário.", "Peso corporal"),

            E("Rosca direta com barra", "Bíceps", "Cabeça longa", BodySide.Front,
                "Cotovelos fixos ao lado do corpo, flexione os cotovelos elevando a barra e desça sem balanço.",
                "Não mova o tronco para impulsionar a carga.", "Barra W ou reta"),
            E("Rosca direta com halteres", "Bíceps", "Cabeça longa", BodySide.Front,
                "Cotovelos fixos ao lado do corpo, flexione os cotovelos elevando os halteres e desça sem balanço.",
                "Evite balançar o tronco; controle a descida.", "Halteres moderados"),
            E("Rosca alternada com halteres", "Bíceps", "Cabeça curta", BodySide.Front,
                "Alterne a flexão de cada braço com leve rotação do punho no topo do movimento.",
                "Controle a descida em 2–3 segundos.", "Halteres moderados"),
            E("Rosca martelo", "Bíceps", "Cabeça longa", BodySide.Front,
                "Mantenha os punhos neutros e flexione os cotovelos sem abrir os cotovelos para fora.",
                "Ótimo para braquial e antebraço.", "Halteres moderados"),

            E("Extensão de punho", "Antebraços", "Extensores", BodySide.Front,
                "Com as palmas para baixo, estenda os punhos contra a resistência e retorne com controle.",
                "Movimento curto e controlado evita dor no cotovelo.", "Halter leve"),

            E("Prancha abdominal", "Abdômen", "Transverso", BodySide.Front,
                "Apoie antebraços e pontas dos pés, mantenha o corpo alinhado e contraia o abdômen.",
                "Não deixe o quadril cair nem subir demais.", "Peso corporal"),
            E("Abdominal crunch", "Abdômen", "Reto abdominal", BodySide.Front,
                "Deite, flexione o tronco elevando as escápulas do chão e desça controlando.",
                "Evite puxar o pescoço com as mãos.", "Peso corporal"),
            E("Rotação russa", "Abdômen", "Oblíquos", BodySide.Front,
                "Sentado com tronco inclinado, gire o tronco de um lado para o outro com o core ativo.",
                "Comece sem carga e progrida com anilha leve.", "Anilha leve"),

            E("Agachamento livre", "Quadríceps", "Reto femoral", BodySide.Front,
                "Pés na largura dos ombros, desça o quadril mantendo o peito alto e suba empurrando o chão.",
                "Joelhos acompanham a linha dos pés.", "Barra ou peso corporal"),
            E("Leg press 45°", "Quadríceps", "Vasto lateral", BodySide.Front,
                "Posicione os pés na plataforma, desça controlando até ~90° e empurre sem travar os joelhos.",
                "Não levante o quadril do encosto.", "Carga moderada na máquina"),
            E("Afundo caminhando", "Quadríceps", "Vasto medial", BodySide.Front,
                "Dê um passo à frente, desça o joelho de trás e alterne as pernas em deslocamento.",
                "Tronco ereto e passos curtos no início.", "Halteres leves"),

            E("Elevação de panturrilha em pé", "Panturrilhas", "Gastrocnêmio", BodySide.Front,
                "Eleve os calcanhares o máximo possível e desça até alongar a panturrilha.",
                "Pause 1 segundo no topo.", "Máquina ou halteres"),
            E("Elevação de panturrilha sentado", "Panturrilhas", "Sóleo", BodySide.Front,
                "Sentado, eleve os calcanhares contra a resistência e desça com amplitude completa.",
                "Mantenha a tensão no sóleo durante toda a série.", "Máquina sentada"),

            E("Puxada frontal", "Costas", "Grande dorsal", BodySide.Back,
                "Puxe a barra em direção ao peito, retraindo as escápulas, e retorne controlando a subida.",
                "Evite inclinar demais o tronco para trás.", "Carga moderada na polia"),
            E("Remada curvada", "Costas", "Romboides", BodySide.Back,
                "Com o tronco inclinado, puxe a barra ou halteres em direção ao abdômen e contraia as escápulas.",
                "Coluna neutra o tempo todo.", "Barra ou halteres"),
            E("Remada cavalinho", "Costas", "Trapézio médio", BodySide.Back,
                "Apoiado, puxe o peso em direção ao tronco mantendo os cotovelos próximos ao corpo.",
                "Foque em puxar com as costas, não com os braços.", "Máquina ou haltere"),
            E("Levantamento terra romeno", "Costas", "Eretores da espinha", BodySide.Back,
                "Com joelhos levemente flexionados, empurre o quadril para trás descendo a barra e volte contraindo glúteos.",
                "Barra próxima às pernas; sem arredondar a lombar.", "Barra com carga leve a moderada"),

            E("Tríceps pulley", "Tríceps", "Cabeça lateral", BodySide.Back,
                "Cotovelos fixos ao lado do corpo, estenda os antebraços na polia e retorne sem abrir os cotovelos.",
                "Amplitude completa no topo e na base.", "Corda ou barra na polia"),
            E("Tríceps testa", "Tríceps", "Cabeça longa", BodySide.Back,
                "Deitado, flexione os cotovelos levando a barra à testa e estenda novamente.",
                "Cotovelos apontando para o teto, estáveis.", "Barra W leve"),
            E("Mergulho no banco", "Tríceps", "Cabeça medial", BodySide.Back,
                "Com as mãos no banco, desça o corpo flexionando os cotovelos e empurre para cima.",
                "Não desça além do confortável para os ombros.", "Peso corporal"),

            E("Elevação pélvica", "Glúteos", "Glúteo máximo", BodySide.Back,
                "Deitado, apoie os pés no chão, eleve o quadril contraindo os glúteos e desça controlando.",
                "Pause no topo por 1 segundo.", "Peso corporal ou barra"),
            E("Abdução de quadril", "Glúteos", "Glúteo médio", BodySide.Back,
                "Em pé ou na máquina, abra a perna contra a resistência mantendo o tronco estável.",
                "Movimento lateral controlado, sem balanço.", "Caneleira ou máquina"),

            E("Mesa flexora", "Posterior de Coxa", "Bíceps femoral", BodySide.Back,
                "Deite na mesa, flexione os joelhos trazendo o rolo em direção aos glúteos e desça controlando.",
                "Evite arch excessivo na lombar.", "Carga moderada na máquina"),
            E("Stiff com halteres", "Posterior de Coxa", "Semitendíneo", BodySide.Back,
                "Joelhos semiflexionados, incline o tronco empurrando o quadril para trás e volte contraindo posteriores e glúteos.",
                "Sinta o alongamento na parte de trás da coxa.", "Halteres moderados")
        ];
    }
}
