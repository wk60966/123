using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;

namespace NovogodniyRabochiyStol.Services;

internal enum Verdict { Pending, Passed, Failed }
internal sealed record AcceptanceStep(int Id, string Title, string Requirements, string Procedure);
internal sealed record Observation(int Id, Verdict Status, string Note, DateTimeOffset? Changed);

internal sealed class AcceptanceRun
{
    public static IReadOnlyList<AcceptanceStep> Steps { get; } = Array.AsReadOnly(new AcceptanceStep[]
    {
        new(1,"Запуск","Ф-10, Ф-12","Откройте приложение. Проверьте главное окно, доступность кнопок и смену трёх режимов при масштабе проектора."),
        new(2,"Два шаблона","Ф-01, Ф-02, Ф-09","Откройте «Новогоднюю классику» и «Зимний уют». Проверьте блюдо, разные композиции, свой фон, перемещение и скрытие элементов."),
        new(3,"Часы и дата","Ф-03, Ф-09","Сверьте с Windows. Переключите 12/24 ч и секунды. Измените формат даты, размеры и цвета отдельно. Проверьте текст без подложки."),
        new(4,"Снегопад","Ф-04, Ф-09","Проверьте все три интенсивности. Выключите снег и включите снова. После применения проверьте клики сквозь снег."),
        new(5,"Надписи","Ф-05, Ф-09","Добавьте две надписи. Измените текст, размер, цвет и положение одной. Скройте и удалите её. Проверьте вторую."),
        new(6,"Погода","Ф-06","Получите погоду выбранного города по сети. При недоступной сети проверьте уведомление и работу редактора. Один только режим кэша не подтверждает обе части."),
        new(7,"Просмотр и применение","Ф-07, Ф-10","Измените сцену в предпросмотре и нажмите Esc. Проверьте откат. На своём ПК подтвердите обычное применение. Проверьте мышь, ярлыки, меню «Пуск» и панель задач."),
        new(8,"Сохранение","Ф-08","Запишите в примечании выбранные параметры и сохраните протокол. Сохраните проект, закройте и откройте приложение. Сравните значения после запуска."),
        new(9,"Возврат фона","Ф-11","После обычного применения верните исходный фон. Сравните изображение или цвет и способ размещения на каждом экране. Остановка временного слоя не заменяет проверку.")
    });

    private sealed record Snapshot(int Version, string Build, Observation[] Rows);
    private readonly Dictionary<int,Observation> _rows = Steps.ToDictionary(s => s.Id,s => new Observation(s.Id,Verdict.Pending,"",null));
    public const int Limit = 600;
    public Observation this[int id] => _rows[id];
    public int Passed => _rows.Values.Count(r => r.Status == Verdict.Passed);
    public int Failed => _rows.Values.Count(r => r.Status == Verdict.Failed);
    public int Pending => Steps.Count - Passed - Failed;
    public bool Dirty { get; private set; }
    public string Summary => $"Пройдено {Passed} из {Steps.Count}    ·    Ошибки {Failed}    ·    Без оценки {Pending}";
    public static string Location(string root) => Path.Combine(root,"Acceptance",Readiness.BuildKey + ".json");

    public void Set(int id, Verdict status, string note)
    {
        if (!_rows.TryGetValue(id,out var old) || !Enum.IsDefined(status) || note == null || note.Length > Limit)
            throw new ArgumentException("Недопустимый результат проверки.");
        if (old.Status == status && old.Note == note) return;
        _rows[id] = new(id,status,note,DateTimeOffset.Now);
        Dirty = true;
    }

    public static AcceptanceRun Load(string path)
    {
        var run = new AcceptanceRun();
        try
        {
            using var input = File.OpenRead(path);
            if (input.Length > 128 * 1024) throw new InvalidDataException("Слишком большой протокол.");
            var saved = JsonSerializer.Deserialize<Snapshot>(input);
            if (saved?.Version != 1 || saved.Build != Readiness.BuildKey || saved.Rows?.Length != Steps.Count)
                throw new InvalidDataException("Протокол другой сборки или неполный набор строк.");
            var ids = new HashSet<int>();
            foreach (var row in saved.Rows)
            {
                if (row == null || !run._rows.ContainsKey(row.Id) || !ids.Add(row.Id) || !Enum.IsDefined(row.Status)
                    || row.Note == null || row.Note.Length > Limit || (row.Status != Verdict.Pending && row.Changed == null))
                    throw new InvalidDataException("Повреждённая строка протокола.");
                run._rows[row.Id] = row;
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        return run;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        Write(path,JsonSerializer.SerializeToUtf8Bytes(new Snapshot(1,Readiness.BuildKey,_rows.Values.ToArray())));
        Dirty = false;
    }

    private static void Write(string path, byte[] data)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                stream.Write(data);
                stream.Flush(true);
            }
            File.Move(temp,path,true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public static string Caption(Verdict status) => status switch
    {
        Verdict.Passed => "Пройдено", Verdict.Failed => "Ошибка", _ => "Без оценки"
    };

    public void Export(string path, IReadOnlyList<ReadinessItem> diagnostics, DateTimeOffset? scanned)
    {
        if (!Path.GetExtension(path).Equals(".html",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Укажите расширение .html.");
        static string E(string value) => WebUtility.HtmlEncode(value);
        var html = new StringBuilder("<!doctype html><html lang=\"ru\"><meta charset=\"utf-8\"><title>Протокол приёмки</title>")
            .Append("<style>body{font:15px/1.45 'Segoe UI',sans-serif;color:#142838;max-width:970px;margin:3% auto;padding:10px}h1,h2{color:#155763}section{break-inside:avoid;border-top:1px solid #91afb9;padding:5px 0}p{white-space:pre-wrap;overflow-wrap:anywhere;margin:5px 0}small{color:#506472}@media print{body{font-size:10pt}}</style><body>")
            .Append("<h1>Новогодний рабочий стол Windows · 100.0</h1>")
            .Append($"<p>{DateTimeOffset.Now:dd.MM.yyyy HH:mm zzz} · {E(Readiness.Platform)}</p><small>{E(Readiness.BuildKey)}</small>")
            .Append($"<h2>Ручная приёмка</h2><p>{E(Summary)}</p><p>Оценки внесены пользователем. Автоматическая диагностика их не изменяет.</p>");
        foreach (var step in Steps)
        {
            var row = this[step.Id];
            html.Append($"<section><b>{step.Id}. {E(step.Title)} · {E(Caption(row.Status))}</b> <small>{E(step.Requirements)} {row.Changed:dd.MM.yyyy HH:mm zzz}</small>")
                .Append($"<p>{E(step.Procedure)}</p><p>{E(row.Note)}</p></section>");
        }
        html.Append("<h2>Диагностика этого сеанса</h2>");
        if (scanned == null || diagnostics.Count == 0) html.Append("<p>Не выполнялась.</p>");
        else
        {
            html.Append($"<p>{scanned:dd.MM.yyyy HH:mm zzz}</p>");
            foreach (var row in diagnostics)
                html.Append($"<section><b>{(row.Attention ? "Проверить · " : "")}{E(row.Title)}</b><p>{E(row.Detail)}</p></section>");
        }
        Write(path,Encoding.UTF8.GetBytes(html.Append("</body></html>").ToString()));
    }
}
