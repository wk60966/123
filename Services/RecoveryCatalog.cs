namespace NovogodniyRabochiyStol.Services;

internal sealed record RecoverySource(string FileName, string Caption);
internal sealed partial class SceneRecovery
{
    internal const int Limit = 1_000_000;
    internal static IReadOnlyList<RecoverySource> Sources { get; } = Array.AsReadOnly(new[]
    {
        new RecoverySource("settings.json.bak", "Предыдущее сохранение"),
        new RecoverySource("settings.before-diamond.json", "Первый снимок Diamond"),
        new RecoverySource("settings.before-signature.json", "Первый снимок Signature")
    });

}
